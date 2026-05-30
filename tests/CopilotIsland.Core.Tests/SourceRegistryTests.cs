namespace CopilotIsland.Core.Tests;

public sealed class SourceRegistryTests
{
    [Theory]
    [InlineData("factory", "droid")]
    [InlineData("ag", "antigravity")]
    [InlineData("anti gravity", "antigravity")]
    [InlineData("qwen-code", "qwen")]
    [InlineData("cursor-agent", "cursor-cli")]
    [InlineData("qodercli", "qoder-cli")]
    [InlineData("kiro-cli", "kiro")]
    [InlineData("trae-cn", "traecn")]
    [InlineData("traecli", "traecli")]
    public void Normalize_KnownAliases_ReturnsCanonicalSource(string input, string expected)
    {
        Assert.Equal(expected, SourceRegistry.Normalize(input));
    }

    [Fact]
    public void Normalize_UnknownSource_ReturnsNull()
    {
        Assert.Null(SourceRegistry.Normalize("unknown-provider"));
    }
}
