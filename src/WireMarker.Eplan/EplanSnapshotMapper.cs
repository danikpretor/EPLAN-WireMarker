using System;
using WireMarker.Core.Snapshot;

namespace WireMarker.Eplan
{
    /// <summary>
    /// Преобразование сырых данных EPLAN в контракты снимка. Не обращается к EPLAN SDK
    /// и может проверяться на подготовленных данных вне EPLAN.
    /// </summary>
    public static class EplanSnapshotMapper
    {
        /// <summary>Собирает снимок соединения, сохраняя цвет/номер провода отдельно от графики.</summary>
        public static ConnectionSnapshot MapConnection(RawConnectionData raw)
        {
            if (raw == null)
            {
                throw new ArgumentNullException(nameof(raw));
            }

            return new ConnectionSnapshot(
                raw.Id ?? string.Empty,
                raw.RepresentationType,
                raw.PageName,
                MapEndpoint(raw.Start),
                MapEndpoint(raw.End),
                raw.Designation,
                raw.DefinitionPoints,
                raw.PotentialDefinitions,
                raw.WireColorNumber,
                raw.GraphicalLineColor,
                new WireCrossSectionSnapshot(raw.CrossSectionValue, raw.CrossSectionUnit),
                raw.Articles,
                raw.IsWriteProtected);
        }

        /// <summary>
        /// Собирает снимок конца соединения с раздельными местом установки (#1440, «++»)
        /// и монтажным местом (#1240, «+»). Классификация NR-01 строится по монтажному месту.
        /// </summary>
        public static SnapshotValue<ConnectionEndSnapshot> MapEndpoint(SnapshotValue<RawEndpointData> raw)
        {
            if (!raw.IsAvailable || raw.Value == null)
            {
                return SnapshotValue<ConnectionEndSnapshot>.Unavailable();
            }

            RawEndpointData endpoint = raw.Value;
            InstallationPlaceSnapshot place = InstallationPlaceSnapshot.FromDesignations(
                endpoint.InstallationSite,
                endpoint.MountingLocation);

            return SnapshotValue<ConnectionEndSnapshot>.Available(
                new ConnectionEndSnapshot(
                    endpoint.PinDesignation,
                    endpoint.PinName,
                    endpoint.ConnectionPointType,
                    endpoint.SignalKind,
                    endpoint.PotentialKind,
                    endpoint.DeviceTag,
                    place,
                    endpoint.PageName));
        }
    }
}
