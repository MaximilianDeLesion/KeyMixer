using System.Globalization;

namespace KeyMixer.Core.Text;

/// <summary>
/// Преобразует строковое представление числа в русскую запись прописью:
/// целые числа до триллионов, отрицательные и дробные значения.
/// </summary>
public static class NumberToWordsConverter
{
    private static readonly string[] MasculineOnes =
        { string.Empty, "один", "два", "три", "четыре", "пять", "шесть", "семь", "восемь", "девять" };

    private static readonly string[] FeminineOnes =
        { string.Empty, "одна", "две", "три", "четыре", "пять", "шесть", "семь", "восемь", "девять" };

    private static readonly string[] Teens =
        {
            "десять", "одиннадцать", "двенадцать", "тринадцать", "четырнадцать",
            "пятнадцать", "шестнадцать", "семнадцать", "восемнадцать", "девятнадцать",
        };

    private static readonly string[] Tens =
        {
            string.Empty, string.Empty, "двадцать", "тридцать", "сорок", "пятьдесят",
            "шестьдесят", "семьдесят", "восемьдесят", "девяносто",
        };

    private static readonly string[] Hundreds =
        {
            string.Empty, "сто", "двести", "триста", "четыреста", "пятьсот",
            "шестьсот", "семьсот", "восемьсот", "девятьсот",
        };

    // Названия разрядов (один/два/много форм), по возрастанию разряда.
    private static readonly (string One, string Few, string Many)[] Scales =
    {
        ("тысяча", "тысячи", "тысяч"),
        ("миллион", "миллиона", "миллионов"),
        ("миллиард", "миллиарда", "миллиардов"),
        ("триллион", "триллиона", "триллионов"),
    };

    // Названия знаменателей дробей, индекс — количество цифр после разделителя.
    private static readonly string[] FractionDenominators =
    {
        string.Empty,
        "десятых",
        "сотых",
        "тысячных",
        "десяти тысячных",
        "стотысячных",
        "миллионных",
    };

    // Максимум — 999 триллионов.
    private const long MaxValue = 1_000_000_000_000_000L;

    public static bool TryConvert(string input, out string result)
    {
        result = string.Empty;
        if (string.IsNullOrWhiteSpace(input))
            return false;

        var text = input.Trim();

        var negative = false;
        if (text[0] == '-')
        {
            negative = true;
            text = text[1..];
        }

        var separatorIndex = text.IndexOfAny(new[] { ',', '.' });
        var integerPart = separatorIndex < 0 ? text : text[..separatorIndex];
        var fractionPart = separatorIndex < 0 ? null : text[(separatorIndex + 1)..];

        if (fractionPart is { Length: < 1 or > 6 } || !AreAllDigits(fractionPart))
            return false;

        long integer;
        if (integerPart.Length == 0)
        {
            // Ввод вида ",5" или ".5" — целая часть считается нулевой.
            if (separatorIndex < 0)
                return false;
            integer = 0;
        }
        else
        {
            if (!long.TryParse(integerPart, NumberStyles.None, CultureInfo.InvariantCulture, out integer))
                return false;
            if (integer >= MaxValue)
                return false;
        }

        var words = ConvertInteger(integer);

        if (fractionPart is { Length: > 0 })
        {
            var fractionValue = int.Parse(fractionPart, CultureInfo.InvariantCulture);
            if (fractionValue != 0)
                words += $" целых {ConvertInteger(fractionValue)} {FractionDenominators[fractionPart.Length]}";
        }

        result = negative ? $"минус {words}" : words;
        return true;
    }

    public static string? Convert(string input) =>
        TryConvert(input, out var result) ? result : null;

    private static bool AreAllDigits(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return true; // дробной части нет

        foreach (var c in value)
        {
            if (c is < '0' or > '9')
                return false;
        }

        return true;
    }

    private static string ConvertInteger(long value)
    {
        if (value == 0)
            return "ноль";

        var parts = new List<string>();
        var scaleIndex = 0;
        while (value > 0)
        {
            var group = (int)(value % 1000);
            value /= 1000;

            if (group > 0)
            {
                if (scaleIndex == 0)
                {
                    parts.Add(ConvertGroup(group, feminine: false));
                }
                else
                {
                    var (one, few, many) = Scales[scaleIndex - 1];
                    // «тысяча» — женского рода («одна тысяча», «две тысячи»),
                    // остальные разряды — мужского рода («два миллиона»).
                    var groupWords = ConvertGroup(group, feminine: scaleIndex == 1);
                    parts.Add($"{groupWords} {Plural(group, one, few, many)}");
                }
            }

            scaleIndex++;
        }

        parts.Reverse();
        return string.Join(' ', parts);
    }

    private static string ConvertGroup(int group, bool feminine)
    {
        var parts = new List<string>(3);
        var ones = feminine ? FeminineOnes : MasculineOnes;

        var hundreds = group / 100;
        var remainder = group % 100;

        if (hundreds > 0)
            parts.Add(Hundreds[hundreds]);

        if (remainder > 0)
        {
            if (remainder < 10)
            {
                parts.Add(ones[remainder]);
            }
            else if (remainder < 20)
            {
                parts.Add(Teens[remainder - 10]);
            }
            else
            {
                var tens = remainder / 10;
                var unit = remainder % 10;
                parts.Add(Tens[tens]);
                if (unit > 0)
                    parts.Add(ones[unit]);
            }
        }

        return string.Join(' ', parts);
    }

    private static string Plural(int count, string one, string few, string many)
    {
        var lastTwo = count % 100;
        if (lastTwo is >= 11 and <= 14)
            return many;

        var lastDigit = count % 10;
        return lastDigit switch
        {
            1 => one,
            2 or 3 or 4 => few,
            _ => many,
        };
    }
}
