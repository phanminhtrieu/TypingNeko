using Xunit;

namespace TypingNeko.App.Tests;

public sealed class ComponentsTests
{
    [Fact]
    public void AppProject_IsAvailableForComponentRendering()
    {
        Assert.NotNull(typeof(TypingNeko.App.Components.App));
    }
}
