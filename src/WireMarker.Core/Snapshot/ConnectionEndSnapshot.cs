namespace WireMarker.Core.Snapshot
{
    /// <summary>Один конец соединения: вывод, его устройство и место установки.</summary>
    public sealed class ConnectionEndSnapshot
    {
        public ConnectionEndSnapshot(
            SnapshotValue<string> pinDesignation,
            SnapshotValue<string> pinName,
            SnapshotValue<string> connectionPointType,
            SnapshotValue<string> signalKind,
            SnapshotValue<PotentialKind> potentialKind,
            SnapshotValue<string> deviceTag,
            InstallationPlaceSnapshot installationPlace,
            SnapshotValue<string> pageName)
        {
            PinDesignation = pinDesignation;
            PinName = pinName;
            ConnectionPointType = connectionPointType;
            SignalKind = signalKind;
            PotentialKind = potentialKind;
            DeviceTag = deviceTag;
            InstallationPlace = installationPlace ?? InstallationPlaceSnapshot.Unavailable();
            PageName = pageName;
        }

        /// <summary>Обозначение вывода (например, 1, L, PE).</summary>
        public SnapshotValue<string> PinDesignation { get; private set; }

        /// <summary>Имя вывода.</summary>
        public SnapshotValue<string> PinName { get; private set; }

        /// <summary>Тип точки подключения в терминах EPLAN (Wireing, Jumper, Direct и т. д.).</summary>
        public SnapshotValue<string> ConnectionPointType { get; private set; }

        /// <summary>Тип сигнала в терминах EPLAN; используется как исходные данные для диагностики.</summary>
        public SnapshotValue<string> SignalKind { get; private set; }

        /// <summary>Тип потенциала вывода. Не означает направление питания и полярность цепи.</summary>
        public SnapshotValue<PotentialKind> PotentialKind { get; private set; }

        /// <summary>Полное обозначение устройства (функции), которому принадлежит вывод.</summary>
        public SnapshotValue<string> DeviceTag { get; private set; }

        /// <summary>Место установки устройства с классификацией по NR-01.</summary>
        public InstallationPlaceSnapshot InstallationPlace { get; private set; }

        /// <summary>Имя листа, на котором расположена функция.</summary>
        public SnapshotValue<string> PageName { get; private set; }
    }
}
