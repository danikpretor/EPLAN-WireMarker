using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;
using WireMarker.Core.Diagnostics;
using WireMarker.Core.Snapshot;

namespace WireMarker.Core.Tests
{
    internal static class Program
    {
        private static int _passed;
        private static int _failed;

        private static int Main()
        {
            try
            {
                Console.OutputEncoding = Encoding.UTF8;
            }
            catch
            {
                // Кодировка консоли может быть недоступна в неинтерактивном окружении.
            }

            Run("SnapshotValue: доступное и недоступное значение", SnapshotValueAvailability);
            Run("SnapshotValue: пустое значение отличается от недоступного", SnapshotValueEmptyVsUnavailable);
            Run("SnapshotValue: равенство и hash", SnapshotValueEquality);
            Run("SnapshotList: копия и недоступный список", SnapshotListCopyAndUnavailable);
            Run("InstallationPlace: шкафы SC и CC различаются", InstallationPlaceCabinets);
            Run("InstallationPlace: узел FR не является шкафом", InstallationPlaceNode);
            Run("InstallationPlace: пустое и недоступное обозначение", InstallationPlaceEmptyAndUnavailable);
            Run("InstallationPlace: монтажное место не подменяет место установки", InstallationPlaceSeparateStructures);
            Run("InstallationPlace: составные обозначения не классифицируются", InstallationPlaceCompositeUnknown);
            Run("SnapshotDiagnostic: нормализация необязательных полей", DiagnosticNormalization);
            Run("ConnectionSnapshot: цвет/номер провода отдельно от графики", ConnectionWireColorVsGraphicalColor);
            Run("ProjectSnapshot: UTC, статус и неизменяемые коллекции", ProjectSnapshotCopiesCollections);
            Run("ProjectSnapshotBuilder: пустой проект — Complete", BuilderEmptyProject);
            Run("ProjectSnapshotBuilder: null вместо списка — Failed", BuilderNullSequence);
            Run("ProjectSnapshotBuilder: ошибка получения списка — Failed", BuilderListFailure);
            Run("ProjectSnapshotBuilder: прерванный обход — Partial", BuilderTraversalInterrupted);
            Run("ProjectSnapshotBuilder: ошибка поля сохраняет данные и диагностику", BuilderFieldErrorPreservesData);

            Console.WriteLine();
            Console.WriteLine("Пройдено: {0}, провалено: {1}.", _passed, _failed);
            return _failed == 0 ? 0 : 1;
        }

        private static void Run(string name, Action test)
        {
            try
            {
                test();
                _passed++;
                Console.WriteLine("OK   " + name);
            }
            catch (Exception ex)
            {
                _failed++;
                Console.WriteLine("FAIL " + name + ": " + ex.Message);
            }
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        private static void AssertEqual<T>(T expected, T actual, string message)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
            {
                throw new InvalidOperationException(
                    string.Format("{0}. Ожидалось: '{1}', получено: '{2}'.", message, expected, actual));
            }
        }

        private static void SnapshotValueAvailability()
        {
            SnapshotValue<string> available = SnapshotValue<string>.Available("401");
            Assert(available.IsAvailable, "Доступное значение должно иметь IsAvailable = true.");
            AssertEqual("401", available.Value, "Значение доступного поля");
            AssertEqual("401", available.GetValueOrDefault("нет"), "Запасное значение не должно использоваться.");

            SnapshotValue<string> unavailable = SnapshotValue<string>.Unavailable();
            Assert(!unavailable.IsAvailable, "Недоступное значение должно иметь IsAvailable = false.");
            AssertEqual("нет", unavailable.GetValueOrDefault("нет"), "Запасное значение для недоступного поля.");

            bool threw = false;
            try
            {
                string ignored = unavailable.Value;
            }
            catch (InvalidOperationException)
            {
                threw = true;
            }

            Assert(threw, "Обращение к Value недоступного поля должно выбрасывать InvalidOperationException.");
        }

        private static void SnapshotValueEmptyVsUnavailable()
        {
            SnapshotValue<string> emptyString = SnapshotValue.Available(string.Empty);
            Assert(emptyString.IsAvailable, "Пустая строка — доступное значение.");
            AssertEqual(string.Empty, emptyString.Value, "Значение пустой строки");
            Assert(emptyString != SnapshotValue<string>.Unavailable(), "Пустая строка и недоступное значение различаются.");

            SnapshotValue<double?> emptyNumber = SnapshotValue.Available<double?>(null);
            Assert(emptyNumber.IsAvailable, "Пустое числовое значение доступно.");
            Assert(!emptyNumber.Value.HasValue, "Пустое число не имеет значения.");
            Assert(emptyNumber != SnapshotValue<double?>.Unavailable(), "Пустое число и недоступное число различаются.");

            SnapshotValue<bool?> emptyFlag = SnapshotValue.Available<bool?>(null);
            Assert(emptyFlag.IsAvailable && !emptyFlag.Value.HasValue, "Пустой признак доступен и не имеет значения.");
        }

        private static void SnapshotValueEquality()
        {
            SnapshotValue<int> first = SnapshotValue<int>.Available(8);
            SnapshotValue<int> second = SnapshotValue<int>.Available(8);
            SnapshotValue<int> third = SnapshotValue<int>.Available(9);
            Assert(first == second, "Одинаковые доступные значения равны.");
            AssertEqual(first.GetHashCode(), second.GetHashCode(), "Hash одинаковых значений.");
            Assert(first != third, "Разные значения не равны.");
            Assert(SnapshotValue<int>.Unavailable() == SnapshotValue<int>.Unavailable(), "Недоступные значения равны.");
            Assert(first != SnapshotValue<int>.Unavailable(), "Доступное и недоступное значения различаются.");
        }

        private static void SnapshotListCopyAndUnavailable()
        {
            var source = new List<string> { "8-1", "8-2" };
            SnapshotValue<IReadOnlyList<string>> snapshot = SnapshotList.Available(source);
            source.Add("8-3");

            Assert(snapshot.IsAvailable, "Список доступен.");
            AssertEqual(2, snapshot.Value.Count, "Список должен быть скопирован.");
            Assert(snapshot.Value is ReadOnlyCollection<string>, "Список должен быть доступен только для чтения.");

            var empty = new List<string>();
            SnapshotValue<IReadOnlyList<string>> emptySnapshot = SnapshotList.Available(empty);
            Assert(emptySnapshot.IsAvailable && emptySnapshot.Value.Count == 0, "Пустой список доступен.");

            SnapshotValue<IReadOnlyList<string>> unavailable = SnapshotList.Unavailable<string>();
            Assert(!unavailable.IsAvailable, "Недоступный список должен иметь IsAvailable = false.");
        }

        private static void InstallationPlaceCabinets()
        {
            InstallationPlaceSnapshot sc = InstallationPlaceSnapshot.FromDesignations(
                SnapshotValue<string>.Available("++0SC1"),
                SnapshotValue<string>.Available("+0SC1"));
            InstallationPlaceSnapshot cc = InstallationPlaceSnapshot.FromDesignations(
                SnapshotValue<string>.Available("++0CC1"),
                SnapshotValue<string>.Available("+0CC1"));

            AssertEqual(InstallationPlaceKind.Cabinet, sc.MountingLocationKind, "Классификация монтажного места +0SC1");
            AssertEqual(InstallationPlaceKind.Cabinet, cc.MountingLocationKind, "Классификация монтажного места +0CC1");
            AssertEqual("SC", sc.MountingLocation.LetterPart.Value, "Буквенная часть монтажного места +0SC1");
            AssertEqual("CC", cc.MountingLocation.LetterPart.Value, "Буквенная часть монтажного места +0CC1");
            AssertEqual("+0SC1", sc.MountingLocation.FullDesignation.Value, "Полное обозначение +0SC1 сохраняется.");
            AssertEqual("+0CC1", cc.MountingLocation.FullDesignation.Value, "Полное обозначение +0CC1 сохраняется.");
            AssertEqual("++0SC1", sc.InstallationSite.FullDesignation.Value, "Место установки ++0SC1 хранится отдельно.");
            AssertEqual("++0CC1", cc.InstallationSite.FullDesignation.Value, "Место установки ++0CC1 хранится отдельно.");
            Assert(sc.MountingLocation.FullDesignation.Value != cc.MountingLocation.FullDesignation.Value,
                "+0SC1 и +0CC1 — разные монтажные места.");

            InstallationPlaceSnapshot sc10 = InstallationPlaceSnapshot.FromDesignations(
                SnapshotValue<string>.Available("++0SC10"),
                SnapshotValue<string>.Available("+0SC10"));
            AssertEqual(InstallationPlaceKind.Cabinet, sc10.MountingLocationKind, "Цифровая часть +0SC10 не мешает классификации.");
            AssertEqual("+0SC10", sc10.MountingLocation.FullDesignation.Value, "Цифровая часть +0SC10 сохраняется.");
        }

        private static void InstallationPlaceNode()
        {
            InstallationPlaceSnapshot node = InstallationPlaceSnapshot.FromDesignations(
                SnapshotValue<string>.Available("++0FR1"),
                SnapshotValue<string>.Available("+0FR1"));
            AssertEqual(InstallationPlaceKind.Node, node.MountingLocationKind, "Узел +0FR1 не должен быть шкафом.");
            AssertEqual("FR", node.MountingLocation.LetterPart.Value, "Буквенная часть монтажного места +0FR1");
            AssertEqual("+0FR1", node.MountingLocation.FullDesignation.Value, "Обозначение +0FR1 сохраняется.");
            AssertEqual("++0FR1", node.InstallationSite.FullDesignation.Value, "Место установки ++0FR1 хранится отдельно.");
        }

        private static void InstallationPlaceEmptyAndUnavailable()
        {
            InstallationPlaceSnapshot empty = InstallationPlaceSnapshot.FromDesignations(
                SnapshotValue<string>.Available(string.Empty),
                SnapshotValue<string>.Available(string.Empty));
            Assert(empty.InstallationSite.FullDesignation.IsAvailable, "Пустое обозначение места установки доступно.");
            AssertEqual(string.Empty, empty.InstallationSite.FullDesignation.Value, "Пустое обозначение места установки.");
            AssertEqual(string.Empty, empty.InstallationSite.LetterPart.Value, "Пустая буквенная часть.");
            Assert(empty.MountingLocation.FullDesignation.IsAvailable, "Пустое монтажное место доступно.");
            AssertEqual(string.Empty, empty.MountingLocation.FullDesignation.Value, "Пустое монтажное место сохраняется как пустое значение.");
            AssertEqual(InstallationPlaceKind.Unknown, empty.MountingLocationKind, "Пустое монтажное место не классифицируется.");

            InstallationPlaceSnapshot unavailable = InstallationPlaceSnapshot.Unavailable();
            Assert(!unavailable.InstallationSite.FullDesignation.IsAvailable, "Недоступное обозначение места установки.");
            Assert(!unavailable.InstallationSite.LetterPart.IsAvailable, "Недоступная буквенная часть места установки.");
            Assert(!unavailable.MountingLocation.FullDesignation.IsAvailable, "Недоступное монтажное место.");
            AssertEqual(InstallationPlaceKind.Unknown, unavailable.MountingLocationKind, "Недоступное монтажное место не классифицируется.");
        }

        private static void InstallationPlaceSeparateStructures()
        {
            InstallationPlaceSnapshot node = InstallationPlaceSnapshot.FromDesignations(
                SnapshotValue<string>.Available("++0SC1"),
                SnapshotValue<string>.Available("+0FR1"));
            AssertEqual("++0SC1", node.InstallationSite.FullDesignation.Value, "Место установки сохраняется отдельно.");
            AssertEqual("+0FR1", node.MountingLocation.FullDesignation.Value, "Монтажное место сохраняется отдельно.");
            AssertEqual(InstallationPlaceKind.Node, node.MountingLocationKind,
                "NR-01 классифицирует монтажное место: +0FR1 — узел.");

            InstallationPlaceSnapshot cabinet = InstallationPlaceSnapshot.FromDesignations(
                SnapshotValue<string>.Available("++0FR1"),
                SnapshotValue<string>.Available("+0CC1"));
            AssertEqual("++0FR1", cabinet.InstallationSite.FullDesignation.Value, "Место установки ++0FR1.");
            AssertEqual("+0CC1", cabinet.MountingLocation.FullDesignation.Value, "Монтажное место +0CC1.");
            AssertEqual(InstallationPlaceKind.Cabinet, cabinet.MountingLocationKind,
                "Шкаф определяется по монтажному месту +0CC1.");

            InstallationPlaceSnapshot emptySiteWithCabinet = InstallationPlaceSnapshot.FromDesignations(
                SnapshotValue<string>.Available(string.Empty),
                SnapshotValue<string>.Available("+0SC1"));
            AssertEqual(string.Empty, emptySiteWithCabinet.InstallationSite.FullDesignation.Value,
                "Пустое место установки сохраняется.");
            AssertEqual("+0SC1", emptySiteWithCabinet.MountingLocation.FullDesignation.Value,
                "Монтажное место +0SC1 сохраняется.");
            AssertEqual(InstallationPlaceKind.Cabinet, emptySiteWithCabinet.MountingLocationKind,
                "При пустом месте установки классификация идёт по монтажному месту +0SC1.");

            InstallationPlaceSnapshot siteWithoutMounting = InstallationPlaceSnapshot.FromDesignations(
                SnapshotValue<string>.Available("++0SC1"),
                SnapshotValue<string>.Available(string.Empty));
            AssertEqual("++0SC1", siteWithoutMounting.InstallationSite.FullDesignation.Value,
                "Место установки ++0SC1 сохраняется.");
            AssertEqual(string.Empty, siteWithoutMounting.MountingLocation.FullDesignation.Value,
                "Пустое монтажное место сохраняется.");
            AssertEqual(InstallationPlaceKind.Unknown, siteWithoutMounting.MountingLocationKind,
                "Пустое монтажное место не классифицируется даже при заполненном месте установки.");
        }

        private static void InstallationPlaceCompositeUnknown()
        {
            string[] composite =
            {
                "+0SC1+0FR1",
                "=A+0SC1",
                "+0SC1.FR1",
                "+0SC1-FR1"
            };

            foreach (string raw in composite)
            {
                InstallationPlaceSnapshot snapshot = InstallationPlaceSnapshot.FromDesignations(
                    SnapshotValue<string>.Available("++0SC1"),
                    SnapshotValue<string>.Available(raw));
                AssertEqual(InstallationPlaceKind.Unknown, snapshot.MountingLocationKind,
                    "Составное монтажное место не классифицируется: " + raw);
                AssertEqual(raw, snapshot.MountingLocation.FullDesignation.Value,
                    "Полное исходное значение составного монтажного места сохраняется: " + raw);
                AssertEqual("++0SC1", snapshot.InstallationSite.FullDesignation.Value,
                    "Место установки сохраняется отдельно: " + raw);
            }
        }

        private static void DiagnosticNormalization()
        {
            SnapshotDiagnostic diagnostic = new SnapshotDiagnostic(
                SnapshotDiagnosticCode.ConnectionFieldUnavailable,
                DiagnosticSeverity.Warning,
                "Поле не прочитано",
                string.Empty,
                string.Empty);

            Assert(diagnostic.ConnectionId == null, "Пустой идентификатор соединения превращается в null.");
            Assert(diagnostic.Field == null, "Пустое имя поля превращается в null.");
            Assert(diagnostic.ToString().Contains("ConnectionFieldUnavailable"), "Строковое представление содержит код.");

            SnapshotDiagnostic scoped = new SnapshotDiagnostic(
                SnapshotDiagnosticCode.StartPinUnavailable,
                DiagnosticSeverity.Warning,
                "Вывод отсутствует",
                "42",
                "Connection.StartPin");
            AssertEqual("42", scoped.ConnectionId, "Идентификатор соединения сохраняется.");
            AssertEqual("Connection.StartPin", scoped.Field, "Имя поля сохраняется.");
        }

        private static void ConnectionWireColorVsGraphicalColor()
        {
            var crossSection = new WireCrossSectionSnapshot(
                SnapshotValue.Available<double?>(null),
                SnapshotValue.Available(string.Empty));
            var connection = new ConnectionSnapshot(
                "1",
                SnapshotValue<string>.Unavailable(),
                SnapshotValue<string>.Available(string.Empty),
                SnapshotValue<ConnectionEndSnapshot>.Unavailable(),
                SnapshotValue<ConnectionEndSnapshot>.Unavailable(),
                SnapshotValue<string>.Available(string.Empty),
                SnapshotList.Available(new ConnectionDefinitionPointSnapshot[0]),
                SnapshotList.Available(new PotentialDefinitionSnapshot[0]),
                SnapshotValue<string>.Available("BN"),
                SnapshotValue<string>.Available("16711680"),
                crossSection,
                SnapshotList.Available(new ArticleReferenceSnapshot[0]),
                SnapshotValue.Available<bool?>(null));

            AssertEqual("BN", connection.WireColorNumber.Value, "Цвет/номер провода сохраняется исходной строкой.");
            AssertEqual("16711680", connection.GraphicalLineColor.Value, "Графический цвет линии хранится отдельно.");
            Assert(connection.WireColorNumber.Value != connection.GraphicalLineColor.Value,
                "Цвет/номер провода не подменяется графическим цветом.");
            Assert(connection.Designation.IsAvailable && connection.Designation.Value == string.Empty,
                "Пустое обозначение доступно.");
            Assert(connection.DefinitionPoints.IsAvailable && connection.DefinitionPoints.Value.Count == 0,
                "Ноль точек определения — доступный пустой список.");
            Assert(connection.Start.IsAvailable == false, "Отсутствующий вывод — недоступное значение.");
            Assert(connection.CrossSection.Value.IsAvailable && !connection.CrossSection.Value.Value.HasValue,
                "Не заданное сечение — доступное пустое значение.");
            Assert(connection.CrossSection.Unit.IsAvailable && connection.CrossSection.Unit.Value == string.Empty,
                "Пустая единица сечения доступна.");
            Assert(connection.IsWriteProtected.IsAvailable && !connection.IsWriteProtected.Value.HasValue,
                "Пустой признак защиты доступен.");
        }

        private static void ProjectSnapshotCopiesCollections()
        {
            var connections = new List<ConnectionSnapshot>();
            var diagnostics = new List<SnapshotDiagnostic>
            {
                new SnapshotDiagnostic(SnapshotDiagnosticCode.ProjectUnavailable, DiagnosticSeverity.Info, "Тест")
            };

            var snapshot = new ProjectSnapshot(
                ProjectSnapshot.CurrentSchemaVersion,
                new DateTime(2026, 12, 24, 15, 0, 0, DateTimeKind.Local),
                SnapshotValue<string>.Available("Проект"),
                SnapshotValue<string>.Available(string.Empty),
                SnapshotValue.Available<bool?>(false),
                SnapshotReadStatus.Complete,
                connections,
                diagnostics);

            connections.Add(null);
            diagnostics.Add(null);

            AssertEqual(ProjectSnapshot.CurrentSchemaVersion, snapshot.SchemaVersion, "Версия схемы снимка.");
            AssertEqual(SnapshotReadStatus.Complete, snapshot.ReadStatus, "Статус снимка сохраняется.");
            Assert(snapshot.IsComplete, "Complete означает полный снимок.");
            AssertEqual(DateTimeKind.Utc, snapshot.CapturedAtUtc.Kind, "Время снимка приводится к UTC.");
            AssertEqual(0, snapshot.Connections.Count, "Коллекция соединений скопирована.");
            AssertEqual(1, snapshot.Diagnostics.Count, "Коллекция диагностики скопирована.");
            Assert(snapshot.Connections is ReadOnlyCollection<ConnectionSnapshot>, "Соединения доступны только для чтения.");
            Assert(snapshot.Diagnostics is ReadOnlyCollection<SnapshotDiagnostic>, "Диагностика доступна только для чтения.");
        }

        private static void BuilderEmptyProject()
        {
            var diagnostics = new List<SnapshotDiagnostic>();
            ProjectSnapshot snapshot = ProjectSnapshotBuilder.Collect(
                SnapshotValue<string>.Available("Пустой"),
                SnapshotValue<string>.Available(string.Empty),
                SnapshotValue.Available<bool?>(false),
                () => new ConnectionSnapshot[0],
                diagnostics);

            AssertEqual(SnapshotReadStatus.Complete, snapshot.ReadStatus, "Пустой проект — полный снимок.");
            Assert(snapshot.IsComplete, "Пустой проект считается полным снимком.");
            AssertEqual(0, snapshot.Connections.Count, "В пустом проекте нет соединений.");
            AssertEqual(0, snapshot.Diagnostics.Count, "Пустой проект не даёт диагностики.");
        }

        private static void BuilderNullSequence()
        {
            var diagnostics = new List<SnapshotDiagnostic>();
            ProjectSnapshot snapshot = ProjectSnapshotBuilder.Collect(
                SnapshotValue<string>.Available("Проект"),
                SnapshotValue<string>.Available(string.Empty),
                SnapshotValue.Available<bool?>(false),
                () => null,
                diagnostics);

            AssertEqual(SnapshotReadStatus.Failed, snapshot.ReadStatus, "null вместо списка — Failed.");
            Assert(!snapshot.IsComplete, "null не является полным снимком.");
            AssertEqual(0, snapshot.Connections.Count, "При null соединений нет.");
            AssertEqual(1, snapshot.Diagnostics.Count, "Отсутствие списка фиксируется в диагностике.");
            AssertEqual(SnapshotDiagnosticCode.ConnectionsReadFailed, snapshot.Diagnostics[0].Code, "Код отсутствия списка.");
            AssertEqual(DiagnosticSeverity.Error, snapshot.Diagnostics[0].Severity, "Важность отсутствия списка.");
        }

        private static void BuilderListFailure()
        {
            var diagnostics = new List<SnapshotDiagnostic>();
            ProjectSnapshot snapshot = ProjectSnapshotBuilder.Collect(
                SnapshotValue<string>.Available("Проект"),
                SnapshotValue<string>.Available(string.Empty),
                SnapshotValue.Available<bool?>(false),
                () => { throw new InvalidOperationException("Нет доступа к списку"); },
                diagnostics);

            AssertEqual(SnapshotReadStatus.Failed, snapshot.ReadStatus, "Ошибка получения списка — Failed.");
            Assert(!snapshot.IsComplete, "Failed не является полным снимком.");
            AssertEqual(0, snapshot.Connections.Count, "При ошибке списка соединений нет.");
            AssertEqual(1, snapshot.Diagnostics.Count, "Ошибка списка фиксируется в диагностике.");
            AssertEqual(SnapshotDiagnosticCode.ConnectionsReadFailed, snapshot.Diagnostics[0].Code, "Код ошибки списка.");
            AssertEqual(DiagnosticSeverity.Error, snapshot.Diagnostics[0].Severity, "Важность ошибки списка.");
            Assert(snapshot.Diagnostics[0].Message.Contains("Нет доступа к списку"), "Причина ошибки сохраняется.");
        }

        private static void BuilderTraversalInterrupted()
        {
            var diagnostics = new List<SnapshotDiagnostic>();
            ProjectSnapshot snapshot = ProjectSnapshotBuilder.Collect(
                SnapshotValue<string>.Available("Проект"),
                SnapshotValue<string>.Available(string.Empty),
                SnapshotValue.Available<bool?>(false),
                () => ThrowingConnections(),
                diagnostics);

            AssertEqual(SnapshotReadStatus.Partial, snapshot.ReadStatus, "Прерванный обход — Partial.");
            Assert(!snapshot.IsComplete, "Partial не является полным снимком.");
            AssertEqual(2, snapshot.Connections.Count, "Прочитанная часть соединений сохраняется.");
            AssertEqual(1, snapshot.Diagnostics.Count, "Прерывание обхода фиксируется в диагностике.");
            AssertEqual(SnapshotDiagnosticCode.ConnectionTraversalInterrupted, snapshot.Diagnostics[0].Code, "Код прерывания обхода.");
            AssertEqual(DiagnosticSeverity.Error, snapshot.Diagnostics[0].Severity, "Важность прерывания обхода.");
        }

        private static IEnumerable<ConnectionSnapshot> ThrowingConnections()
        {
            yield return CreateMinimalConnection("1");
            yield return CreateMinimalConnection("2");
            throw new InvalidOperationException("Обход прерван");
        }

        private static void BuilderFieldErrorPreservesData()
        {
            var diagnostics = new List<SnapshotDiagnostic>
            {
                new SnapshotDiagnostic(
                    SnapshotDiagnosticCode.ConnectionFieldUnavailable,
                    DiagnosticSeverity.Warning,
                    "Не удалось прочитать Connection.CONNECTION_WIRENUMBER: тест",
                    "1",
                    "Connection.CONNECTION_WIRENUMBER")
            };

            ConnectionSnapshot connection = CreateMinimalConnection("1");
            ProjectSnapshot snapshot = ProjectSnapshotBuilder.Collect(
                SnapshotValue<string>.Available("Проект"),
                SnapshotValue<string>.Available(string.Empty),
                SnapshotValue.Available<bool?>(false),
                () => new[] { connection },
                diagnostics);

            AssertEqual(SnapshotReadStatus.Complete, snapshot.ReadStatus, "Ошибка поля не делает снимок неполным.");
            Assert(snapshot.IsComplete, "Снимок остаётся полным при ошибке поля.");
            AssertEqual(1, snapshot.Connections.Count, "Соединение с ошибкой поля сохраняется.");
            AssertEqual(1, snapshot.Diagnostics.Count, "Диагностика ошибки поля сохраняется.");
            AssertEqual("1", snapshot.Diagnostics[0].ConnectionId, "Диагностика привязана к соединению.");
        }

        private static ConnectionSnapshot CreateMinimalConnection(string id)
        {
            return new ConnectionSnapshot(
                id,
                SnapshotValue<string>.Available("Circuit"),
                SnapshotValue<string>.Available("1"),
                SnapshotValue<ConnectionEndSnapshot>.Unavailable(),
                SnapshotValue<ConnectionEndSnapshot>.Unavailable(),
                SnapshotValue<string>.Available(string.Empty),
                SnapshotList.Available(new ConnectionDefinitionPointSnapshot[0]),
                SnapshotList.Available(new PotentialDefinitionSnapshot[0]),
                SnapshotValue<string>.Available(string.Empty),
                SnapshotValue<string>.Available(string.Empty),
                WireCrossSectionSnapshot.Unavailable(),
                SnapshotList.Available(new ArticleReferenceSnapshot[0]),
                SnapshotValue.Available<bool?>(false));
        }
    }
}
