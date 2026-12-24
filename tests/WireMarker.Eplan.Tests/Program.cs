using System;
using System.Collections.Generic;
using System.Text;
using WireMarker.Core.Diagnostics;
using WireMarker.Core.Snapshot;
using WireMarker.Eplan;

namespace WireMarker.Eplan.Tests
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

            Run("F-01: цвет/номер провода сохраняется отдельно от графического цвета", WireColorNumberVsGraphicalColor);
            Run("F-01: пустой цвет/номер провода — доступное пустое значение", WireColorNumberEmpty);
            Run("F-01: номер жилы не трактуется как код цвета", WireColorNumberKeepsCoreNumber);
            Run("F-01: недоступный цвет/номер не подменяется графическим цветом", WireColorNumberUnavailable);
            Run("F-02: место установки и монтажное место сохраняются раздельно", InstallationSiteAndMountingLocationSeparate);
            Run("F-02: SC, CC и FR классифицируются по месту установки", InstallationSiteClassification);
            Run("F-02: пустое поле и составное обозначение", InstallationSiteEmptyAndComposite);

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

        private static RawConnectionData CreateRawConnection()
        {
            return new RawConnectionData
            {
                Id = "100",
                RepresentationType = SnapshotValue<string>.Available("Circuit"),
                PageName = SnapshotValue<string>.Available("1"),
                Designation = SnapshotValue<string>.Available(string.Empty)
            };
        }

        private static RawEndpointData CreateRawEndpoint()
        {
            return new RawEndpointData
            {
                PinDesignation = SnapshotValue<string>.Available("1"),
                PinName = SnapshotValue<string>.Available("1"),
                ConnectionPointType = SnapshotValue<string>.Available("Wireing"),
                SignalKind = SnapshotValue<string>.Available("Neutral"),
                PotentialKind = SnapshotValue<PotentialKind>.Available(PotentialKind.Plus),
                DeviceTag = SnapshotValue<string>.Available("-K1"),
                PageName = SnapshotValue<string>.Available("1")
            };
        }

        private static void WireColorNumberVsGraphicalColor()
        {
            RawConnectionData raw = CreateRawConnection();
            raw.WireColorNumber = SnapshotValue<string>.Available("BN");
            raw.GraphicalLineColor = SnapshotValue<string>.Available("16711680");

            ConnectionSnapshot snapshot = EplanSnapshotMapper.MapConnection(raw);

            AssertEqual("BN", snapshot.WireColorNumber.Value, "Цвет/номер провода сохраняется исходной строкой.");
            AssertEqual("16711680", snapshot.GraphicalLineColor.Value, "Графический цвет линии сохраняется отдельно.");
            Assert(snapshot.WireColorNumber.Value != snapshot.GraphicalLineColor.Value,
                "Снимок не должен подменять цвет/номер провода графическим цветом.");
        }

        private static void WireColorNumberEmpty()
        {
            RawConnectionData raw = CreateRawConnection();
            raw.WireColorNumber = SnapshotValue<string>.Available(string.Empty);
            raw.GraphicalLineColor = SnapshotValue<string>.Available("255");

            ConnectionSnapshot snapshot = EplanSnapshotMapper.MapConnection(raw);

            Assert(snapshot.WireColorNumber.IsAvailable, "Пустой цвет/номер провода доступен.");
            AssertEqual(string.Empty, snapshot.WireColorNumber.Value, "Пустое значение сохраняется.");
            AssertEqual("255", snapshot.GraphicalLineColor.Value, "Графический цвет не влияет на пустое значение.");
        }

        private static void WireColorNumberKeepsCoreNumber()
        {
            RawConnectionData raw = CreateRawConnection();
            raw.WireColorNumber = SnapshotValue<string>.Available("401");
            raw.GraphicalLineColor = SnapshotValue<string>.Available("255");

            ConnectionSnapshot snapshot = EplanSnapshotMapper.MapConnection(raw);

            AssertEqual("401", snapshot.WireColorNumber.Value, "Номер жилы сохраняется как исходная строка.");
            AssertEqual("255", snapshot.GraphicalLineColor.Value, "Графический цвет хранится отдельно.");
            Assert(snapshot.WireColorNumber.Value != snapshot.GraphicalLineColor.Value,
                "Номер жилы не выдаётся за код цвета.");
        }

        private static void WireColorNumberUnavailable()
        {
            RawConnectionData raw = CreateRawConnection();
            raw.WireColorNumber = SnapshotValue<string>.Unavailable();
            raw.GraphicalLineColor = SnapshotValue<string>.Available("255");
            raw.Designation = SnapshotValue<string>.Available("401");

            ConnectionSnapshot snapshot = EplanSnapshotMapper.MapConnection(raw);

            Assert(!snapshot.WireColorNumber.IsAvailable, "Недоступный цвет/номер провода остаётся недоступным.");
            AssertEqual("255", snapshot.GraphicalLineColor.Value, "Графический цвет хранится отдельно.");
            AssertEqual("401", snapshot.Designation.Value, "Остальные поля соединения сохраняются.");
        }

        private static void InstallationSiteAndMountingLocationSeparate()
        {
            RawEndpointData start = CreateRawEndpoint();
            start.InstallationSite = SnapshotValue<string>.Available("+0SC1");
            start.MountingLocation = SnapshotValue<string>.Available("+0FR1");

            RawEndpointData end = CreateRawEndpoint();
            end.InstallationSite = SnapshotValue<string>.Available("+0CC1");
            end.MountingLocation = SnapshotValue<string>.Available("+0FR2");

            RawConnectionData raw = CreateRawConnection();
            raw.Start = SnapshotValue<RawEndpointData>.Available(start);
            raw.End = SnapshotValue<RawEndpointData>.Available(end);

            ConnectionSnapshot snapshot = EplanSnapshotMapper.MapConnection(raw);
            InstallationPlaceSnapshot startPlace = snapshot.Start.Value.InstallationPlace;
            InstallationPlaceSnapshot endPlace = snapshot.End.Value.InstallationPlace;

            AssertEqual("+0SC1", startPlace.InstallationSite.FullDesignation.Value, "Место установки начала сохраняется полностью.");
            AssertEqual("+0FR1", startPlace.MountingLocation.FullDesignation.Value, "Монтажное место начала сохраняется отдельно.");
            AssertEqual("+0CC1", endPlace.InstallationSite.FullDesignation.Value, "Место установки конца сохраняется полностью.");
            AssertEqual("+0FR2", endPlace.MountingLocation.FullDesignation.Value, "Монтажное место конца сохраняется отдельно.");
            Assert(startPlace.InstallationSite.FullDesignation.Value != startPlace.MountingLocation.FullDesignation.Value,
                "Структурные блоки не смешиваются.");
        }

        private static void InstallationSiteClassification()
        {
            RawEndpointData start = CreateRawEndpoint();
            start.InstallationSite = SnapshotValue<string>.Available("+0SC1");
            start.MountingLocation = SnapshotValue<string>.Available("+0FR1");
            RawConnectionData raw = CreateRawConnection();
            raw.Start = SnapshotValue<RawEndpointData>.Available(start);
            InstallationPlaceSnapshot sc = EplanSnapshotMapper.MapConnection(raw).Start.Value.InstallationPlace;
            AssertEqual(InstallationPlaceKind.Cabinet, sc.InstallationSiteKind, "SC — шкаф.");

            start.InstallationSite = SnapshotValue<string>.Available("+0CC1");
            InstallationPlaceSnapshot cc = EplanSnapshotMapper.MapConnection(raw).Start.Value.InstallationPlace;
            AssertEqual(InstallationPlaceKind.Cabinet, cc.InstallationSiteKind, "CC — шкаф.");
            AssertEqual("+0CC1", cc.InstallationSite.FullDesignation.Value, "Полное значение CC сохраняется.");

            start.InstallationSite = SnapshotValue<string>.Available("+0FR1");
            InstallationPlaceSnapshot fr = EplanSnapshotMapper.MapConnection(raw).Start.Value.InstallationPlace;
            AssertEqual(InstallationPlaceKind.Node, fr.InstallationSiteKind, "FR — узел.");
            AssertEqual("+0FR1", fr.InstallationSite.FullDesignation.Value, "Полное значение FR сохраняется.");
        }

        private static void InstallationSiteEmptyAndComposite()
        {
            RawEndpointData start = CreateRawEndpoint();
            start.InstallationSite = SnapshotValue<string>.Available(string.Empty);
            start.MountingLocation = SnapshotValue<string>.Available("+0SC1");
            RawConnectionData raw = CreateRawConnection();
            raw.Start = SnapshotValue<RawEndpointData>.Available(start);

            InstallationPlaceSnapshot empty = EplanSnapshotMapper.MapConnection(raw).Start.Value.InstallationPlace;
            Assert(empty.InstallationSite.FullDesignation.IsAvailable, "Пустое место установки доступно.");
            AssertEqual(string.Empty, empty.InstallationSite.FullDesignation.Value, "Пустое место установки сохраняется.");
            AssertEqual(InstallationPlaceKind.Unknown, empty.InstallationSiteKind, "Пустое место установки не классифицируется.");
            AssertEqual("+0SC1", empty.MountingLocation.FullDesignation.Value, "Монтажное место сохраняется.");

            start.InstallationSite = SnapshotValue<string>.Available("+0SC1+0FR1");
            InstallationPlaceSnapshot composite = EplanSnapshotMapper.MapConnection(raw).Start.Value.InstallationPlace;
            AssertEqual(InstallationPlaceKind.Unknown, composite.InstallationSiteKind, "Составное обозначение не классифицируется.");
            AssertEqual("+0SC1+0FR1", composite.InstallationSite.FullDesignation.Value, "Составное обозначение сохраняется полностью.");
        }
    }
}
