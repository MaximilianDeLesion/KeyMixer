using KeyMixer.Windows.Native;
using Xunit;

namespace KeyMixer.Tests.Windows;

public sealed class Win32InputMappingTests
{
    [Fact]
    public void IsInjectedEvent_DetectsInjectedFlagsAndSelfTag()
    {
        Assert.True(Win32InputFilter.IsInjectedEvent(Win32Constants.LLKHF_INJECTED, 0, 0x1234));
        Assert.True(Win32InputFilter.IsInjectedEvent(0, 0x1234, 0x1234));
        Assert.False(Win32InputFilter.IsInjectedEvent(0, 0, 0x1234));
    }

    [Fact]
    public void IsPasswordStyle_AndMouseReset_WorkCorrectly()
    {
        Assert.True(Win32InputFilter.IsPasswordStyle(Win32Constants.ES_PASSWORD | 0x0001));
        Assert.False(Win32InputFilter.IsPasswordStyle(0x0001));
        Assert.True(Win32InputFilter.ShouldResetWordOnMouseMessage(Win32Constants.WM_LBUTTONDOWN));
        Assert.False(Win32InputFilter.ShouldResetWordOnMouseMessage(0x0200)); // WM_MOUSEMOVE
    }
}
