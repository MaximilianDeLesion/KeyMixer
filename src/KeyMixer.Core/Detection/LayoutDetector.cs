using KeyMixer.Core.Models;

namespace KeyMixer.Core.Detection;

public sealed record DetectionResult(bool ShouldSwitch, KeyboardLayout TargetLayout, string Reason);

public sealed class LayoutDetector
{
    public DetectionResult Detect(
        string word,
        KeyboardLayout currentLayout,
        IReadOnlyList<SwitchRule> rules) =>
        throw new NotImplementedException();
}
