namespace WireMarker.Core.Snapshot
{
    /// <summary>Точка определения соединения: место, где EPLAN хранит обозначение и признаки защиты.</summary>
    public sealed class ConnectionDefinitionPointSnapshot
    {
        public ConnectionDefinitionPointSnapshot(
            string id,
            SnapshotValue<string> designation,
            SnapshotValue<bool?> isManual,
            SnapshotValue<bool?> isWriteProtected,
            SnapshotValue<string> pageName)
        {
            Id = id ?? string.Empty;
            Designation = designation;
            IsManual = isManual;
            IsWriteProtected = isWriteProtected;
            PageName = pageName;
        }

        /// <summary>Идентификатор объекта EPLAN в виде строки; в ядре используется как непрозрачный.</summary>
        public string Id { get; private set; }

        /// <summary>Обозначение соединения в этой точке (CONNECTION_DESIGNATION).</summary>
        public SnapshotValue<string> Designation { get; private set; }

        /// <summary>Признак ручного значения (CDP_SET_AS_MANUAL). Доступный null — значение не задано.</summary>
        public SnapshotValue<bool?> IsManual { get; private set; }

        /// <summary>Признак защиты объекта от записи.</summary>
        public SnapshotValue<bool?> IsWriteProtected { get; private set; }

        /// <summary>Имя листа, на котором расположена точка определения.</summary>
        public SnapshotValue<string> PageName { get; private set; }
    }
}
