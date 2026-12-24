using System;
using System.Collections.Generic;
using WireMarker.Core.Diagnostics;

namespace WireMarker.Core.Snapshot
{
    /// <summary>
    /// Сборка снимка проекта с явным различением:
    /// пустого проекта (Complete, 0 соединений),
    /// ошибки получения списка соединений (Failed),
    /// прерванного обхода списка (Partial, прочитанная часть сохранена),
    /// ошибок отдельных полей (Complete, диагностика сохранена).
    /// </summary>
    public static class ProjectSnapshotBuilder
    {
        /// <summary>
        /// Формирует снимок. Исключение фабрики списка даёт статус Failed,
        /// исключение при перечислении списка — статус Partial с уже прочитанными соединениями.
        /// </summary>
        public static ProjectSnapshot Collect(
            SnapshotValue<string> projectName,
            SnapshotValue<string> projectFullName,
            SnapshotValue<bool?> isReadOnly,
            Func<IEnumerable<ConnectionSnapshot>> connectionsFactory,
            IList<SnapshotDiagnostic> diagnostics)
        {
            if (connectionsFactory == null)
            {
                throw new ArgumentNullException(nameof(connectionsFactory));
            }

            if (diagnostics == null)
            {
                throw new ArgumentNullException(nameof(diagnostics));
            }

            var connections = new List<ConnectionSnapshot>();
            IEnumerable<ConnectionSnapshot> sequence;
            try
            {
                sequence = connectionsFactory();
            }
            catch (Exception ex)
            {
                diagnostics.Add(new SnapshotDiagnostic(
                    SnapshotDiagnosticCode.ConnectionsReadFailed,
                    DiagnosticSeverity.Error,
                    "Не удалось получить список соединений проекта: " + ex.Message,
                    null,
                    "Connections"));
                return new ProjectSnapshot(
                    ProjectSnapshot.CurrentSchemaVersion,
                    DateTime.UtcNow,
                    projectName,
                    projectFullName,
                    isReadOnly,
                    SnapshotReadStatus.Failed,
                    connections,
                    diagnostics);
            }

            SnapshotReadStatus readStatus;
            if (sequence == null)
            {
                diagnostics.Add(new SnapshotDiagnostic(
                    SnapshotDiagnosticCode.ConnectionsReadFailed,
                    DiagnosticSeverity.Error,
                    "Источник вернул отсутствующий список соединений проекта.",
                    null,
                    "Connections"));
                readStatus = SnapshotReadStatus.Failed;
            }
            else
            {
                try
                {
                    foreach (ConnectionSnapshot connection in sequence)
                    {
                        if (connection != null)
                        {
                            connections.Add(connection);
                        }
                    }

                    readStatus = SnapshotReadStatus.Complete;
                }
                catch (Exception ex)
                {
                    diagnostics.Add(new SnapshotDiagnostic(
                        SnapshotDiagnosticCode.ConnectionTraversalInterrupted,
                        DiagnosticSeverity.Error,
                        "Обход списка соединений прерван: " + ex.Message,
                        null,
                        "Connections"));
                    readStatus = SnapshotReadStatus.Partial;
                }
            }

            return new ProjectSnapshot(
                ProjectSnapshot.CurrentSchemaVersion,
                DateTime.UtcNow,
                projectName,
                projectFullName,
                isReadOnly,
                readStatus,
                connections,
                diagnostics);
        }
    }
}
