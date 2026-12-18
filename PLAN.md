# PLAN: KeyMixer

**Spec:** `SPEC.md`
**Test Command:** `dotnet test KeyMixer.sln`

## Задачи

### Task 1: Каркас решения, модели, интерфейсы и конфигурация (`task-01`)
- **Исполнитель / модель:** `subagent:hydrogen` (или Оркестратор)
- **Статус:** `TODO`
- **Файлы:**
  - Create: `KeyMixer.sln`, `src/KeyMixer.Core/KeyMixer.Core.csproj`, `src/KeyMixer.Windows/KeyMixer.Windows.csproj`, `src/KeyMixer.App/KeyMixer.App.csproj`, `tests/KeyMixer.Tests/KeyMixer.Tests.csproj`
  - Create: `src/KeyMixer.Core/Models/KeyboardLayout.cs`, `KeyEventModels.cs`, `AppConfig.cs`, `RuleModels.cs`
  - Create: `src/KeyMixer.Core/Interfaces/IPlatformInterfaces.cs` (`IKeyboardHook`, `IInputSimulator`, `IWindowContextProvider`, `IClipboardService`, `ISoundService`, `IAutostartService`)
  - Create: `src/KeyMixer.Core/Config/JsonConfigStore.cs`
  - Test: `tests/KeyMixer.Tests/Config/JsonConfigStoreTests.cs`
- **Контракт:**
  - Consumes: .NET 8 SDK
  - Produces: базовые модели (`KeyboardLayout`, `KeyPressEvent`, `WindowContext`, `AppConfig`, `AutoReplaceRule`, `SwitchRule`, `HotkeyBinding`), интерфейсы Win32-слоя, `JsonConfigStore`
- **Тесты (пишутся ДО кода):**
  1. `Load_WhenFileMissing_ReturnsDefaultConfigWithDefaultHotkeys`: проверка дефолтных хоткеев (`Pause`, `Shift+Pause`, `Alt+Pause`, `Alt+ScrollLock`, `Ctrl+Alt+V`).
  2. `SaveAndLoad_RoundTrip_PreservesRulesAndExclusions`: сериализация/десериализация правил, исключений, настроек дневника.
- **Проверка:** `dotnet test tests/KeyMixer.Tests/KeyMixer.Tests.csproj --filter JsonConfigStoreTests`

### Task 2: Маппинг раскладки, смена регистра и транслитерация (`task-02`)
- **Исполнитель / модель:** `qwen-local-worker`
- **Статус:** `TODO`
- **Файлы:**
  - Create: `src/KeyMixer.Core/Text/LayoutMapper.cs`, `CaseConverter.cs`, `Transliterator.cs`
  - Test: `tests/KeyMixer.Tests/Text/LayoutMapperTests.cs`, `CaseConverterTests.cs`, `TransliteratorTests.cs`
- **Контракт:**
  - Consumes: `KeyboardLayout`
  - Produces: `LayoutMapper.Convert(string text, KeyboardLayout target)`, `CaseConverter.NextCase(string text, CaseCycleState? state)`, `CaseConverter.InvertCase(string text)`, `Transliterator.Transliterate(string text, TranslitDirection? dir)`
- **Тесты (пишутся ДО кода):**
  1. `LayoutMapper`: `ghbdtn` → `привет`, `Ghbdtn!` → `Привет!`, `привет` → `ghbdtn`, сохранение цифр и спецсимволов (`.`/`ю`, `,`/`б`, `?`/`&`).
  2. `CaseConverter`: цикл `нижний` → `ВЕРХНИЙ` → `Как в предложении` → `Каждое Слово С Заглавной` → `нижний`; `InvertCase("пРИВЕТ")` → `"Привет"`.
  3. `Transliterator`: `Привет мир` → `Privet mir`, `Privet mir` → `Привет мир`, сохранение регистра (`Москва` → `Moskva`).
- **Проверка:** `dotnet test tests/KeyMixer.Tests/KeyMixer.Tests.csproj --filter "LayoutMapperTests|CaseConverterTests|TransliteratorTests"`

### Task 3: Преобразование чисел в текст прописью (`task-03`)
- **Исполнитель / модель:** `qwen-local-worker`
- **Статус:** `TODO`
- **Файлы:**
  - Create: `src/KeyMixer.Core/Text/NumberToWordsConverter.cs`
  - Test: `tests/KeyMixer.Tests/Text/NumberToWordsConverterTests.cs`
- **Контракт:**
  - Consumes: —
  - Produces: `NumberToWordsConverter.Convert(string input)` → `string?` (или `TryConvert(string input, out string result)`)
- **Тесты (пишутся ДО кода):**
  1. Целые числа и склонения: `0` → `ноль`, `1` → `один`, `1250` → `одна тысяча двести пятьдесят`, `21000` → `двадцать одна тысяча`, `2000000` → `два миллиона`.
  2. Отрицательные и дробные: `-42` → `минус сорок два`, `12.5` / `12,05` → корректная дробная часть.
  3. Нечисловой ввод: `"abc"` → `TryConvert == false`.
- **Проверка:** `dotnet test tests/KeyMixer.Tests/KeyMixer.Tests.csproj --filter NumberToWordsConverterTests`

### Task 4: Движок автозамен и сниппетов (`task-04`)
- **Исполнитель / модель:** `qwen-local-worker`
- **Статус:** `TODO`
- **Файлы:**
  - Create: `src/KeyMixer.Core/Engine/AutoReplaceEngine.cs`
  - Test: `tests/KeyMixer.Tests/Engine/AutoReplaceEngineTests.cs`
- **Контракт:**
  - Consumes: `AutoReplaceRule`, `Func<DateTime> clock`, `Func<string?> clipboardTextProvider`
  - Produces: `AutoReplaceEngine.Match(string word, bool isDelimiterTriggered)` → `AutoReplaceResult(string ExpandedText, int CursorOffsetFromEnd)`
- **Тесты (пишутся ДО кода):**
  1. Точное совпадение триггера с учётом/без учёта регистра (`дт` → дата, `пп` → приветствие).
  2. Макросы `{date}`, `{time}`, `{datetime}`, `{clipboard}` и многострочный текст.
  3. Позиционирование курсора `{cursor}`: `"<b>{cursor}</b>"` → текст `"<b></b>"`, `CursorOffsetFromEnd == 4`.
  4. Различие мгновенных правил и правил по разделителю.
- **Проверка:** `dotnet test tests/KeyMixer.Tests/KeyMixer.Tests.csproj --filter AutoReplaceEngineTests`

### Task 5: Исправление опечаток и буфер слова (`task-05`)
- **Исполнитель / модель:** `qwen-local-worker`
- **Статус:** `TODO`
- **Файлы:**
  - Create: `src/KeyMixer.Core/Engine/TypoFixer.cs`, `WordBuffer.cs`
  - Test: `tests/KeyMixer.Tests/Engine/TypoFixerTests.cs`, `WordBufferTests.cs`
- **Контракт:**
  - Consumes: `KeyPressEvent`
  - Produces: `TypoFixer.TryFix(string word, bool capsLockOn)` → `TypoFixResult?`, `WordBuffer` (`Append`, `Backspace`, `Reset`, `CurrentWord`, `ResetOnNavigationOrMouse`)
- **Тесты (пишутся ДО кода):**
  1. `TypoFixer`: `ПРивет` → `Привет`, `HEllo` → `Hello`, защита аббревиатур (`API`, `URL`, `США`, `HTTP` не меняются).
  2. `TypoFixer`: случайный Caps Lock (`пРИВЕТ` → `Привет`, флаг `ShouldTurnOffCapsLock = true`).
  3. `WordBuffer`: ввод символов, `Backspace`, сброс на стрелках/Esc/клике мыши/Ctrl+клавиша.
- **Проверка:** `dotnet test tests/KeyMixer.Tests/KeyMixer.Tests.csproj --filter "TypoFixerTests|WordBufferTests"`

### Task 6: Гибридный детектор раскладки и обучение (`task-06`)
- **Исполнитель / модель:** `subagent:sonnet`
- **Статус:** `TODO`
- **Файлы:**
  - Create: `src/KeyMixer.Core/Detection/NgramTables.cs`, `FrequencyDictionary.cs`, `LayoutDetector.cs`
  - Test: `tests/KeyMixer.Tests/Detection/LayoutDetectorTests.cs`
- **Контракт:**
  - Consumes: `LayoutMapper`, `SwitchRule`, `AppConfig`
  - Produces: `LayoutDetector.Detect(string word, KeyboardLayout currentLayout, IReadOnlyList<SwitchRule> rules)` → `DetectionResult(bool ShouldSwitch, KeyboardLayout TargetLayout, string Reason)`
- **Тесты (пишутся ДО кода):**
  1. Явные слова в неверной раскладке: `ghbdtn` (EN) → `ShouldSwitch=true, Target=Ru`, `руддщ` (RU) → `Target=En`.
  2. Корректные слова не переключаются: `привет` (RU) → `false`, `hello` (EN) → `false`.
  3. Пользовательские правила (`AlwaysRu`, `AlwaysEn`, `NeverSwitch`) имеют приоритет над n-граммами и словарём.
  4. Токены с цифрами/URL/короткими аббревиатурами не дают ложных срабатываний.
- **Проверка:** `dotnet test tests/KeyMixer.Tests/KeyMixer.Tests.csproj --filter LayoutDetectorTests`

### Task 7: Дневник (шифрование/поиск) и менеджер истории буфера (`task-07`)
- **Исполнитель / модель:** `qwen-local-worker`
- **Статус:** `TODO`
- **Файлы:**
  - Create: `src/KeyMixer.Core/Diary/DiaryService.cs`, `src/KeyMixer.Core/Clipboard/ClipboardHistoryManager.cs`
  - Test: `tests/KeyMixer.Tests/Diary/DiaryServiceTests.cs`, `tests/KeyMixer.Tests/Clipboard/ClipboardHistoryManagerTests.cs`
- **Контракт:**
  - Consumes: `AppConfig`
  - Produces: `DiaryService` (`Append`, `Search`, `Export`, `Clear`, `SetPassword`, `Unlock`, `IsLocked`), `ClipboardHistoryManager` (`OnClipboardChanged`, `GetItems`, `BeginInternalOperation`, `EndInternalOperation`, `Clear`)
- **Тесты (пишутся ДО кода):**
  1. `ClipboardHistoryManager`: лимит 30 записей, дедупликация (повтор поднимает элемент вверх), игнорирование записей внутри `BeginInternalOperation/EndInternalOperation`.
  2. `DiaryService`: запись по дате и процессу, поиск по подстроке и дате, экспорт.
  3. `DiaryService`: шифрование с паролем (PBKDF2 + AES-256-GCM), ошибка при неверном пароле, успешная расшифровка при верном.
- **Проверка:** `dotnet test tests/KeyMixer.Tests/KeyMixer.Tests.csproj --filter "DiaryServiceTests|ClipboardHistoryManagerTests"`

### Task 8: Главный движок `KeyMixerEngine` (`task-08`)
- **Исполнитель / модель:** `subagent:sonnet`
- **Статус:** `TODO`
- **Файлы:**
  - Create: `src/KeyMixer.Core/Engine/KeyMixerEngine.cs`
  - Test: `tests/KeyMixer.Tests/Engine/KeyMixerEngineTests.cs`
- **Контракт:**
  - Consumes: `IKeyboardHook`, `IInputSimulator`, `IWindowContextProvider`, `IClipboardService`, `ISoundService`, `LayoutDetector`, `AutoReplaceEngine`, `TypoFixer`, `WordBuffer`, `ClipboardHistoryManager`, `DiaryService`, `AppConfig`
  - Produces: `KeyMixerEngine` (обработка клавиш, откат `UndoLastAutoSwitch`, обучение на 2-й отмене, ручная конвертация слова/выделения, смена регистра, транслит, числа прописью, чистая вставка, пауза)
- **Тесты (пишутся ДО кода):**
  1. Автопереключение при вводе `ghbdtn ` → синтез 6 Backspace + смена HKL на RU + ввод `привет `.
  2. Отмена (`Pause`) сразу после автопереключения → возврат `ghbdtn `; повторная отмена добавляет слово в `NeverSwitch`.
  3. Программа-исключение и парольное поле (`IsPassword == true`) → ни автопереключения, ни записи в дневник.
  4. Конвертация выделенного текста (`Shift+Pause`) сохраняет и восстанавливает исходный буфер обмена, не засоряя историю.
- **Проверка:** `dotnet test tests/KeyMixer.Tests/KeyMixer.Tests.csproj --filter KeyMixerEngineTests`

### Task 9: Win32-слой (`KeyMixer.Windows`) (`task-09`)
- **Исполнитель / модель:** `subagent:sonnet`
- **Статус:** `TODO`
- **Файлы:**
  - Create: `src/KeyMixer.Windows/Native/User32.cs`, `Kernel32.cs`
  - Create: `src/KeyMixer.Windows/Hooks/Win32KeyboardHook.cs`, `Win32InputSimulator.cs`
  - Create: `src/KeyMixer.Windows/Context/Win32WindowContextProvider.cs`
  - Create: `src/KeyMixer.Windows/Clipboard/Win32ClipboardService.cs`
  - Test: `tests/KeyMixer.Tests/Windows/Win32InputMappingTests.cs`
- **Контракт:**
  - Consumes: `IKeyboardHook`, `IInputSimulator`, `IWindowContextProvider`, `IClipboardService`
  - Produces: Win32-реализации с фильтрацией `LLKHF_INJECTED`, сменой `HKL` через `PostMessage(WM_INPUTLANGCHANGEREQUEST)`, детектом `ES_PASSWORD` + UI Automation `IsPassword`, `AddClipboardFormatListener`
- **Тесты (пишутся ДО кода):**
  1. Фильтр `LLKHF_INJECTED` отбрасывает синтезированные события.
  2. Построение `INPUT` структур для `SendInput` (Unicode + Backspace + Ctrl+C / Ctrl+V).
- **Проверка:** `dotnet build src/KeyMixer.Windows/KeyMixer.Windows.csproj && dotnet test tests/KeyMixer.Tests/KeyMixer.Tests.csproj --filter Win32InputMappingTests`

### Task 10: Системная интеграция — хоткеи, автозапуск, звуки, per-window раскладка (`task-10`)
- **Исполнитель / модель:** `qwen-local-worker`
- **Статус:** `TODO`
- **Файлы:**
  - Create: `src/KeyMixer.Windows/Services/HotkeyManager.cs`, `AutostartService.cs`, `SoundService.cs`, `PerWindowLayoutTracker.cs`
  - Test: `tests/KeyMixer.Tests/Windows/HotkeyAndTrackerTests.cs`
- **Контракт:**
  - Consumes: `HotkeyBinding`, `ISoundService`, `IAutostartService`
  - Produces: матчинг хоткеев (включая одиночные модификаторы/CapsLock/Pause/F11), запись/удаление автозапуска в `HKCU\...\Run`, генерация коротких WAV-тонов в памяти, трекер раскладки по окнам
- **Тесты (пишутся ДО кода):**
  1. `HotkeyManager`: точное распознавание `Pause`, `Shift+Pause`, `Alt+Pause`, `Alt+ScrollLock`, `Ctrl+Alt+V`, отсутствие ложных срабатываний.
  2. `PerWindowLayoutTracker`: запоминание и возврат раскладки при переключении между HWND/процессами.
- **Проверка:** `dotnet test tests/KeyMixer.Tests/KeyMixer.Tests.csproj --filter HotkeyAndTrackerTests`

### Task 11: WPF-каркас, трей и плавающий индикатор (`task-11`)
- **Исполнитель / модель:** `subagent:sonnet`
- **Статус:** `TODO`
- **Файлы:**
  - Create: `src/KeyMixer.App/App.xaml`, `App.xaml.cs`
  - Create: `src/KeyMixer.App/Tray/TrayIconService.cs`, `src/KeyMixer.App/UI/FloatingIndicatorWindow.xaml`, `FloatingIndicatorWindow.xaml.cs`
  - Test: `tests/KeyMixer.Tests/App/TrayStateTests.cs`
- **Контракт:**
  - Consumes: `KeyMixerEngine`, `Win32*` сервисы
  - Produces: системный трей с динамической иконкой `RU`/`EN`/пауза и контекстным меню, плавающий индикатор без перехвата фокуса (`WS_EX_NOACTIVATE`)
- **Тесты (пишутся ДО кода):**
  1. Состояние иконки трея корректно отражает `Ru`, `En`, `Paused`.
- **Проверка:** `dotnet build src/KeyMixer.App/KeyMixer.App.csproj`

### Task 12: WPF-окна настроек, буфера, дневника и интеграция (`task-12`)
- **Исполнитель / модель:** `subagent:sonnet`
- **Статус:** `TODO`
- **Файлы:**
  - Create: `src/KeyMixer.App/UI/SettingsWindow.xaml`, `SettingsWindow.xaml.cs`
  - Create: `src/KeyMixer.App/UI/ClipboardHistoryWindow.xaml`, `ClipboardHistoryWindow.xaml.cs`
  - Create: `src/KeyMixer.App/UI/DiaryWindow.xaml`, `DiaryWindow.xaml.cs`
  - Modify: `src/KeyMixer.App/App.xaml.cs`
  - Test: `tests/KeyMixer.Tests/Integration/EndToEndPipelineTests.cs`
- **Контракт:**
  - Consumes: `AppConfig`, `JsonConfigStore`, `ClipboardHistoryManager`, `DiaryService`, `KeyMixerEngine`
  - Produces: полноценный UI настроек (правила, автозамены, исключения, хоткеи, звуки, автозапуск), окно истории буфера обмена, окно дневника с разблокировкой паролем и поиском
- **Тесты (пишутся ДО кода):**
  1. Сквозной сценарий: ввод текста → автопереключение → откат → автозамена → запись в буфер и дневник (с исключением паролей).
- **Проверка:** `dotnet test KeyMixer.sln && dotnet build KeyMixer.sln -c Release`
