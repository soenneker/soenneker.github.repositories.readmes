using Microsoft.Extensions.Logging;
using System;

namespace Soenneker.GitHub.Repositories.Readmes;

internal static class GitHubRepositoriesReadmesLog
{
    internal static readonly Action<ILogger, string?, string?, Exception?> Create =
        LoggerMessage.Define<string?, string?>(LogLevel.Information, default, "Creating README.md for GitHub repository ({owner}/{name})...");

    internal static readonly Action<ILogger, string?, string?, Exception?> Update =
        LoggerMessage.Define<string?, string?>(LogLevel.Information, default, "Updating README.md for GitHub repository ({owner}/{name})...");

    internal static readonly Action<ILogger, string?, string?, Exception?> Upsert =
        LoggerMessage.Define<string?, string?>(LogLevel.Information, default, "Upserting README.md for GitHub repository ({owner}/{name})...");
}
