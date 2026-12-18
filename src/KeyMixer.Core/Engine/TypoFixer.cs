namespace KeyMixer.Core.Engine;

public sealed record TypoFixResult(string FixedWord, bool ShouldTurnOffCapsLock);

public sealed class TypoFixer
{
    public TypoFixResult? TryFix(
        string word,
        bool fixDoubleCapitals,
        bool fixAccidentalCapsLock,
        bool capsLockOn)
    {
        if (string.IsNullOrEmpty(word))
        {
            return null;
        }

        // Аббревиатура: слово >= 3 букв и все заглавные — не трогаем.
        if (word.Length >= 3 && word.All(char.IsUpper))
        {
            return null;
        }

        // Случайный CapsLock: первая строчная, остальные заглавные -> инвертировать регистр.
        if (fixAccidentalCapsLock && capsLockOn &&
            char.IsLower(word[0]) && word.Skip(1).All(char.IsUpper))
        {
            var inverted = char.ToUpperInvariant(word[0]) + word[1..].ToLowerInvariant();
            return new TypoFixResult(inverted, ShouldTurnOffCapsLock: true);
        }

        // Двойные заглавные: две первые заглавные, остальные строчные -> вторая буква строчная.
        if (fixDoubleCapitals && word.Length >= 3 &&
            char.IsUpper(word[0]) && char.IsUpper(word[1]) && word[2..].All(char.IsLower))
        {
            var fixedWord = string.Concat(word[0], char.ToLowerInvariant(word[1]), word[2..]);
            return new TypoFixResult(fixedWord, ShouldTurnOffCapsLock: false);
        }

        return null;
    }
}
