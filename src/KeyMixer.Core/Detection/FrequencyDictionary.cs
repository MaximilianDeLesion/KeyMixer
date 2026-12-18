namespace KeyMixer.Core.Detection;

public static class FrequencyDictionary
{
    private static readonly HashSet<string> RussianWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "привет", "как", "дела", "пока", "здравствуйте", "спасибо", "пожалуйста", "извините",
        "хорошо", "плохо", "отлично", "нормально", "конечно", "может", "быть", "нужно",
        "надо", "можно", "нельзя", "очень", "просто", "только", "всегда", "никогда",
        "сегодня", "завтра", "вчера", "сейчас", "потом", "скоро", "давно", "рано", "поздно",
        "здесь", "там", "туда", "сюда", "где", "куда", "откуда", "когда", "почему", "зачем",
        "что", "кто", "кого", "кому", "кем", "чем", "какой", "какая", "какое", "какие",
        "который", "которая", "которое", "которые", "это", "этот", "эта", "эти", "того",
        "для", "про", "без", "над", "под", "при", "через", "после", "перед", "между",
        "или", "если", "чтобы", "потому", "поэтому", "хотя", "даже", "уже", "еще", "ещё",
        "быть", "есть", "был", "была", "было", "были", "будет", "будут", "буду", "будем",
        "иметь", "мочь", "могу", "можешь", "можем", "могут", "хотеть", "хочу", "хочешь", "хочет",
        "знать", "знаю", "знаешь", "знает", "думать", "думаю", "думаешь", "сказать", "скажи",
        "говорить", "говорю", "говорит", "делать", "делаю", "делаешь", "делает", "сделать",
        "видеть", "вижу", "видишь", "смотреть", "смотрю", "идти", "иду", "идет", "пойти",
        "дать", "давать", "даю", "взять", "брать", "беру", "работать", "работаю", "работает",
        "писать", "пишу", "пишет", "читать", "читаю", "читает", "открыть", "закрыть", "сохранить",
        "удалить", "создать", "найти", "искать", "помочь", "помощь", "проверить", "запустить",
        "человек", "люди", "время", "жизнь", "день", "ночь", "утро", "вечер", "год", "месяц",
        "неделя", "час", "минута", "секунда", "дом", "город", "страна", "мир", "место", "работа",
        "дело", "слово", "текст", "строка", "число", "номер", "имя", "фамилия", "адрес", "почта",
        "письмо", "сообщение", "ответ", "вопрос", "задача", "проект", "программа", "приложение",
        "система", "сервер", "клиент", "база", "данные", "файл", "папка", "документ", "таблица",
        "список", "окно", "кнопка", "меню", "экран", "клавиатура", "мышь", "раскладка", "язык",
        "компьютер", "ноутбук", "телефон", "интернет", "сайт", "ссылка", "страница", "поиск",
        "код", "тест", "ошибка", "версия", "пароль", "логин", "пользователь", "настройка", "режим",
        "новый", "старый", "большой", "маленький", "первый", "второй", "последний", "главный",
        "важный", "нужный", "быстрый", "медленный", "простой", "сложный", "русский", "английский",
        "друг", "семья", "мама", "папа", "брат", "сестра", "сын", "дочь", "коллега", "начальник",
        "книга", "фильм", "музыка", "игра", "фото", "видео", "звук", "цвет", "свет", "вода",
        "огонь", "земля", "воздух", "дорога", "машина", "поезд", "самолет", "деньги", "цена",
        "раз", "два", "три", "четыре", "пять", "шесть", "семь", "восемь", "девять", "десять",
        "да", "нет", "не", "на", "по", "за", "из", "от", "до", "со", "об", "во", "ко", "то",
        "он", "она", "оно", "они", "мы", "вы", "ты", "меня", "тебя", "его", "её", "их", "нас", "вас"
    };

    private static readonly HashSet<string> EnglishWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "hello", "world", "hi", "hey", "bye", "goodbye", "thanks", "thank", "please", "sorry",
        "yes", "no", "ok", "okay", "good", "bad", "great", "nice", "fine", "well", "sure",
        "the", "and", "for", "that", "with", "this", "from", "have", "has", "had", "are", "was",
        "were", "been", "being", "not", "but", "what", "all", "when", "where", "why", "how", "who",
        "which", "your", "you", "they", "them", "their", "she", "her", "his", "him", "its", "our",
        "can", "could", "will", "would", "shall", "should", "may", "might", "must", "do", "does",
        "did", "done", "doing", "say", "said", "says", "get", "got", "make", "made", "know", "knew",
        "think", "thought", "take", "took", "see", "saw", "come", "came", "want", "look", "use",
        "find", "found", "give", "gave", "tell", "told", "work", "call", "try", "ask", "need",
        "feel", "become", "leave", "put", "mean", "keep", "let", "begin", "seem", "help", "talk",
        "turn", "start", "stop", "show", "hear", "play", "run", "move", "like", "live", "believe",
        "hold", "bring", "happen", "write", "wrote", "read", "open", "close", "save", "load",
        "create", "update", "delete", "check", "test", "build", "send", "receive", "copy", "paste",
        "time", "year", "people", "way", "day", "man", "woman", "child", "life", "hand", "part",
        "place", "case", "week", "company", "system", "program", "question", "number", "night",
        "point", "home", "water", "room", "mother", "area", "money", "story", "fact", "month",
        "right", "study", "book", "eye", "job", "word", "business", "issue", "side", "kind",
        "head", "house", "service", "friend", "father", "power", "hour", "game", "line", "end",
        "name", "text", "string", "list", "array", "file", "folder", "data", "code", "user",
        "password", "login", "email", "message", "window", "button", "menu", "screen", "keyboard",
        "mouse", "layout", "language", "computer", "internet", "website", "link", "page", "search",
        "error", "warning", "info", "debug", "version", "config", "setting", "settings", "mode",
        "new", "old", "big", "small", "first", "second", "last", "next", "main", "important",
        "fast", "slow", "simple", "hard", "easy", "true", "false", "null", "void", "public",
        "private", "class", "struct", "record", "return", "async", "await", "var", "const",
        "about", "above", "after", "again", "against", "almost", "alone", "along", "already",
        "also", "although", "always", "among", "another", "any", "around", "away", "back",
        "because", "before", "behind", "below", "between", "both", "down", "during", "each",
        "even", "every", "few", "here", "there", "then", "than", "more", "most", "much", "many",
        "some", "such", "only", "other", "over", "same", "still", "too", "under", "until", "very"
    };

    public static bool IsRussianWord(string word) =>
        !string.IsNullOrEmpty(word) && RussianWords.Contains(word);

    public static bool IsEnglishWord(string word) =>
        !string.IsNullOrEmpty(word) && EnglishWords.Contains(word);
}
