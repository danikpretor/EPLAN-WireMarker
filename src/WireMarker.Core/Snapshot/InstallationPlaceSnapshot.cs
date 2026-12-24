namespace WireMarker.Core.Snapshot
{
    /// <summary>Вид монтажного места по правилу NR-01.</summary>
    public enum InstallationPlaceKind
    {
        /// <summary>
        /// Монтажное место отсутствует, не распознано или является составным/неоднозначным.
        /// Составные обозначения не трактуются до отдельного решения.
        /// </summary>
        Unknown = 0,

        /// <summary>Шкаф: буквенная часть монтажного места SC или CC.</summary>
        Cabinet,

        /// <summary>Узел/место, не являющееся шкафом (например, +0FR1).</summary>
        Node
    }

    /// <summary>
    /// Структурные обозначения места установки и монтажного места.
    /// Поля хранятся раздельно и не подменяют друг друга:
    /// <see cref="InstallationSite"/> — место установки (EPLAN
    /// DESIGNATION_FULLPLACEOFINSTALLATION_WITHPREFIX, #1440, префикс «++»),
    /// <see cref="MountingLocation"/> — монтажное место (EPLAN
    /// DESIGNATION_FULLLOCATION_WITHPREFIX, #1240, префикс «+»).
    /// Классификация NR-01 строится только по <see cref="MountingLocation"/>.
    /// </summary>
    public sealed class InstallationPlaceSnapshot
    {
        private InstallationPlaceSnapshot(
            DesignationStructureSnapshot installationSite,
            DesignationStructureSnapshot mountingLocation,
            InstallationPlaceKind mountingLocationKind)
        {
            InstallationSite = installationSite;
            MountingLocation = mountingLocation;
            MountingLocationKind = mountingLocationKind;
        }

        /// <summary>
        /// Место установки (installation site, #1440, «++») в полном исходном виде.
        /// Хранится отдельно и не участвует в классификации NR-01.
        /// </summary>
        public DesignationStructureSnapshot InstallationSite { get; private set; }

        /// <summary>
        /// Монтажное место (mounting location, #1240, «+») в полном исходном виде.
        /// Является источником классификации NR-01.
        /// </summary>
        public DesignationStructureSnapshot MountingLocation { get; private set; }

        /// <summary>
        /// Классификация NR-01 по <see cref="MountingLocation"/>.
        /// Составные обозначения и обозначения без ведущего «+» получают Unknown.
        /// </summary>
        public InstallationPlaceKind MountingLocationKind { get; private set; }

        /// <summary>Создаёт описание из двух независимых структурных значений.</summary>
        public static InstallationPlaceSnapshot FromDesignations(
            SnapshotValue<string> installationSite,
            SnapshotValue<string> mountingLocation)
        {
            DesignationStructureSnapshot site = DesignationStructureSnapshot.FromValue(installationSite);
            DesignationStructureSnapshot location = DesignationStructureSnapshot.FromValue(mountingLocation);
            return new InstallationPlaceSnapshot(site, location, ClassifyMountingLocation(location));
        }

        /// <summary>Создаёт описание недоступных структурных значений.</summary>
        public static InstallationPlaceSnapshot Unavailable()
        {
            return FromDesignations(
                SnapshotValue<string>.Unavailable(),
                SnapshotValue<string>.Unavailable());
        }

        private static InstallationPlaceKind ClassifyMountingLocation(DesignationStructureSnapshot location)
        {
            if (!location.FullDesignation.IsAvailable)
            {
                return InstallationPlaceKind.Unknown;
            }

            string raw = location.FullDesignation.Value ?? string.Empty;
            string trimmed = raw.Trim();
            if (trimmed.Length == 0 || !IsSimpleMountingLocation(trimmed))
            {
                return InstallationPlaceKind.Unknown;
            }

            string letters = location.LetterPart.GetValueOrDefault(string.Empty);
            if (string.Equals(letters, "SC", System.StringComparison.OrdinalIgnoreCase)
                || string.Equals(letters, "CC", System.StringComparison.OrdinalIgnoreCase))
            {
                return InstallationPlaceKind.Cabinet;
            }

            return letters.Length > 0 ? InstallationPlaceKind.Node : InstallationPlaceKind.Unknown;
        }

        private static bool IsSimpleMountingLocation(string designation)
        {
            if (designation.Length < 2 || designation[0] != '+')
            {
                return false;
            }

            for (int i = 1; i < designation.Length; i++)
            {
                char c = designation[i];
                if (c == '+' || c == '=' || c == '-' || c == '.' || c == ' '
                    || c == '/' || c == '\\' || c == ',')
                {
                    return false;
                }
            }

            return true;
        }
    }
}
