using KeyMixer.Core.Models;

namespace KeyMixer.Core.Detection;

public sealed record DetectionResult(bool ShouldSwitch, KeyboardLayout TargetLayout, string Reason);

public sealed class LayoutDetector
{
    private const double DictionaryBonus = 100.0;
    private const double SwitchMargin = 1.5;

    public DetectionResult Detect(
        string word,
        KeyboardLayout currentLayout,
        IReadOnlyList<SwitchRule> rules)
    {
        if (string.IsNullOrWhiteSpace(word))
            return new DetectionResult(false, currentLayout, "Ignored:Empty");

        var trimmed = word.Trim();

        if (rules is { Count: > 0 })
        {
            var ruleResult = EvaluateRules(trimmed, currentLayout, rules);
            if (ruleResult is not null)
                return ruleResult;
        }

        if (currentLayout == KeyboardLayout.Unknown)
            return new DetectionResult(false, currentLayout, "Ignored:UnknownLayout");

        var tokens = trimmed.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var validTokens = new List<string>(tokens.Length);

        foreach (var token in tokens)
        {
            if (!ShouldIgnoreToken(token))
                validTokens.Add(token);
        }

        if (validTokens.Count == 0)
            return new DetectionResult(false, currentLayout, "Ignored:NonWord");

        return currentLayout == KeyboardLayout.En
            ? EvaluateEnToRu(validTokens, currentLayout)
            : EvaluateRuToEn(validTokens, currentLayout);
    }

    private static DetectionResult? EvaluateRules(
        string text,
        KeyboardLayout currentLayout,
        IReadOnlyList<SwitchRule> rules)
    {
        foreach (var rule in rules)
        {
            if (!rule.Enabled || string.IsNullOrEmpty(rule.Pattern))
                continue;

            var comparison = rule.CaseSensitive
                ? StringComparison.Ordinal
                : StringComparison.OrdinalIgnoreCase;

            bool isMatch = rule.MatchType switch
            {
                RuleMatchType.Exact => text.Equals(rule.Pattern, comparison),
                RuleMatchType.Prefix => text.StartsWith(rule.Pattern, comparison),
                RuleMatchType.Contains => text.Contains(rule.Pattern, comparison),
                _ => false
            };

            if (!isMatch)
                continue;

            return rule.Mode switch
            {
                SwitchRuleMode.AlwaysRu => new DetectionResult(currentLayout != KeyboardLayout.Ru, KeyboardLayout.Ru, "Rule:AlwaysRu"),
                SwitchRuleMode.AlwaysEn => new DetectionResult(currentLayout != KeyboardLayout.En, KeyboardLayout.En, "Rule:AlwaysEn"),
                SwitchRuleMode.NeverSwitch => new DetectionResult(false, currentLayout, "Rule:NeverSwitch"),
                _ => null
            };
        }

        return null;
    }

    private static bool ShouldIgnoreToken(string token)
    {
        if (token.Length < 2)
            return true;

        if (token.Contains("://", StringComparison.Ordinal) ||
            token.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ||
            token.Contains('@'))
        {
            return true;
        }

        foreach (var ch in token)
        {
            if (char.IsDigit(ch))
                return true;
        }

        return false;
    }

    private static DetectionResult EvaluateEnToRu(List<string> tokens, KeyboardLayout currentLayout)
    {
        bool hasLatin = false;
        double origScore = 0;
        double convScore = 0;
        int origDictHits = 0;
        int convDictHits = 0;

        foreach (var token in tokens)
        {
            if (ContainsLatin(token))
                hasLatin = true;

            if (ContainsCyrillic(token) && !ContainsLatin(token))
                return new DetectionResult(false, currentLayout, "Valid:AlreadyCyrillic");

            if (FrequencyDictionary.IsEnglishWord(token))
            {
                origScore += DictionaryBonus;
                origDictHits++;
            }
            origScore += NgramTables.ScoreEnNgrams(token.ToLowerInvariant());

            var converted = NgramTables.ConvertEnToRu(token);
            if (FrequencyDictionary.IsRussianWord(converted))
            {
                convScore += DictionaryBonus;
                convDictHits++;
            }
            convScore += NgramTables.ScoreRuNgrams(converted.ToLowerInvariant());
        }

        if (!hasLatin)
            return new DetectionResult(false, currentLayout, "Ignored:NoLatin");

        if (convScore > origScore + SwitchMargin)
        {
            var reason = convDictHits > origDictHits ? "Dictionary:Ru" : "Ngram:Ru";
            return new DetectionResult(true, KeyboardLayout.Ru, reason);
        }

        return new DetectionResult(false, currentLayout, "Valid:En");
    }

    private static DetectionResult EvaluateRuToEn(List<string> tokens, KeyboardLayout currentLayout)
    {
        bool hasCyrillic = false;
        double origScore = 0;
        double convScore = 0;
        int origDictHits = 0;
        int convDictHits = 0;

        foreach (var token in tokens)
        {
            if (ContainsCyrillic(token))
                hasCyrillic = true;

            if (ContainsLatin(token) && !ContainsCyrillic(token))
                return new DetectionResult(false, currentLayout, "Valid:AlreadyLatin");

            if (FrequencyDictionary.IsRussianWord(token))
            {
                origScore += DictionaryBonus;
                origDictHits++;
            }
            origScore += NgramTables.ScoreRuNgrams(token.ToLowerInvariant());

            var converted = NgramTables.ConvertRuToEn(token);
            if (FrequencyDictionary.IsEnglishWord(converted))
            {
                convScore += DictionaryBonus;
                convDictHits++;
            }
            convScore += NgramTables.ScoreEnNgrams(converted.ToLowerInvariant());
        }

        if (!hasCyrillic)
            return new DetectionResult(false, currentLayout, "Ignored:NoCyrillic");

        if (convScore > origScore + SwitchMargin)
        {
            var reason = convDictHits > origDictHits ? "Dictionary:En" : "Ngram:En";
            return new DetectionResult(true, KeyboardLayout.En, reason);
        }

        return new DetectionResult(false, currentLayout, "Valid:Ru");
    }

    private static bool ContainsLatin(string text)
    {
        foreach (var ch in text)
        {
            if ((ch >= 'a' && ch <= 'z') || (ch >= 'A' && ch <= 'Z'))
                return true;
        }
        return false;
    }

    private static bool ContainsCyrillic(string text)
    {
        foreach (var ch in text)
        {
            if ((ch >= 'а' && ch <= 'я') || (ch >= 'А' && ch <= 'Я') || ch == 'ё' || ch == 'Ё')
                return true;
        }
        return false;
    }
}
