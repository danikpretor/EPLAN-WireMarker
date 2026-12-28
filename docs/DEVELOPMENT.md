# Разработка и локальная сборка

Документ относится к каркасу решения WM-004. Он описывает структуру проектов, настройку окружения и сборку. Правила маркировки и открытые решения остаются в [NUMBERING_RULES.md](NUMBERING_RULES.md) и [DECISIONS.md](DECISIONS.md).

## Состав решения

`WireMarker.sln` включает проекты:

| Проект | Назначение | Зависимости |
|---|---|---|
| `src/WireMarker.Core` | Контракты снимка проекта и диагностики. Ядро не ссылается на EPLAN SDK. | Только .NET Framework 4.7.2 |
| `src/WireMarker.Eplan` | Адаптер чтения EPLAN 2.9, Add-in и команда «WireMarker → Диагностика» (WM-005). Только чтение. | `WireMarker.Core`, локальные `Eplan.EplApi.*.dll` |
| `tests/WireMarker.Core.Tests` | Консольные проверки контрактов ядра и сборки снимка без EPLAN SDK. | `WireMarker.Core` |
| `tests/WireMarker.Eplan.Tests` | Проверки преобразования подготовленных данных EPLAN в снимок (без запуска EPLAN). | `WireMarker.Eplan`, `WireMarker.Core`, локальные `Eplan.EplApi.*.dll` для сборки |

Каталоги `WireMarker.UI` и `WireMarker.Reports` из [архитектуры](ARCHITECTURE.md) появятся по мере реализации этапов: интерфейс — в WM-008, отчёты — в WM-011/WM-012. Точка входа Add-in, команда диагностики и регистрация в EPLAN реализованы в `WireMarker.Eplan` в WM-005; установка и запуск описаны в [WM-005_DIAGNOSTICS.md](WM-005_DIAGNOSTICS.md).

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

Полная сборка решения с адаптером EPLAN (требуется настроенный `EplanApiDir`) и запуск обеих групп проверок:

```powershell
powershell -ExecutionPolicy Bypass -File scripts\build.ps1 -RunTests
powershell -ExecutionPolicy Bypass -File scripts\build.ps1 -Configuration Release -RunTests
```

В полном режиме параметр `-RunTests` запускает `WireMarker.Core.Tests` и `WireMarker.Eplan.Tests`; при ненулевом коде возврата любого набора скрипт завершается с этим кодом. В режиме `-CoreOnly -RunTests` запускается только `WireMarker.Core.Tests`. Проверки `WireMarker.Eplan.Tests` работают на подготовленных данных и не требуют запущенного EPLAN.

Эквивалентный вызов MSBuild:

```powershell
msbuild WireMarker.sln /nologo /m /p:Configuration=Debug
```

Если `EplanApiDir` не задан или в нём нет `Eplan.EplApi.DataModelu.dll`, проект `WireMarker.Eplan` останавливает сборку с пояснением. Ядро и тесты при этом продолжают собираться отдельно через `-CoreOnly`.

## Контракты снимка (`WireMarker.Core`)

Версия контракта — `ProjectSnapshot.CurrentSchemaVersion` (`1.0`).

- `ProjectSnapshot` — имя и полный путь проекта, признак `IsReadOnly`, момент формирования в UTC, статус полноты `ReadStatus`, список `ConnectionSnapshot` и список диагностики.
- `ConnectionSnapshot` — идентификатор соединения, тип представления, лист, начало и конец, действующее обозначение, точки определения, определения потенциалов, цвет/номер провода, графический цвет линии, сечение, ссылки на изделия, признак защиты от записи.
  - `WireColorNumber` — `CONNECTION_WIRENUMBER` (#31004), цвет/номер провода в исходной строке EPLAN, без нормализации. Может быть кодом цвета (`BN`, `BK`, `OG`), номером жилы или пустой строкой.
  - `GraphicalLineColor` — `CONNECTION_ACL_COLOR` (#31005), графический цвет линии автосоединения. Хранится отдельно и не подменяет цвет/номер провода.
- `ConnectionEndSnapshot` — вывод (`Pin`), его устройство, место установки и монтажное место, лист, тип потенциала в терминах EPLAN.
- `ConnectionDefinitionPointSnapshot` — идентификатор, обозначение, ручной признак `CDP_SET_AS_MANUAL`, защита от записи, лист. Все точки определения сохраняются, включая несколько точек у одного соединения.
- `PotentialDefinitionSnapshot` — имя, имя сигнала и исходный `POTENTIAL_TYPE` строкой, без преобразования в полярность.
- `ArticleReferenceSnapshot` — артикул, вариант, производитель.
- `WireCrossSectionSnapshot` — числовое значение и единица измерения раздельно.
- `InstallationPlaceSnapshot` — два раздельных структурных поля и классификация NR-01:
  - `InstallationSite` — место установки, `DESIGNATION_FULLPLACEOFINSTALLATION_WITHPREFIX` (#1440, префикс «++»), полное исходное значение. Хранится отдельно и не участвует в классификации NR-01;
  - `MountingLocation` — монтажное место, `DESIGNATION_FULLLOCATION_WITHPREFIX` (#1240, префикс «+»), полное исходное значение. Является источником классификации NR-01;
  - `MountingLocationKind` — классификация только по `MountingLocation`: `Cabinet` для `SC`/`CC` (например, `+0SC1`, `+0CC1`), `Node` для остальных простых обозначений (например, `+0FR1`), `Unknown` для пустого, недоступного или составного обозначения. Цифровые части сохраняются: `+0SC1` и `+0CC1` — разные значения. Составные обозначения (несколько структурных блоков, префиксов или разделителей) не классифицируются до отдельного решения. Оба сырых значения сохраняются независимо от результата классификации.

Поля используют `SnapshotValue<T>`:

- `IsAvailable = true` — значение прочитано; пустая строка, пустой список или `null` для `Nullable<T>` означают пустое значение;
- `IsAvailable = false` — значение недоступно (не прочитано или источник отсутствует).

Статус `ProjectSnapshot.ReadStatus`:

- `Complete` — список соединений получен и обойдён полностью. Пустой проект — это `Complete` с 0 соединений. Ошибка отдельного поля не меняет статус: поле становится недоступным, остальные данные и диагностика сохраняются.
- `Partial` — обход списка соединений прерван; прочитанные соединения сохранены, в диагностике код `ConnectionTraversalInterrupted`.
- `Failed` — список соединений получить не удалось, источник вернул `null` вместо списка или чтение коллекции завершилось ошибкой; соединений нет, в диагностике код `ConnectionsReadFailed` с важностью `Error`. Пустой массив от `GetConnections` — это `Complete` с 0 соединений; `null` — `Failed`.

`TryReadCurrentProject` возвращает `false` с причиной, если проекта нет, произошла ошибка чтения или статус снимка `Failed`. Для `Complete` и `Partial` возвращается `true` и снимок с явным `ReadStatus`; вызывающий код обязан проверять статус.

Диагностика чтения (`SnapshotDiagnostic`) содержит код, важность, текст, идентификатор соединения (если относится к соединению) и имя поля. Ошибка чтения отдельного свойства не прерывает чтение остальных данных: поле становится недоступным, а в диагностику добавляется запись.

Контракты не содержат алгоритма маркировки, выбора полярности по чётности или иных решений из [DECISIONS.md](DECISIONS.md).

## Адаптер EPLAN (`WireMarker.Eplan`)

`EplanSnapshotReader` только читает данные:

- `TryReadCurrentProject(out snapshot, out error)` — читает текущий открытый проект; при отсутствии проекта или статусе `Failed` возвращает `false` и понятное сообщение;
- `Read(project)` — формирует снимок указанного проекта со статусом `ReadStatus`.

Чтение свойства и сборка контракта разделены: `EplanSnapshotReader` извлекает сырые данные EPLAN, `EplanSnapshotMapper` собирает снимок без обращения к SDK. Это позволяет проверять преобразование на подготовленных данных в `WireMarker.Eplan.Tests`.

Адаптер не вызывает `Generate.Connections`, не создаёт и не изменяет точки определения, обозначения, свойства, изделия и базу данных. Чтение выполняется через `DMObjectsFinder.GetConnections(null)`; отсутствующие выводы и ошибки чтения фиксируются в диагностике. Проверка поведения внутри запущенного EPLAN и сверка с навигатором выполняются в WM-005.

## Ограничения каркаса WM-004

- Проверены сборка адаптера против локальных сборок EPLAN 2.9 и запуск проверок ядра и преобразования подготовленных данных вне EPLAN. Загрузка Add-in и чтение реального проекта в WM-004 не входят и не проверялись.
- Классификация NR-01 использует только `MountingLocation` (#1240, «+»); `InstallationSite` (#1440, «++») хранится отдельно и не классифицируется. Решение для составных обозначений остаётся открытым, такие значения получают `Unknown`.
- Интерфейс, отчёты и запись в проект не реализованы.
- Точные имена свойств EPLAN, использованные в адаптере, подлежат сверке с фактическими данными на стенде в WM-005.
