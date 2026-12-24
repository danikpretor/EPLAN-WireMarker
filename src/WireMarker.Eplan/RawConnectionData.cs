using System.Collections.Generic;
using WireMarker.Core.Snapshot;

namespace WireMarker.Eplan
{
    /// <summary>
    /// Сырые данные одного конца соединения, извлечённые из EPLAN.
    /// Используются для отделения чтения EPLAN от сборки контракта снимка.
    /// </summary>
    public sealed class RawEndpointData
    {
        public SnapshotValue<string> PinDesignation { get; set; }
        public SnapshotValue<string> PinName { get; set; }
        public SnapshotValue<string> ConnectionPointType { get; set; }
        public SnapshotValue<string> SignalKind { get; set; }
        public SnapshotValue<PotentialKind> PotentialKind { get; set; }
        public SnapshotValue<string> DeviceTag { get; set; }

        /// <summary>DESIGNATION_FULLPLACEOFINSTALLATION_WITHPREFIX (#1440, «++»); хранится отдельно.</summary>
        public SnapshotValue<string> InstallationSite { get; set; }

        /// <summary>DESIGNATION_FULLLOCATION_WITHPREFIX (#1240, «+»); источник классификации NR-01.</summary>
        public SnapshotValue<string> MountingLocation { get; set; }

        public SnapshotValue<string> PageName { get; set; }
    }

    /// <summary>
    /// Сырые данные соединения, извлечённые из EPLAN. Поля по умолчанию недоступны.
    /// </summary>
    public sealed class RawConnectionData
    {
        public string Id { get; set; }
        public SnapshotValue<string> RepresentationType { get; set; }
        public SnapshotValue<string> PageName { get; set; }
        public SnapshotValue<RawEndpointData> Start { get; set; }
        public SnapshotValue<RawEndpointData> End { get; set; }
        public SnapshotValue<string> Designation { get; set; }
        public SnapshotValue<IReadOnlyList<ConnectionDefinitionPointSnapshot>> DefinitionPoints { get; set; }
        public SnapshotValue<IReadOnlyList<PotentialDefinitionSnapshot>> PotentialDefinitions { get; set; }

        /// <summary>CONNECTION_WIRENUMBER (#31004): цвет/номер провода исходной строкой.</summary>
        public SnapshotValue<string> WireColorNumber { get; set; }

        /// <summary>CONNECTION_ACL_COLOR (#31005): графический цвет линии автосоединения.</summary>
        public SnapshotValue<string> GraphicalLineColor { get; set; }

        public SnapshotValue<double?> CrossSectionValue { get; set; }
        public SnapshotValue<string> CrossSectionUnit { get; set; }
        public SnapshotValue<IReadOnlyList<ArticleReferenceSnapshot>> Articles { get; set; }
        public SnapshotValue<bool?> IsWriteProtected { get; set; }
    }
}
