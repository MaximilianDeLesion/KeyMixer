using KeyMixer.Core.Clipboard;
using Xunit;

namespace KeyMixer.Tests.Clipboard;

public sealed class ClipboardHistoryManagerTests
{
    [Fact]
    public void OnClipboardChanged_EnforcesLimitAndDeduplicates()
    {
        var manager = new ClipboardHistoryManager(maxItems: 30);

        for (var i = 1; i <= 35; i++)
            manager.OnClipboardChanged($"item-{i}");

        var items = manager.GetItems();
        Assert.Equal(30, items.Count);
        Assert.Equal("item-35", items[0].Text);
        Assert.DoesNotContain(items, x => x.Text == "item-1");

        manager.OnClipboardChanged("item-10");
        items = manager.GetItems();
        Assert.Equal(30, items.Count);
        Assert.Equal("item-10", items[0].Text);
    }

    [Fact]
    public void OnClipboardChanged_IgnoresInternalOperations()
    {
        var manager = new ClipboardHistoryManager();
        manager.BeginInternalOperation();
        var added = manager.OnClipboardChanged("internal-temp");
        manager.EndInternalOperation();

        Assert.False(added);
        Assert.Empty(manager.GetItems());
    }
}
