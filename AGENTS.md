# AGENTS.md — Правила репозитория KeyMixer

## Сборка и тестирование
- Восстановление и сборка: `dotnet build KeyMixer.sln`
- Release-сборка: `dotnet build KeyMixer.sln -c Release`
- Все тесты: `dotnet test KeyMixer.sln`
- Фильтр тестов: `dotnet test tests/KeyMixer.Tests/KeyMixer.Tests.csproj --filter <ClassName>`

## Протокол работы (TDD + Project-Ork)
1. **Red → Green:** контрактные тесты пишутся ДО кода реализации и должны сначала упасть (`RED_READY`).
2. **Изоляция `git worktree`:** каждый воркер работает только в своём `worktree` и ветке `task/<id>`. В `main` напрямую воркеры не коммитят.
3. **Запрещено:** пропускать падающие тесты, удалять или ослаблять ассерты, оставлять заглушки вместо реализации.
4. **qwen-local-worker:**
   - Не изменять `%USERPROFILE%\.config\qwen-worker\config.json` (`locked: true`).
   - Запускать локальные задачи последовательно (не параллельно, чтобы не перегружать GPU/VRAM).
   - Весь русский текст (UI, комментарии, сообщения), сгенерированный локальной моделью, Оркестратор вычитывает перед слиянием.
