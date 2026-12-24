namespace WireMarker.Core.Snapshot
{
    /// <summary>Определение потенциала, привязанное к соединению.</summary>
    public sealed class PotentialDefinitionSnapshot
    {
        public PotentialDefinitionSnapshot(
            SnapshotValue<string> name,
            SnapshotValue<string> signalName,
            SnapshotValue<string> rawPotentialType)
        {
            Name = name;
            SignalName = signalName;
            RawPotentialType = rawPotentialType;
        }

        /// <summary>Имя потенциала.</summary>
        public SnapshotValue<string> Name { get; private set; }

        /// <summary>Имя сигнала.</summary>
        public SnapshotValue<string> SignalName { get; private set; }

        /// <summary>
        /// Тип потенциала в исходном строковом виде из EPLAN (свойство POTENTIAL_TYPE).
        /// Не преобразуется в полярность в ядре.
        /// </summary>
        public SnapshotValue<string> RawPotentialType { get; private set; }
    }
}
