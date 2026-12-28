using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace WireMarker.Core.Diagnostics
{
    /// <summary>Готовый диагностический отчёт для показа и локальной выгрузки CSV.</summary>
    public sealed class DiagnosticReport
    {
        public DiagnosticReport(
            string platformVersion,
            string addInVersion,
            string projectName,
            string projectFullName,
            SnapshotReadStatus? readStatus,
            string error,
            IEnumerable<DiagnosticTableRow> rows,
            IEnumerable<SnapshotDiagnostic> diagnostics,
            IEnumerable<string> cabinetsSc,
            IEnumerable<string> cabinetsCc,
            IEnumerable<string> otherPlaces,
            IEnumerable<string> unclassifiedPlaces,
            IEnumerable<string> installationSites)
        {
            PlatformVersion = platformVersion ?? string.Empty;
            AddInVersion = addInVersion ?? string.Empty;
            ProjectName = projectName ?? string.Empty;
            ProjectFullName = projectFullName ?? string.Empty;
            ReadStatus = readStatus;
            Error = error ?? string.Empty;
            Rows = Copy(rows);
            Diagnostics = Copy(diagnostics);
            CabinetsSc = Copy(cabinetsSc);
            CabinetsCc = Copy(cabinetsCc);
            OtherPlaces = Copy(otherPlaces);
            UnclassifiedPlaces = Copy(unclassifiedPlaces);
            InstallationSites = Copy(installationSites);
        }

        public string PlatformVersion { get; private set; }
        public string AddInVersion { get; private set; }
        public string ProjectName { get; private set; }
        public string ProjectFullName { get; private set; }
        public SnapshotReadStatus? ReadStatus { get; private set; }
        public string Error { get; private set; }
        public IReadOnlyList<DiagnosticTableRow> Rows { get; private set; }
        public IReadOnlyList<SnapshotDiagnostic> Diagnostics { get; private set; }
        public IReadOnlyList<string> CabinetsSc { get; private set; }
        public IReadOnlyList<string> CabinetsCc { get; private set; }
        public IReadOnlyList<string> OtherPlaces { get; private set; }
        public IReadOnlyList<string> UnclassifiedPlaces { get; private set; }
        public IReadOnlyList<string> InstallationSites { get; private set; }

        public bool HasSnapshot
        {
            get { return ReadStatus.HasValue; }
        }

        public bool IsProjectReadAvailable
        {
            get
            {
                return ReadStatus == SnapshotReadStatus.Complete
                    || ReadStatus == SnapshotReadStatus.Partial;
            }
        }

        public string StatusText
        {
            get
            {
                if (!ReadStatus.HasValue)
                {
                    return string.IsNullOrEmpty(Error)
                        ? "Проект не прочитан."
                        : Error;
                }

                switch (ReadStatus.Value)
                {
                    case SnapshotReadStatus.Complete:
                        return "Complete — список соединений прочитан полностью";
                    case SnapshotReadStatus.Partial:
                        return "Partial — обход соединений прерван, данные неполные";
                    case SnapshotReadStatus.Failed:
                        return string.IsNullOrEmpty(Error)
                            ? "Failed — список соединений не получен"
                            : "Failed — " + Error;
                    default:
                        return ReadStatus.Value.ToString();
                }
            }
        }

        private static IReadOnlyList<T> Copy<T>(IEnumerable<T> items)
        {
            if (items == null)
            {
                return new ReadOnlyCollection<T>(new List<T>());
            }

            return new ReadOnlyCollection<T>(new List<T>(items));
        }
    }
}
