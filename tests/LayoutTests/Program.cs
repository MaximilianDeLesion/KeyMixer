using KeyMixer.Services;

var cases = new (string Input, bool ToEn, string Expected)[]
{
    ("ghbdtn", false, "привет"),
    ("Ghbdtn", false, "Привет"),
    ("привет", true, "ghbdtn"),
    ("Привет, Мир!", true, "Ghbdtn, Vbh!"),
    ("text 123 !", false, "еуче 123 !")
};

int failed = 0;
foreach (var test in cases)
{
    string actual = LayoutConverter.Convert(test.Input, test.ToEn);
    if (actual != test.Expected)
    {
        Console.Error.WriteLine($"FAIL: expected [{test.Expected}], actual [{actual}]");
        failed++;
    }
}

Console.WriteLine(failed == 0
    ? $"PASS: {cases.Length} layout conversion tests"
    : $"FAILED: {failed}/{cases.Length}");
return failed;
