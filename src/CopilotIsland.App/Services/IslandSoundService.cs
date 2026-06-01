using System.IO;
using System.Windows.Media;
using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.App.Settings;
using CopilotIsland.Core;
using Microsoft.Extensions.Logging;
using WpfApplication = System.Windows.Application;

namespace CopilotIsland.App.Services;

public sealed class IslandSoundService(
    ISettingsService settingsService,
    ILogger<IslandSoundService> logger) : IIslandSoundService
{
    private static readonly IReadOnlyDictionary<string, SoundEvent> EventSounds =
        new Dictionary<string, SoundEvent>(StringComparer.Ordinal)
        {
            ["SessionStart"] = new("8bit_start", sound => sound.SessionStart),
            ["TaskRoundComplete"] = new("8bit_complete", sound => sound.TaskComplete),
            ["Stop"] = new("8bit_complete", sound => sound.TaskComplete),
            ["PostToolUseFailure"] = new("8bit_error", sound => sound.TaskError),
            ["PermissionRequest"] = new("8bit_approval", sound => sound.ApprovalNeeded),
            ["UserPromptSubmit"] = new("8bit_submit", sound => sound.PromptSubmit),
        };

    private readonly List<MediaPlayer> activePlayers = [];

    public void HandleEvent(string eventName)
    {
        var settings = settingsService.Current.Sound;
        if (!settings.Enabled)
        {
            return;
        }

        if (!EventSounds.TryGetValue(eventName, out var soundEvent))
        {
            return;
        }

        if (!soundEvent.IsEnabled(settings))
        {
            return;
        }

        Play(soundEvent.SoundName, settings);
    }

    public void HandleIslandEvent(IslandEvent islandEvent)
    {
        var eventName = islandEvent switch
        {
            ApprovalRequestedEvent => "PermissionRequest",
            QuestionRequestedEvent => "PermissionRequest",
            SessionCompletedEvent => "TaskRoundComplete",
            _ => null,
        };

        if (eventName is not null)
        {
            HandleEvent(eventName);
        }
    }

    public void PlayBoot()
    {
        var settings = settingsService.Current.Sound;
        if (settings.Enabled && settings.Boot)
        {
            Play("8bit_boot", settings);
        }
    }

    public void Preview(string soundName)
    {
        Play(soundName, settingsService.Current.Sound);
    }

    public void PlayFailure()
    {
        var settings = settingsService.Current.Sound;
        if (settings.Enabled && settings.TaskError)
        {
            Play("8bit_error", settings);
        }
    }

    private void Play(string soundName, SoundSettings settings)
    {
        var uri = ResolveSoundUri(soundName, settings);
        var dispatcher = WpfApplication.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess())
        {
            PlayOnDispatcher(uri, settings.Volume);
            return;
        }

        dispatcher.BeginInvoke(() => PlayOnDispatcher(uri, settings.Volume));
    }

    private void PlayOnDispatcher(Uri uri, int volume)
    {
        try
        {
            var player = new MediaPlayer
            {
                Volume = Math.Clamp(volume, 0, 100) / 100.0,
            };

            player.MediaEnded += (_, _) => RemovePlayer(player);
            player.MediaFailed += (_, args) =>
            {
                logger.LogWarning(args.ErrorException, "Failed to play island sound {SoundUri}.", uri);
                RemovePlayer(player);
            };

            activePlayers.Add(player);
            player.Open(uri);
            player.Play();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to start island sound {SoundUri}.", uri);
        }
    }

    private void RemovePlayer(MediaPlayer player)
    {
        player.Close();
        activePlayers.Remove(player);
    }

    private static Uri ResolveSoundUri(string soundName, SoundSettings settings)
    {
        if (settings.CustomPaths.TryGetValue(soundName, out var customPath)
            && !string.IsNullOrWhiteSpace(customPath)
            && File.Exists(customPath))
        {
            return new Uri(Path.GetFullPath(customPath), UriKind.Absolute);
        }

        return new Uri($"pack://application:,,,/Resources/sounds/{soundName}.wav", UriKind.Absolute);
    }

    private sealed record SoundEvent(string SoundName, Func<SoundSettings, bool> IsEnabled);
}
