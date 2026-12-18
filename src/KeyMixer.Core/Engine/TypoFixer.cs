namespace KeyMixer.Core.Engine;

public sealed record TypoFixResult(string FixedWord, bool ShouldTurnOffCapsLock);

public sealed class TypoFixer
{
    public TypoFixResult? TryFix(
        string word,
        bool fixDoubleCapitals,
        bool fixAccidentalCapsLock,
        bool capsLockOn) =>
        throw new NotImplementedException();
}
