# RimGPT

Мод-летописец и советник для RimWorld. C#, .NET Framework 4.7.2.

## Build & Deploy

```powershell
dotnet build RimGPT.csproj; if ($?) { .\deploy.ps1 }
```

- Выходная DLL: `Assemblies/RimGPT.dll`
- Деплой (`deploy.ps1`): удаляет `C:\...\RimWorld\Mods\rimgpt`, копирует весь проект
- Блокировка ExecutionPolicy: `Set-ExecutionPolicy -Scope Process -ExecutionPolicy Bypass; .\deploy.ps1`
- **Новые .cs файлы** — добавить вручную в `<Compile Include>` в csproj (`EnableDefaultCompileItems=false`)
- Зависимости: RimWorld DLLs из `C:\Program Files (x86)\Steam\steamapps\common\RimWorld\RimWorldWin64_Data\Managed\` (все `<Private>False</Private>`)

## Структура проекта

- `About/About.xml` — метаданные мода (зависимость: `brrainz.harmony`)
- `Source/` — C# код
- `Assemblies/` — собранные DLL (в gitignore, кроме Newtonsoft.Json.dll)

## Архитектура

| Класс | Роль |
|-------|------|
| `ModMain` | Точка входа, синглтон, наследует `Verse.Mod` |
| `LMApiClient` | HTTP-клиент к OpenAI-совместимому API. Все public async методы — `try-catch-finally` для сброса `IsGenerating` |
| `RimGPTSettings` | `ModSettings`, сохраняется через Scribe. UI на русском |
| `EventCollector` | `GameComponent(Game game)`, перехватывает события. RimWorld находит через рефлексию |
| `ColonyStateAnalyzer` | Сбор контекста (еда, настроение, ранения, идеология) |
| `LorebookManager`/`LorebookData` | Хранилище лора |
| `AdvisorChatWindow`/`LorebookWindow`/`FloatingMenuWindow` | UI (наследуют `Verse.Window`). IMGUI |
| `ExportManager` | Экспорт лора |
| `FeedbackManager` | Фидбек |
| `MarkdownHelper`/`RimWorldKnowledge` | Утилиты |

## Harmony

- `[StaticConstructorOnStartup]` → `PatchAll()` в try-catch
- Все патчи событий — `Postfix` для совместимости
- NuGet `Lib.Harmony` 2.4.2 для компиляции, runtime — `brrainz.harmony` (не вшивать `0Harmony.dll`)

## C# 7.3: что НЕЛЬЗЯ

- `switch`-expressions → `if-else`
- `using var` → `using (var x = new ...)`
- target-typed `new` → `new List<Type>()`
- pattern matching → явные касты

## RimWorld API quirks

- `pawn.needs.mood.CurLevel` (не `pawn.mood`)
- `ThingRequestGroup.FoodSource` (не `.Food` в 1.5+)
- `GameComponent(Game game)` — обязательный конструктор
- Harmony v2: `Harmony` (не `HarmonyInstance`)
- `GenDate.DayOfSeason(long, float)` — требует longitude; для простых дней `TicksGame / 60000`

## Дебаг

- `Log.Message("[RimGPT] ...")` — вывод в консоль разработчика (`~`)
- LMApiClient логирует URL, размер тела и код ответа
- Лорбук сохраняется в `Application.persistentDataPath/.../RimGPT/lorebook.xml`
