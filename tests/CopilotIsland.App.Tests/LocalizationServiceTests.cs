using System.Reflection;
using CopilotIsland.App.Services;
using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.App.Settings;

namespace CopilotIsland.App.Tests;

public sealed class LocalizationServiceTests
{
    [Theory]
    [InlineData(null, "zh-CN")]
    [InlineData("", "zh-CN")]
    [InlineData("system", "zh-CN")]
    [InlineData("unknown", "zh-CN")]
    [InlineData("zh", "zh-CN")]
    [InlineData("zh-CN", "zh-CN")]
    [InlineData("zh-Hans", "zh-CN")]
    [InlineData("chinese", "zh-CN")]
    [InlineData("en", "en-US")]
    [InlineData("en-US", "en-US")]
    [InlineData("english", "en-US")]
    public void NormalizeLanguageCode_MapsAliasesAndFallsBackToChinese(string? input, string expected)
    {
        var service = new LocalizationService(new FixedSettingsService(new CopilotIslandSettings()));

        Assert.Equal(expected, service.NormalizeLanguageCode(input));
    }

    [Fact]
    public void SettingsChanged_WhenLanguageChanges_RaisesLanguageChanged()
    {
        var settingsService = new FixedSettingsService(new CopilotIslandSettings());
        var service = new LocalizationService(settingsService);
        var changedCount = 0;
        service.LanguageChanged += (_, _) => changedCount++;

        settingsService.Update(current => current with
        {
            General = current.General with { AppLanguage = "en" },
        });

        Assert.Equal(1, changedCount);
        Assert.Equal(AppLanguage.English, service.CurrentLanguage);
        Assert.Equal("en-US", service.CurrentLanguageCode);
        Assert.Equal("Settings", service.Text(AppText.SettingsSidebarTitle));
    }

    [Theory]
    [InlineData("ChineseTexts")]
    [InlineData("EnglishTexts")]
    public void TextDictionaries_AllKeysHaveLocalizedValues(string fieldName)
    {
        var field = typeof(LocalizationService).GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Static);
        var texts = Assert.IsAssignableFrom<IReadOnlyDictionary<AppText, string>>(field?.GetValue(null));

        Assert.Equal(Enum.GetValues<AppText>().Order(), texts.Keys.Order());
        Assert.All(texts.Values, value => Assert.False(string.IsNullOrWhiteSpace(value)));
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
