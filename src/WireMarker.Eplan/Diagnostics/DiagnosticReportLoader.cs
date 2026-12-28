using System;
using WireMarker.Core.Diagnostics;
using WireMarker.Core.Snapshot;

namespace WireMarker.Eplan.Diagnostics
{
    /// <summary>Загрузка диагностического отчёта из текущего открытого проекта EPLAN.</summary>
    public static class DiagnosticReportLoader
    {
        public static DiagnosticReport Load()
        {
            string platformVersion = PlatformInfo.GetVersion();
            string addInVersion = PlatformInfo.GetAddInVersion();
            try
            {
                var reader = new EplanSnapshotReader();
                ProjectSnapshot snapshot;
                string error;
                if (reader.TryReadCurrentProject(out snapshot, out error))
                {
                    return DiagnosticReportBuilder.Build(snapshot, platformVersion, addInVersion);
                }

                return DiagnosticReportBuilder.BuildUnavailable(
                    platformVersion,
                    addInVersion,
                    error ?? "Проект не прочитан.");
            }
            catch (Exception ex)
            {
                return DiagnosticReportBuilder.BuildUnavailable(
                    platformVersion,
                    addInVersion,
                    "Не удалось прочитать проект EPLAN: " + ex.Message);
            }
        }
    }
}
