using System.Net;
using System.Net.Http;
using CopilotIsland.App.Services;
using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.App.Settings;
using Microsoft.Extensions.Logging.Abstractions;

namespace CopilotIsland.App.Tests;

public sealed class UpdateCheckServiceTests
{
    [Fact]
    public void Check_UsesLatestStableReleaseEndpointAndRecordsAvailableSnapshot()
    {
        var handler = new RecordingHandler("""
            {
              "tag_name": "v99.0.0",
              "html_url": "https://github.com/sinoser/CopilotIsland/releases/tag/v99.0.0",
              "draft": false
            }
            """);
        var service = new UpdateCheckService(
            new FixedSettingsService(new CopilotIslandSettings
            {
                Updates = new UpdateSettings
                {
                    Repository = "sinoser/CopilotIsland",
                    IncludePrerelease = false,
                },
            }),
            NullLogger<UpdateCheckService>.Instance,
            () => handler);

        var message = service.Check();
        var snapshot = service.GetSnapshot();

        Assert.Equal(HttpMethod.Get, handler.Requests.Single().Method);
        Assert.Equal("https://api.github.com/repos/sinoser/CopilotIsland/releases/latest", handler.Requests.Single().RequestUri!.ToString());
        Assert.Contains("Update available: 99.0.0", message);
        Assert.Equal("available", snapshot.Status);
        Assert.True(snapshot.UpdateAvailable);
        Assert.Equal("99.0.0", snapshot.LatestVersion);
        Assert.Equal("sinoser/CopilotIsland", snapshot.Repository);
        Assert.False(snapshot.IncludePrerelease);
    }

    [Fact]
    public void Check_WhenPrereleaseEnabled_UsesReleaseListAndSkipsDrafts()
    {
        var handler = new RecordingHandler("""
            [
              {
                "tag_name": "v100.0.0-draft",
                "html_url": "https://github.com/sinoser/CopilotIsland/releases/tag/v100.0.0-draft",
                "draft": true
              },
              {
                "tag_name": "v100.0.0-beta.1",
                "html_url": "https://github.com/sinoser/CopilotIsland/releases/tag/v100.0.0-beta.1",
                "draft": false
              }
            ]
            """);
        var service = new UpdateCheckService(
            new FixedSettingsService(new CopilotIslandSettings
            {
                Updates = new UpdateSettings
                {
                    Repository = " sinoser/CopilotIsland ",
                    IncludePrerelease = true,
                },
            }),
            NullLogger<UpdateCheckService>.Instance,
            () => handler);

        service.Check();
        var snapshot = service.GetSnapshot();

        Assert.Equal("https://api.github.com/repos/sinoser/CopilotIsland/releases?per_page=20", handler.Requests.Single().RequestUri!.ToString());
        Assert.Equal("100.0.0-beta.1", snapshot.LatestVersion);
        Assert.True(snapshot.IncludePrerelease);
    }

    [Fact]
    public void Check_WhenFeedMissing_RecordsNotFoundWithoutThrowing()
    {
        var handler = new RecordingHandler("{}", HttpStatusCode.NotFound);
        var service = new UpdateCheckService(
            new FixedSettingsService(new CopilotIslandSettings()),
            NullLogger<UpdateCheckService>.Instance,
            () => handler);

        var message = service.Check();
        var snapshot = service.GetSnapshot();

        Assert.Contains("Update feed was not found", message);
        Assert.Equal("not-found", snapshot.Status);
        Assert.False(snapshot.UpdateAvailable);
    }

    private sealed class RecordingHandler(
        string responseBody,
        HttpStatusCode statusCode = HttpStatusCode.OK) : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Requests.Add(request);
            return Task.FromResult(new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(responseBody),
            });
        }
    }

    private sealed class FixedSettingsService(CopilotIslandSettings settings) : ISettingsService
    {
        public event EventHandler<CopilotIslandSettings>? SettingsChanged;

        public CopilotIslandSettings Current { get; private set; } = settings;

        public CopilotIslandSettings Update(Func<CopilotIslandSettings, CopilotIslandSettings> update)
        {
            Current = update(Current);
            SettingsChanged?.Invoke(this, Current);
            return Current;
        }
    }
}
