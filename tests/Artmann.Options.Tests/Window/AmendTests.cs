using Artmann.Options.Tests.Support;

namespace Artmann.Options.Tests.Window;

public sealed class AmendTests
{
    [Fact]
    public void Amend_Does_Not_Enable_Apply()
    {
        var store = new FakeStore();
        var window = new OptionsWindow<TestOptions>(store);
        window.Open();

        window.Amend(o => o.Name = "stored elsewhere");

        Assert.Equal("stored elsewhere", window.Options.Name);
        Assert.False(window.CanApply);
    }

    [Fact]
    public void Amend_Keeps_Edits_Pending()
    {
        var store = new FakeStore();
        var window = new OptionsWindow<TestOptions>(store);
        window.Open();
        window.Options.VSync = true;

        window.Amend(o => o.Name = "stored elsewhere");

        Assert.True(window.CanApply);
        Assert.True(window.Options.VSync);
    }
}
