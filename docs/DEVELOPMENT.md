# Разработка и локальная сборка

Документ относится к каркасу решения WM-004. Он описывает структуру проектов, настройку окружения и сборку. Правила маркировки и открытые решения остаются в [NUMBERING_RULES.md](NUMBERING_RULES.md) и [DECISIONS.md](DECISIONS.md).

## Состав решения

`WireMarker.sln` включает проекты:

| Проект | Назначение | Зависимости |
|---|---|---|
| `src/WireMarker.Core` | Контракты снимка проекта и диагностики. Ядро не ссылается на EPLAN SDK. | Только .NET Framework 4.7.2 |
| `src/WireMarker.Eplan` | Адаптер чтения открытого проекта EPLAN 2.9 в снимок. Только чтение. | `WireMarker.Core`, локальные `Eplan.EplApi.*.dll` |
| `tests/WireMarker.Core.Tests` | Консольные проверки контрактов ядра без EPLAN SDK. | `WireMarker.Core` |

Каталоги `WireMarker.UI` и `WireMarker.Reports` из [архитектуры](ARCHITECTURE.md) появятся по мере реализации этапов: интерфейс — в WM-008, отчёты — в WM-011/WM-012. Точка входа Add-in и регистрация команды в EPLAN относятся к WM-005; в WM-004 проект `WireMarker.Eplan` собирается как библиотека адаптера.

## Требования к окружению

- Windows x64.
- MSBuild из Visual Studio или Build Tools (проверено на MSBuild 18.6.3; подходит MSBuild 15+).
- .NET Framework 4.7.2 Developer Pack (reference assemblies). Если его нет, используется распакованный пакет `Microsoft.NETFramework.ReferenceAssemblies.net472` и свойство `FrameworkPathOverride` — см. ниже.
- Установленный локально EPLAN Electric P8 2.9 x64 (целевая сборка 15050) с папкой `Bin`, где лежат `Eplan.EplApi.Baseu.dll`, `Eplan.EplApi.DataModelu.dll` и др.
- NuGet-пакеты для сборки не требуются; тесты не используют внешний фреймворк.

Библиотеки EPLAN в Git не добавляются. Ссылки на них подключаются из локальной установки через свойство `EplanApiDir` с `Private=false`: в выходную папку они не копируются.

## Настройка рабочей станции

1. Скопируйте `Directory.Build.local.props.example` в `Directory.Build.local.props`.
2. Укажите в `EplanApiDir` папку `Bin` локальной установки EPLAN 2.9 x64. Пример для целевой сборки:

   ```xml
   <EplanApiDir>C:\Program Files\EPLAN\TF-TC\Platform\2.9.4\Bin</EplanApiDir>
   ```

3. Если MSBuild сообщает об отсутствии reference assemblies .NET Framework 4.7.2 (например, `MSB3644`), установите Developer Pack или скачайте NuGet-пакет `Microsoft.NETFramework.ReferenceAssemblies.net472`, распакуйте его и укажите в `Directory.Build.local.props`:

   ```xml
   <FrameworkPathOverride>C:\path\to\Microsoft.NETFramework.ReferenceAssemblies.net472\build\.NETFramework\v4.7.2</FrameworkPathOverride>
   ```

`Directory.Build.local.props` исключён из Git шаблоном `*.local.props`. Файл содержит только локальные пути и не должен попадать в репозиторий. Пути и параметры конкретной рабочей станции не коммитятся.

## Сборка и проверки

Сборка ядра и проверок без EPLAN SDK:

```powershell
powershell -ExecutionPolicy Bypass -File scripts\build.ps1 -CoreOnly -RunTests
```

Скрипт собирает `WireMarker.Core` и `WireMarker.Core.Tests`, затем запускает проверки. Код возврата 0 означает, что все проверки прошли.

Полная сборка решения с адаптером EPLAN (требуется настроенный `EplanApiDir`):

```powershell
powershell -ExecutionPolicy Bypass -File scripts\build.ps1
powershell -ExecutionPolicy Bypass -File scripts\build.ps1 -Configuration Release
```

Эквивалентный вызов MSBuild:

```powershell
msbuild WireMarker.sln /nologo /m /p:Configuration=Debug
```

Если `EplanApiDir` не задан или в нём нет `Eplan.EplApi.DataModelu.dll`, проект `WireMarker.Eplan` останавливает сборку с пояснением. Ядро и тесты при этом продолжают собираться отдельно через `-CoreOnly`.

## Контракты снимка (`WireMarker.Core`)

Версия контракта — `ProjectSnapshot.CurrentSchemaVersion` (`1.0`).

- `ProjectSnapshot` — имя и полный путь проекта, признак `IsReadOnly`, момент формирования в UTC, список `ConnectionSnapshot` и список диагностики.
- `ConnectionSnapshot` — идентификатор соединения, тип представления, лист, начало и конец, действующее обозначение, точки определения, определения потенциалов, цвет, сечение, ссылки на изделия, признак защиты от записи.
- `ConnectionEndSnapshot` — вывод (`Pin`), его устройство, место установки, лист, тип потенциала в терминах EPLAN.
- `ConnectionDefinitionPointSnapshot` — идентификатор, обозначение, ручной признак `CDP_SET_AS_MANUAL`, защита от записи, лист. Все точки определения сохраняются, включая несколько точек у одного соединения.
- `PotentialDefinitionSnapshot` — имя, имя сигнала и исходный `POTENTIAL_TYPE` строкой, без преобразования в полярность.
- `ArticleReferenceSnapshot` — артикул, вариант, производитель.
- `WireCrossSectionSnapshot` — числовое значение и единица измерения раздельно.
- `InstallationPlaceSnapshot` — полное исходное обозначение места установки, буквенная часть и классификация по NR-01: `Cabinet` для `SC`/`CC`, `Node` для остальных непустых мест установки (например, `+0FR1`), `Unknown` для пустого или недоступного обозначения. Цифровые части сохраняются: `+0SC1` и `+0CC1` — разные значения.

Поля используют `SnapshotValue<T>`:

- `IsAvailable = true` — значение прочитано; пустая строка, пустой список или `null` для `Nullable<T>` означают пустое значение;
- `IsAvailable = false` — значение недоступно (не прочитано или источник отсутствует).

Диагностика чтения (`SnapshotDiagnostic`) содержит код, важность, текст, идентификатор соединения (если относится к соединению) и имя поля. Ошибка чтения отдельного свойства не прерывает чтение остальных данных: поле становится недоступным, а в диагностику добавляется запись.

Контракты не содержат алгоритма маркировки, выбора полярности по чётности или иных решений из [DECISIONS.md](DECISIONS.md).

## Адаптер EPLAN (`WireMarker.Eplan`)

`EplanSnapshotReader` только читает данные:

- `TryReadCurrentProject(out snapshot, out error)` — читает текущий открытый проект; при отсутствии проекта возвращает `false` и понятное сообщение;
- `Read(project)` — формирует снимок указанного проекта.

Адаптер не вызывает `Generate.Connections`, не создаёт и не изменяет точки определения, обозначения, свойства, изделия и базу данных. Чтение выполняется через `DMObjectsFinder.GetConnections(null)`; отсутствующие выводы и ошибки чтения фиксируются в диагностике. Проверка поведения внутри запущенного EPLAN и сверка с навигатором выполняются в WM-005.

## Ограничения каркаса WM-004

- Проверена сборка адаптера против локальных сборок EPLAN 2.9 и запуск проверок ядра вне EPLAN. Загрузка Add-in и чтение реального проекта в WM-004 не входят и не проверялись.
- Интерфейс, отчёты и запись в проект не реализованы.
- Точные имена свойств EPLAN, использованные в адаптере, подлежат сверке с фактическими данными на стенде в WM-005.
