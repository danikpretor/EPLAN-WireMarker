using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using WireMarker.Core.Snapshot;

namespace WireMarker.Core.Diagnostics
{
    /// <summary>
    /// Формирует диагностический отчёт из снимка проекта. Не обращается к EPLAN SDK
    /// и может проверяться на подготовленных данных.
    /// </summary>
    public static class DiagnosticReportBuilder
    {
        public const string NotAvailable = "н/д";
        public const string NotSet = "не задано";

        public static DiagnosticReport BuildUnavailable(
            string platformVersion,
            string addInVersion,
            string error)
        {
            return new DiagnosticReport(
                platformVersion,
                addInVersion,
                string.Empty,
                string.Empty,
                null,
                error,
                new DiagnosticTableRow[0],
                new SnapshotDiagnostic[0],
                new string[0],
                new string[0],
                new string[0],
                new string[0],
                new string[0]);
        }

        public static DiagnosticReport Build(
            ProjectSnapshot snapshot,
            string platformVersion,
            string addInVersion)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            var rows = new List<DiagnosticTableRow>();
            var sc = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            var cc = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            var other = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            var unclassified = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            var sites = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (ConnectionSnapshot connection in snapshot.Connections)
            {
                rows.Add(BuildRow(connection, snapshot.Diagnostics));
                CollectPlaces(connection.Start, sc, cc, other, unclassified, sites);
                CollectPlaces(connection.End, sc, cc, other, unclassified, sites);
            }

            return new DiagnosticReport(
                platformVersion,
                addInVersion,
                FormatText(snapshot.ProjectName),
                FormatText(snapshot.ProjectFullName),
                snapshot.ReadStatus,
                string.Empty,
                rows,
                snapshot.Diagnostics,
                sc,
                cc,
                other,
                unclassified,
                sites);
        }

        public static DiagnosticTableRow BuildRow(
            ConnectionSnapshot connection,
            IReadOnlyList<SnapshotDiagnostic> allDiagnostics)
        {
            if (connection == null)
            {
                throw new ArgumentNullException(nameof(connection));
            }

            var row = new DiagnosticTableRow();
            row.ConnectionId = connection.Id;
            row.RepresentationType = FormatText(connection.RepresentationType);
            row.PageName = FormatText(connection.PageName);

            FillEndpoint(connection.Start, out string startDevice, out string startPin, out string startPotential,
                out string startMounting, out string startSite, out string startKind, out string startPage);
            row.StartDevice = startDevice;
            row.StartPin = startPin;
            row.StartPotential = startPotential;
            row.StartMountingLocation = startMounting;
            row.StartInstallationSite = startSite;
            row.StartPlaceKind = startKind;
            row.StartPageName = startPage;

            FillEndpoint(connection.End, out string endDevice, out string endPin, out string endPotential,
                out string endMounting, out string endSite, out string endKind, out string endPage);
            row.EndDevice = endDevice;
            row.EndPin = endPin;
            row.EndPotential = endPotential;
            row.EndMountingLocation = endMounting;
            row.EndInstallationSite = endSite;
            row.EndPlaceKind = endKind;
            row.EndPageName = endPage;

            FillDefinitionPoints(connection.DefinitionPoints, row);

            row.Designation = FormatText(connection.Designation);
            row.WireColorNumber = FormatText(connection.WireColorNumber);
            row.GraphicalLineColor = FormatText(connection.GraphicalLineColor);
            row.CrossSection = FormatCrossSection(connection.CrossSection);
            row.Articles = FormatArticles(connection.Articles);
            row.IsWriteProtected = FormatBool(connection.IsWriteProtected);
            row.Diagnostics = FormatConnectionDiagnostics(connection.Id, allDiagnostics);

            return row;
        }

        private static void FillEndpoint(
            SnapshotValue<ConnectionEndSnapshot> endpointValue,
            out string device,
            out string pin,
            out string potential,
            out string mountingLocation,
            out string installationSite,
            out string kind,
            out string pageName)
        {
            if (!endpointValue.IsAvailable || endpointValue.Value == null)
            {
                device = NotAvailable;
                pin = NotAvailable;
                potential = NotAvailable;
                mountingLocation = NotAvailable;
                installationSite = NotAvailable;
                kind = NotAvailable;
                pageName = NotAvailable;
                return;
            }

            ConnectionEndSnapshot endpoint = endpointValue.Value;
            device = FormatText(endpoint.DeviceTag);
            pin = FormatText(endpoint.PinDesignation);
            potential = FormatPotential(endpoint.PotentialKind);
            InstallationPlaceSnapshot place = endpoint.InstallationPlace
                ?? InstallationPlaceSnapshot.Unavailable();
            mountingLocation = FormatText(place.MountingLocation.FullDesignation);
            installationSite = FormatText(place.InstallationSite.FullDesignation);
            kind = place.MountingLocationKind.ToString();
            pageName = FormatText(endpoint.PageName);
        }

        private static void FillDefinitionPoints(
            SnapshotValue<IReadOnlyList<ConnectionDefinitionPointSnapshot>> pointsValue,
            DiagnosticTableRow row)
        {
            if (!pointsValue.IsAvailable || pointsValue.Value == null)
            {
                row.DefinitionPointCount = NotAvailable;
                row.DefinitionPointDesignations = NotAvailable;
                row.DefinitionPointManualFlags = NotAvailable;
                row.DefinitionPointWriteProtected = NotAvailable;
                return;
            }

            IReadOnlyList<ConnectionDefinitionPointSnapshot> points = pointsValue.Value;
            row.DefinitionPointCount = points.Count.ToString(CultureInfo.InvariantCulture);
            row.DefinitionPointDesignations = FormatPoints(points, p => FormatText(p.Designation));
            row.DefinitionPointManualFlags = FormatPoints(points, p => FormatBool(p.IsManual));
            row.DefinitionPointWriteProtected = FormatPoints(points, p => FormatBool(p.IsWriteProtected));
        }

        private static string FormatPoints(
            IReadOnlyList<ConnectionDefinitionPointSnapshot> points,
            Func<ConnectionDefinitionPointSnapshot, string> selector)
        {
            if (points.Count == 0)
            {
                return string.Empty;
            }

            var builder = new StringBuilder();
            for (int i = 0; i < points.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(" | ");
                }

                builder.Append('[').Append((i + 1).ToString(CultureInfo.InvariantCulture)).Append("] ");
                builder.Append(selector(points[i]));
            }

            return builder.ToString();
        }

        private static void CollectPlaces(
            SnapshotValue<ConnectionEndSnapshot> endpointValue,
            ISet<string> sc,
            ISet<string> cc,
            ISet<string> other,
            ISet<string> unclassified,
            ISet<string> sites)
        {
            if (!endpointValue.IsAvailable || endpointValue.Value == null)
            {
                return;
            }

            InstallationPlaceSnapshot place = endpointValue.Value.InstallationPlace
                ?? InstallationPlaceSnapshot.Unavailable();

            if (place.InstallationSite.FullDesignation.IsAvailable)
            {
                string site = place.InstallationSite.FullDesignation.Value ?? string.Empty;
                if (!string.IsNullOrEmpty(site))
                {
                    sites.Add(site);
                }
            }

            if (!place.MountingLocation.FullDesignation.IsAvailable)
            {
                return;
            }

            string mounting = place.MountingLocation.FullDesignation.Value ?? string.Empty;
            if (string.IsNullOrEmpty(mounting))
            {
                return;
            }

            string letters = place.MountingLocation.LetterPart.GetValueOrDefault(string.Empty);
            if (place.MountingLocationKind == InstallationPlaceKind.Cabinet
                && string.Equals(letters, "SC", StringComparison.OrdinalIgnoreCase))
            {
                sc.Add(mounting);
            }
            else if (place.MountingLocationKind == InstallationPlaceKind.Cabinet
                && string.Equals(letters, "CC", StringComparison.OrdinalIgnoreCase))
            {
                cc.Add(mounting);
            }
            else if (place.MountingLocationKind == InstallationPlaceKind.Node)
            {
                other.Add(mounting);
            }
            else
            {
                unclassified.Add(mounting);
            }
        }

        private static string FormatText(SnapshotValue<string> value)
        {
            if (!value.IsAvailable)
            {
                return NotAvailable;
            }

            return value.Value ?? string.Empty;
        }

        private static string FormatBool(SnapshotValue<bool?> value)
        {
            if (!value.IsAvailable)
            {
                return NotAvailable;
            }

            if (!value.Value.HasValue)
            {
                return NotSet;
            }

            return value.Value.Value ? "да" : "нет";
        }

        private static string FormatPotential(SnapshotValue<PotentialKind> value)
        {
            if (!value.IsAvailable)
            {
                return NotAvailable;
            }

            return value.Value.ToString();
        }

        private static string FormatCrossSection(WireCrossSectionSnapshot value)
        {
            if (value == null)
            {
                return NotAvailable;
            }

            string number;
            if (!value.Value.IsAvailable)
            {
                number = NotAvailable;
            }
            else if (!value.Value.Value.HasValue)
            {
                number = NotSet;
            }
            else
            {
                number = value.Value.Value.Value.ToString("0.####", CultureInfo.InvariantCulture);
            }

            string unit = FormatText(value.Unit);
            if (unit == NotAvailable)
            {
                return number;
            }

            if (unit == string.Empty)
            {
                return number;
            }

            return number + " " + unit;
        }

        private static string FormatArticles(SnapshotValue<IReadOnlyList<ArticleReferenceSnapshot>> value)
        {
            if (!value.IsAvailable)
            {
                return NotAvailable;
            }

            if (value.Value == null || value.Value.Count == 0)
            {
                return string.Empty;
            }

            var builder = new StringBuilder();
            for (int i = 0; i < value.Value.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append("; ");
                }

                ArticleReferenceSnapshot article = value.Value[i];
                builder.Append(FormatText(article.PartNumber));
                builder.Append(" (вар. ").Append(FormatText(article.Variant));
                builder.Append(", произв. ").Append(FormatText(article.Manufacturer));
                builder.Append(')');
            }

            return builder.ToString();
        }

        private static string FormatConnectionDiagnostics(
            string connectionId,
            IReadOnlyList<SnapshotDiagnostic> allDiagnostics)
        {
            if (allDiagnostics == null || allDiagnostics.Count == 0)
            {
                return string.Empty;
            }

            var messages = new List<string>();
            foreach (SnapshotDiagnostic diagnostic in allDiagnostics)
            {
                if (diagnostic != null && diagnostic.ConnectionId == connectionId)
                {
                    messages.Add(diagnostic.Code + ": " + diagnostic.Message);
                }
            }

            return string.Join(" | ", messages);
        }
    }
}
