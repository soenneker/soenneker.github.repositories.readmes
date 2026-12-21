using System;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;

namespace Soenneker.GitHub.Repositories.Readmes.Tests;

public sealed class FileRequestTests
{
    private const string FileBody = """
        {"type":"file","sha":"src","name":"source","content":"YWJj\nZA==","encoding":"base64","path":"source","size":4,
         "url":"https://example.invalid/file","html_url":"https://example.invalid/file","git_url":"https://example.invalid/file",
         "download_url":"https://example.invalid/file","_links":{"self":"x","git":"x","html":"x"}}
        """;

    [Test]
    public async Task Upsert_creates_without_a_sha_after_a_missing_file(CancellationToken cancellationToken)
    {
        foreach (bool exists in new[] { true, false })
        {
            var writes = 0;
            using var client = new LocalGitHubClient(request =>
            {
                if (request.Method == HttpMethod.Get)
                    return exists ? (HttpStatusCode.OK, FileBody) : (HttpStatusCode.NotFound, "{}");

                using JsonDocument body = JsonDocument.Parse(request.Content!.ReadAsStream());
                bool update = exists && writes++ == 0;
                if (request.Method != HttpMethod.Put || body.RootElement.TryGetProperty("sha", out _) != update)
                    throw new InvalidOperationException("Unexpected README request.");

                return update ? (HttpStatusCode.NotFound, "{}") : (HttpStatusCode.OK, "{}");
            });

            var util = new GitHubRepositoriesReadmesUtil(NullLogger<GitHubRepositoriesReadmesUtil>.Instance, client);
            await util.Upsert("owner", "repo", "message", "body", cancellationToken: cancellationToken);
            if (client.Calls != (exists ? 3 : 2))
                throw new InvalidOperationException("Unexpected number of requests.");
        }
    }
}
