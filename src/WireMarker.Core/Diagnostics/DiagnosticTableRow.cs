namespace WireMarker.Core.Diagnostics
{
    /// <summary>
    /// Строка диагностической таблицы соединения. Все значения уже приведены к строкам
    /// без изменения исходных строковых обозначений (ведущие нули и т. п. сохраняются).
    /// </summary>
    public sealed class DiagnosticTableRow
    {
        public string ConnectionId { get; set; }
        public string RepresentationType { get; set; }
        public string PageName { get; set; }

        public string StartDevice { get; set; }
        public string StartPin { get; set; }
        public string StartPotential { get; set; }
        public string StartMountingLocation { get; set; }
        public string StartInstallationSite { get; set; }
        public string StartPlaceKind { get; set; }
        public string StartPageName { get; set; }

        public string EndDevice { get; set; }
        public string EndPin { get; set; }
        public string EndPotential { get; set; }
        public string EndMountingLocation { get; set; }
        public string EndInstallationSite { get; set; }
        public string EndPlaceKind { get; set; }
        public string EndPageName { get; set; }

        public string DefinitionPointCount { get; set; }
        public string DefinitionPointDesignations { get; set; }
        public string DefinitionPointManualFlags { get; set; }
        public string DefinitionPointWriteProtected { get; set; }

        public string Designation { get; set; }
        public string WireColorNumber { get; set; }
        public string GraphicalLineColor { get; set; }
        public string CrossSection { get; set; }
        public string Articles { get; set; }
        public string IsWriteProtected { get; set; }
        public string Diagnostics { get; set; }
    }
}
