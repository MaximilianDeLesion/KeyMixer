# Task Board — KeyMixer

| ID | Задача | Ветка / Worktree | Исполнитель | Статус | Тесты | Примечание |
|---|---|---|---|---|---|---|
| task-01 | Каркас solution, модели, интерфейсы, конфиг | `task/task-01` | `subagent:hydrogen` | `MERGED` | 🟢 | Фундамент |
| task-02 | LayoutMapper, CaseConverter, Transliterator | `task/task-02` | `qwen-local-worker` | `MERGED` | 🟢 | Чистое ядро |
| task-03 | NumberToWordsConverter (числа прописью) | `task/task-03` | `qwen-local-worker` | `MERGED` | 🟢 | Чистое ядро |
| task-04 | AutoReplaceEngine (сниппеты и макросы) | `task/task-04` | `qwen-local-worker` | `MERGED` | 🟢 | Чистое ядро |
| task-05 | TypoFixer и WordBuffer | `task/task-05` | `qwen-local-worker` | `MERGED` | 🟢 | Чистое ядро |
| task-06 | LayoutDetector (n-граммы + словарь + правила) | `task/task-06` | `subagent:sonnet` | `MERGED` | 🟢 | Гибридный детектор |
| task-07 | DiaryService (AES-GCM) и ClipboardHistoryManager | `task/task-07` | `qwen-local-worker` | `MERGED` | 🟢 | Зависит от task-01; DiaryService доработан Оркестратором |
| task-08 | KeyMixerEngine (главный пайплайн) | `task/task-08` | `subagent:sonnet` | `RED_READY` | 🔴 | Интеграция ядра |
| task-09 | Win32-слой (хук, SendInput, HKL, пароли, буфер) | `task/task-09` | `subagent:sonnet` | `TODO` | 🔴 | `net8.0-windows` |
| task-10 | HotkeyManager, Autostart, Sound, PerWindowTracker | `task/task-10` | `qwen-local-worker` | `RED_READY` | 🔴 | Системные сервисы |
| task-11 | WPF-каркас, TrayIconService, FloatingIndicator | `task/task-11` | `subagent:sonnet` | `TODO` | 🔴 | UI трея |
| task-12 | WPF-окна (Settings, Clipboard, Diary) + E2E | `task/task-12` | `subagent:sonnet` | `TODO` | 🔴 | Финальная сборка |

Статусы: `TODO` → `RED_READY` → `IN_PROGRESS` → `GREEN_REVIEW` → `MERGED` / `BLOCKED`.
