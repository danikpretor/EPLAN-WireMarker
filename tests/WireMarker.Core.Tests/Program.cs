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
            Run("SnapshotDiagnostic: нормализация необязательных полей", DiagnosticNormalization);
            Run("ConnectionSnapshot: пустые и недоступные поля", ConnectionEmptyVsUnavailable);
            Run("ProjectSnapshot: UTC и неизменяемые коллекции", ProjectSnapshotCopiesCollections);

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
            InstallationPlaceSnapshot sc = InstallationPlaceSnapshot.FromDesignation(SnapshotValue<string>.Available("+0SC1"));
            InstallationPlaceSnapshot cc = InstallationPlaceSnapshot.FromDesignation(SnapshotValue<string>.Available("+0CC1"));

            AssertEqual(InstallationPlaceKind.Cabinet, sc.Kind, "Классификация +0SC1");
            AssertEqual(InstallationPlaceKind.Cabinet, cc.Kind, "Классификация +0CC1");
            AssertEqual("SC", sc.LetterPart.Value, "Буквенная часть +0SC1");
            AssertEqual("CC", cc.LetterPart.Value, "Буквенная часть +0CC1");
            AssertEqual("+0SC1", sc.Designation.Value, "Полное обозначение +0SC1 сохраняется.");
            AssertEqual("+0CC1", cc.Designation.Value, "Полное обозначение +0CC1 сохраняется.");
            Assert(sc.Designation.Value != cc.Designation.Value, "+0SC1 и +0CC1 — разные места установки.");

            InstallationPlaceSnapshot sc10 = InstallationPlaceSnapshot.FromDesignation(SnapshotValue<string>.Available("+0SC10"));
            AssertEqual(InstallationPlaceKind.Cabinet, sc10.Kind, "Цифровая часть +0SC10 не мешает классификации.");
            AssertEqual("+0SC10", sc10.Designation.Value, "Цифровая часть +0SC10 сохраняется.");
        }

        private static void InstallationPlaceNode()
        {
            InstallationPlaceSnapshot node = InstallationPlaceSnapshot.FromDesignation(SnapshotValue<string>.Available("+0FR1"));
            AssertEqual(InstallationPlaceKind.Node, node.Kind, "Узел +0FR1 не должен быть шкафом.");
            AssertEqual("FR", node.LetterPart.Value, "Буквенная часть +0FR1");
            AssertEqual("+0FR1", node.Designation.Value, "Обозначение +0FR1 сохраняется.");
        }

        private static void InstallationPlaceEmptyAndUnavailable()
        {
            InstallationPlaceSnapshot empty = InstallationPlaceSnapshot.FromDesignation(SnapshotValue<string>.Available(string.Empty));
            Assert(empty.Designation.IsAvailable, "Пустое обозначение места установки доступно.");
            AssertEqual(string.Empty, empty.Designation.Value, "Пустое обозначение места установки.");
            AssertEqual(string.Empty, empty.LetterPart.Value, "Пустая буквенная часть.");
            AssertEqual(InstallationPlaceKind.Unknown, empty.Kind, "Пустое место установки не классифицируется.");

            InstallationPlaceSnapshot unavailable = InstallationPlaceSnapshot.Unavailable();
            Assert(!unavailable.Designation.IsAvailable, "Недоступное обозначение места установки.");
            Assert(!unavailable.LetterPart.IsAvailable, "Недоступная буквенная часть.");
            AssertEqual(InstallationPlaceKind.Unknown, unavailable.Kind, "Недоступное место установки не классифицируется.");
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

        private static void ConnectionEmptyVsUnavailable()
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
                SnapshotValue<string>.Unavailable(),
                crossSection,
                SnapshotList.Available(new ArticleReferenceSnapshot[0]),
                SnapshotValue.Available<bool?>(null));

            AssertEqual("1", connection.Id, "Идентификатор соединения");
            Assert(connection.Designation.IsAvailable, "Пустое обозначение доступно.");
            AssertEqual(string.Empty, connection.Designation.Value, "Пустое обозначение.");
            Assert(connection.DefinitionPoints.IsAvailable && connection.DefinitionPoints.Value.Count == 0, "Ноль точек определения — доступный пустой список.");
            Assert(connection.Start.IsAvailable == false, "Отсутствующий вывод — недоступное значение.");
            Assert(connection.CrossSection.Value.IsAvailable && !connection.CrossSection.Value.Value.HasValue, "Не заданное сечение — доступное пустое значение.");
            Assert(connection.CrossSection.Unit.IsAvailable && connection.CrossSection.Unit.Value == string.Empty, "Пустая единица сечения доступна.");
            Assert(connection.Color.IsAvailable == false, "Недоступный цвет отличается от пустой строки.");
            Assert(connection.IsWriteProtected.IsAvailable && !connection.IsWriteProtected.Value.HasValue, "Пустой признак защиты доступен.");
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
                connections,
                diagnostics);

            connections.Add(null);
            diagnostics.Add(null);

            AssertEqual(ProjectSnapshot.CurrentSchemaVersion, snapshot.SchemaVersion, "Версия схемы снимка.");
            AssertEqual(DateTimeKind.Utc, snapshot.CapturedAtUtc.Kind, "Время снимка приводится к UTC.");
            AssertEqual(0, snapshot.Connections.Count, "Коллекция соединений скопирована.");
            AssertEqual(1, snapshot.Diagnostics.Count, "Коллекция диагностики скопирована.");
            Assert(snapshot.Connections is ReadOnlyCollection<ConnectionSnapshot>, "Соединения доступны только для чтения.");
            Assert(snapshot.Diagnostics is ReadOnlyCollection<SnapshotDiagnostic>, "Диагностика доступна только для чтения.");
            AssertEqual(0, connections.Count - 1, "Исходный список не влияет на снимок.");
        }
    }
}
