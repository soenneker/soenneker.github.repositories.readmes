using Microsoft.Extensions.Logging;
using Soenneker.Extensions.Task;
using Soenneker.Extensions.ValueTask;
using Soenneker.GitHub.ClientUtil.Abstract;
using Soenneker.GitHub.Repositories.Readmes.Abstract;
using System;
using System.IO;
using Soenneker.Extensions.String;
using System.Threading;
using System.Threading.Tasks;
using Soenneker.GitHub.OpenApiClient;
using Soenneker.GitHub.OpenApiClient.Models;

namespace Soenneker.GitHub.Repositories.Readmes;

public sealed class GitHubRepositoriesReadmesUtil : IGitHubRepositoriesReadmesUtil
{
    private readonly ILogger<GitHubRepositoriesReadmesUtil> _logger;
    private readonly IGitHubOpenApiClientUtil _gitHubOpenApiClientUtil;

    public GitHubRepositoriesReadmesUtil(ILogger<GitHubRepositoriesReadmesUtil> logger, IGitHubOpenApiClientUtil gitHubOpenApiClientUtil)
    {
        _logger = logger;
        _gitHubOpenApiClientUtil = gitHubOpenApiClientUtil;
    }

    private static string EncodeContent(string content)
    {
        ArgumentNullException.ThrowIfNull(content, "s");
        return content.ToBase64();
    }

    public async ValueTask Create(string owner, string name, string commitMessage, string content, string branch = "main", CancellationToken cancellationToken = default)
    {
        GitHubRepositoriesReadmesLog.Create(_logger, owner, name, null);

        GitHubOpenApiClient client = await _gitHubOpenApiClientUtil.Get(cancellationToken).NoSync();

        var requestBody = new ReposCreateOrUpdateFileContentsRequest
        {
            Message = commitMessage,
            Content = EncodeContent(content),
            Branch = branch
        };

        await client.Repos[owner][name].Contents["README.md"].PutAsync(requestBody, cancellationToken: cancellationToken).NoSync();
    }

    public ValueTask Update(string owner, string name, string commitMessage, string content, string branch = "main", CancellationToken cancellationToken = default) =>
        Write(owner, name, commitMessage, content, branch, false, cancellationToken);

    public ValueTask Upsert(string owner, string name, string commitMessage, string content, string branch = "main", CancellationToken cancellationToken = default) =>
        Write(owner, name, commitMessage, content, branch, true, cancellationToken);

    private async ValueTask Write(string owner, string name, string commitMessage, string content, string branch, bool upsert,
        CancellationToken cancellationToken)
    {
        if (upsert)
            GitHubRepositoriesReadmesLog.Upsert(_logger, owner, name, null);

        GitHubRepositoriesReadmesLog.Update(_logger, owner, name, null);
        GitHubOpenApiClient client = await _gitHubOpenApiClientUtil.Get(cancellationToken).NoSync();
        var readme = client.Repos[owner][name].Contents["README.md"];

        ContentFile? current;
        try
        {
            var response = await readme.GetAsync(config => config.QueryParameters.Ref = branch, cancellationToken).NoSync();
            current = response?.ContentFile;
        }
        catch (BasicError ex) when (upsert && ex.ResponseStatusCode == 404)
        {
            current = null;
        }
        catch (FileNotFoundException) when (upsert)
        {
            current = null;
        }

        if (current is null && !upsert)
            throw new FileNotFoundException($"README.md was not found in {owner}/{name} on branch {branch}");

        var requestBody = new ReposCreateOrUpdateFileContentsRequest
        {
            Message = commitMessage,
            Content = EncodeContent(content),
            Branch = branch
        };

        if (current is not null)
        {
            requestBody.Sha = current.Sha;
            try
            {
                await readme.PutAsync(requestBody, cancellationToken: cancellationToken).NoSync();
                return;
            }
            catch (BasicError ex) when (upsert && ex.ResponseStatusCode == 404)
            {
                // The file disappeared between the lookup and the update.
            }
            catch (FileNotFoundException) when (upsert)
            {
            }

            requestBody = new ReposCreateOrUpdateFileContentsRequest
            {
                Message = commitMessage,
                Content = requestBody.Content,
                Branch = branch
            };
        }

        _logger.LogInformation("Existing README.md was not found, creating new one...");
        GitHubRepositoriesReadmesLog.Create(_logger, owner, name, null);
        await readme.PutAsync(requestBody, cancellationToken: cancellationToken).NoSync();
    }
}
