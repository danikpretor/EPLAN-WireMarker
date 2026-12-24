using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using WireMarker.Core.Diagnostics;

namespace WireMarker.Core.Snapshot
{
    /// <summary>
    /// Снимок проекта для анализа соединений. Не содержит ссылок на объекты EPLAN SDK
    /// и не изменяет проект. Все коллекции доступны только для чтения.
    /// Статус полноты снимка задаётся <see cref="ReadStatus"/>.
    /// </summary>
    public sealed class ProjectSnapshot
    {
        /// <summary>Версия контракта снимка.</summary>
        public const string CurrentSchemaVersion = "1.0";

        public ProjectSnapshot(
            string schemaVersion,
            DateTime capturedAtUtc,
            SnapshotValue<string> projectName,
            SnapshotValue<string> projectFullName,
            SnapshotValue<bool?> isReadOnly,
            SnapshotReadStatus readStatus,
            IEnumerable<ConnectionSnapshot> connections,
            IEnumerable<SnapshotDiagnostic> diagnostics)
        {
            if (string.IsNullOrWhiteSpace(schemaVersion))
            {
                throw new ArgumentException("Версия схемы снимка не задана.", nameof(schemaVersion));
            }

            SchemaVersion = schemaVersion;
            CapturedAtUtc = capturedAtUtc.Kind == DateTimeKind.Utc
                ? capturedAtUtc
                : capturedAtUtc.ToUniversalTime();
            ProjectName = projectName;
            ProjectFullName = projectFullName;
            IsReadOnly = isReadOnly;
            ReadStatus = readStatus;
            Connections = Copy(connections, nameof(connections));
            Diagnostics = Copy(diagnostics, nameof(diagnostics));
        }

        /// <summary>Версия контракта снимка.</summary>
        public string SchemaVersion { get; private set; }

        /// <summary>Момент формирования снимка в UTC.</summary>
        public DateTime CapturedAtUtc { get; private set; }

        /// <summary>Имя проекта EPLAN.</summary>
        public SnapshotValue<string> ProjectName { get; private set; }

        /// <summary>Полный путь к проекту EPLAN.</summary>
        public SnapshotValue<string> ProjectFullName { get; private set; }

        /// <summary>Признак проекта, открытого только для чтения.</summary>
        public SnapshotValue<bool?> IsReadOnly { get; private set; }

        /// <summary>
        /// Полнота снимка: Complete, Partial (обход прерван) или Failed (список соединений не получен).
        /// Ошибка отдельного свойства не меняет статус: поле становится недоступным,
        /// остальные данные и диагностика сохраняются.
        /// </summary>
        public SnapshotReadStatus ReadStatus { get; private set; }

        /// <summary>Признак полного снимка: список соединений получен и обойдён целиком.</summary>
        public bool IsComplete
        {
            get { return ReadStatus == SnapshotReadStatus.Complete; }
        }

        /// <summary>Соединения проекта. Для пустого проекта — доступный пустой список.</summary>
        public IReadOnlyList<ConnectionSnapshot> Connections { get; private set; }

        /// <summary>Диагностика чтения снимка (глобальная и по отдельным соединениям).</summary>
        public IReadOnlyList<SnapshotDiagnostic> Diagnostics { get; private set; }

        private static IReadOnlyList<T> Copy<T>(IEnumerable<T> items, string parameterName)
        {
            if (items == null)
            {
                throw new ArgumentNullException(parameterName);
            }

            return new ReadOnlyCollection<T>(new List<T>(items));
        }
    }
}
