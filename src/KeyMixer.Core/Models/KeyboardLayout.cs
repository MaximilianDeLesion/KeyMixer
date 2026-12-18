namespace KeyMixer.Core.Models;

public enum KeyboardLayout
{
    Unknown = 0,
    En = 1,
    Ru = 2
}

public enum CaseMode
{
    Lower = 0,
    Upper = 1,
    Sentence = 2,
    Title = 3
}

public enum TranslitDirection
{
    Auto = 0,
    RuToEn = 1,
    EnToRu = 2
}

public enum SwitchRuleMode
{
    AlwaysRu = 0,
    AlwaysEn = 1,
    NeverSwitch = 2
}

public enum RuleMatchType
{
    Exact = 0,
    Prefix = 1,
    Contains = 2
}

public enum SoundEventType
{
    AutoSwitch = 0,
    ManualConvert = 1,
    LayoutChanged = 2,
    TypoFix = 3,
    KeyPress = 4
}

public enum HotkeyAction
{
    ConvertLastWordOrUndo = 0,
    ConvertSelection = 1,
    SwitchCase = 2,
    Transliterate = 3,
    PastePlainText = 4,
    ToggleAutoSwitch = 5,
    NumberToWords = 6,
    OpenClipboardHistory = 7,
    OpenDiary = 8,
    ManualSwitchLayout = 9
}
