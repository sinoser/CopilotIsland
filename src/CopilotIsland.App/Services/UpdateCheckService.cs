using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.App.Settings;
using Microsoft.Extensions.Logging;

namespace CopilotIsland.App.Services;

public sealed class UpdateCheckService(
    ISettingsService settingsService,
    ILogger<UpdateCheckService> logger,
    Func<HttpMessageHandler>? httpMessageHandlerFactory = null) : IUpdateCheckService
{
    private const string DefaultRepository = "sinoser/CopilotIsland";
    private static readonly Uri GitHubApiBaseUri = new("https://api.github.com/");
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);
    private readonly object syncRoot = new();
    private UpdateCheckSnapshot snapshot = CreateInitialSnapshot(settingsService.Current);

    public string Check()
    {
        var settings = settingsService.Current.Updates;
        var currentVersion = GetCurrentVersion();
        var feedUrl = ResolveFeedUrl(settings);
        var repository = ResolveRepository(settings);
        var includePrerelease = settings.IncludePrerelease;

        try
        {
            using var client = CreateHttpClient(settings, httpMessageHandlerFactory?.Invoke());
            var release = includePrerelease
                ? GetLatestReleaseIncludingPrerelease(client, repository, settings)
                : GetLatestStableRelease(client, repository, settings);

            if (release is null)
            {
                return UpdateSnapshot(new UpdateCheckSnapshot(
                    "none",
                    $"No releases were found for {repository}. Current version: {currentVersion}.",
                    currentVersion,
                    null,
                    null,
                    false,
                    DateTimeOffset.UtcNow,
                    feedUrl,
                    repository,
                    includePrerelease));
            }

            var latestVersion = NormalizeVersionText(release.TagName);
            var updateAvailable = IsNewerThanCurrent(latestVersion, currentVersion);
            var message = updateAvailable
                ? $"Update available: {latestVersion} for CopilotIsland Windows. Current version: {currentVersion}. {release.HtmlUrl}"
                : $"CopilotIsland Windows is up to date. Current version: {currentVersion}; latest release: {latestVersion}.";

            return UpdateSnapshot(new UpdateCheckSnapshot(
                updateAvailable ? "available" : "current",
                message,
                currentVersion,
                latestVersion,
                release.HtmlUrl,
                updateAvailable,
                DateTimeOffset.UtcNow,
                feedUrl,
                repository,
                includePrerelease));
        }
        catch (HttpRequestException exception) when (exception.StatusCode == HttpStatusCode.NotFound)
        {
            return UpdateSnapshot(new UpdateCheckSnapshot(
                "not-found",
                $"Update feed was not found for {repository}. Current version: {currentVersion}.",
                currentVersion,
                null,
                null,
                false,
                DateTimeOffset.UtcNow,
                feedUrl,
                repository,
                includePrerelease));
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException or InvalidOperationException)
        {
            var message = $"Update check failed for {repository}: {exception.Message}";
            logger.LogWarning(exception, "Update check failed for {Repository}.", repository);
            return UpdateSnapshot(new UpdateCheckSnapshot(
                "failed",
                message,
                currentVersion,
                null,
                null,
                false,
                DateTimeOffset.UtcNow,
                feedUrl,
                repository,
                includePrerelease));
        }
    }

    public UpdateCheckSnapshot GetSnapshot()
    {
        lock (syncRoot)
        {
            return snapshot;
        }
    }

    private static HttpClient CreateHttpClient(UpdateSettings settings, HttpMessageHandler? handler)
    {
        var timeoutSeconds = Math.Clamp(settings.CheckTimeoutSeconds, 1, 60);
        var client = handler is null
            ? new HttpClient()
            : new HttpClient(handler);
        client.BaseAddress = GitHubApiBaseUri;
        client.Timeout = TimeSpan.FromSeconds(timeoutSeconds);
        client.DefaultRequestHeaders.UserAgent.ParseAdd("CopilotIsland-Windows");
        client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return client;
    }

    private static GitHubRelease? GetLatestStableRelease(HttpClient client, string repository, UpdateSettings settings)
    {
        var requestUri = string.IsNullOrWhiteSpace(settings.FeedUrl)
            ? $"repos/{repository}/releases/latest"
            : settings.FeedUrl.Trim();
        using var response = client
            .GetAsync(requestUri)
            .GetAwaiter()
            .GetResult();
        response.EnsureSuccessStatusCode();
        return JsonSerializer.Deserialize<GitHubRelease>(
            response.Content.ReadAsStream(),
            SerializerOptions);
    }

    private static GitHubRelease? GetLatestReleaseIncludingPrerelease(HttpClient client, string repository, UpdateSettings settings)
    {
        var requestUri = string.IsNullOrWhiteSpace(settings.FeedUrl)
            ? $"repos/{repository}/releases?per_page=20"
            : AddQuery(settings.FeedUrl.Trim(), "per_page=20");
        using var response = client
            .GetAsync(requestUri)
            .GetAwaiter()
            .GetResult();
        response.EnsureSuccessStatusCode();
        var releases = JsonSerializer.Deserialize<GitHubRelease[]>(
            response.Content.ReadAsStream(),
            SerializerOptions) ?? [];
        return releases.FirstOrDefault(release => !release.Draft);
    }

    private string UpdateSnapshot(UpdateCheckSnapshot next)
    {
        lock (syncRoot)
        {
            snapshot = next;
        }

        logger.LogInformation("{UpdateMessage}", next.Message);
        return next.Message;
    }

    private static UpdateCheckSnapshot CreateInitialSnapshot(CopilotIslandSettings settings)
    {
        var updateSettings = settings.Updates;
        return new UpdateCheckSnapshot(
            "not-checked",
            "Update check has not run yet.",
            GetCurrentVersion(),
            null,
            null,
            false,
            null,
            ResolveFeedUrl(updateSettings),
            ResolveRepository(updateSettings),
            updateSettings.IncludePrerelease);
    }

    private static string ResolveRepository(UpdateSettings settings)
    {
        var repository = string.IsNullOrWhiteSpace(settings.Repository)
            ? DefaultRepository
            : settings.Repository.Trim();
        repository = repository.Trim('/');
        return string.IsNullOrWhiteSpace(repository)
            ? DefaultRepository
            : repository;
    }

    private static string ResolveFeedUrl(UpdateSettings settings)
    {
        if (!string.IsNullOrWhiteSpace(settings.FeedUrl))
        {
            return settings.FeedUrl.Trim();
        }

        return $"https://api.github.com/repos/{ResolveRepository(settings)}/releases";
    }

    private static string AddQuery(string url, string query)
    {
        var separator = url.Contains('?', StringComparison.Ordinal) ? "&" : "?";
        return $"{url}{separator}{query}";
    }

    private static string GetCurrentVersion()
    {
        var informational = typeof(UpdateCheckService)
            .Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion;
        if (!string.IsNullOrWhiteSpace(informational))
        {
            return informational.Split('+', 2)[0];
        }

        return typeof(UpdateCheckService).Assembly.GetName().Version?.ToString() ?? "0.0.0";
    }

    private static string NormalizeVersionText(string value)
    {
        var trimmed = value.Trim();
        return trimmed.StartsWith("v", StringComparison.OrdinalIgnoreCase)
            ? trimmed[1..]
            : trimmed;
    }

    private static bool IsNewerThanCurrent(string latest, string current)
    {
        if (NuGetVersion.TryParse(latest, out var latestVersion) &&
            NuGetVersion.TryParse(current, out var currentVersion))
        {
            return latestVersion.CompareTo(currentVersion) > 0;
        }

        return string.Compare(latest, current, StringComparison.OrdinalIgnoreCase) > 0;
    }

    private sealed record GitHubRelease(
        [property: JsonPropertyName("tag_name")] string TagName,
        [property: JsonPropertyName("html_url")] string HtmlUrl,
        [property: JsonPropertyName("draft")] bool Draft);

    private readonly record struct NuGetVersion(int Major, int Minor, int Patch, string Label) : IComparable<NuGetVersion>
    {
        public int CompareTo(NuGetVersion other)
        {
            var core = Major.CompareTo(other.Major);
            if (core != 0)
            {
                return core;
            }

            core = Minor.CompareTo(other.Minor);
            if (core != 0)
            {
                return core;
            }

            core = Patch.CompareTo(other.Patch);
            if (core != 0)
            {
                return core;
            }

            if (string.IsNullOrWhiteSpace(Label) && !string.IsNullOrWhiteSpace(other.Label))
            {
                return 1;
            }

            if (!string.IsNullOrWhiteSpace(Label) && string.IsNullOrWhiteSpace(other.Label))
            {
                return -1;
            }

            return string.Compare(Label, other.Label, StringComparison.OrdinalIgnoreCase);
        }

        public static bool TryParse(string value, out NuGetVersion version)
        {
            version = default;
            var trimmed = value.Trim();
            if (string.IsNullOrWhiteSpace(trimmed))
            {
                return false;
            }

            var parts = trimmed.Split('-', 2, StringSplitOptions.TrimEntries);
            var coreParts = parts[0].Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (coreParts.Length == 0 || coreParts.Length > 3)
            {
                return false;
            }

            var numbers = new[] { 0, 0, 0 };
            for (var index = 0; index < coreParts.Length; index++)
            {
                if (!int.TryParse(coreParts[index], NumberStyles.None, CultureInfo.InvariantCulture, out numbers[index]))
                {
                    return false;
                }
            }

            version = new NuGetVersion(
                numbers[0],
                numbers[1],
                numbers[2],
                parts.Length > 1 ? parts[1] : string.Empty);
            return true;
        }
    }
}
