using System.Collections.Generic;

namespace WireMarker.Core.Snapshot
{
    /// <summary>
    /// Соединение проекта в снимке. Хранит исходные данные EPLAN без расчёта новых обозначений:
    /// концы, точки определения, потенциалы, цвет/номер провода, сечение и изделия.
    /// </summary>
    public sealed class ConnectionSnapshot
    {
        public ConnectionSnapshot(
            string id,
            SnapshotValue<string> representationType,
            SnapshotValue<string> pageName,
            SnapshotValue<ConnectionEndSnapshot> start,
            SnapshotValue<ConnectionEndSnapshot> end,
            SnapshotValue<string> designation,
            SnapshotValue<IReadOnlyList<ConnectionDefinitionPointSnapshot>> definitionPoints,
            SnapshotValue<IReadOnlyList<PotentialDefinitionSnapshot>> potentialDefinitions,
            SnapshotValue<string> wireColorNumber,
            SnapshotValue<string> graphicalLineColor,
            WireCrossSectionSnapshot crossSection,
            SnapshotValue<IReadOnlyList<ArticleReferenceSnapshot>> articles,
            SnapshotValue<bool?> isWriteProtected)
        {
            Id = id ?? string.Empty;
            RepresentationType = representationType;
            PageName = pageName;
            Start = start;
            End = end;
            Designation = designation;
            DefinitionPoints = definitionPoints;
            PotentialDefinitions = potentialDefinitions;
            WireColorNumber = wireColorNumber;
            GraphicalLineColor = graphicalLineColor;
            CrossSection = crossSection ?? WireCrossSectionSnapshot.Unavailable();
            Articles = articles;
            IsWriteProtected = isWriteProtected;
        }

        /// <summary>Идентификатор соединения в EPLAN в виде строки; в ядре используется как непрозрачный.</summary>
        public string Id { get; private set; }

        /// <summary>Тип представления соединения в EPLAN (Circuit, CircuitSingleLine и т. д.).</summary>
        public SnapshotValue<string> RepresentationType { get; private set; }

        /// <summary>Имя листа соединения.</summary>
        public SnapshotValue<string> PageName { get; private set; }

        /// <summary>Начальный конец (StartPin). Недоступен, если вывод отсутствует или не прочитан.</summary>
        public SnapshotValue<ConnectionEndSnapshot> Start { get; private set; }

        /// <summary>Конечный конец (EndPin). Недоступен, если вывод отсутствует или не прочитан.</summary>
        public SnapshotValue<ConnectionEndSnapshot> End { get; private set; }

        /// <summary>
        /// Действующее обозначение соединения из свойств соединения (CONNECTION_DESIGNATION).
        /// Исходное значение, а не предложение WireMarker.
        /// </summary>
        public SnapshotValue<string> Designation { get; private set; }

        /// <summary>Точки определения соединения. Пустой список означает их отсутствие.</summary>
        public SnapshotValue<IReadOnlyList<ConnectionDefinitionPointSnapshot>> DefinitionPoints { get; private set; }

        /// <summary>Определения потенциалов соединения.</summary>
        public SnapshotValue<IReadOnlyList<PotentialDefinitionSnapshot>> PotentialDefinitions { get; private set; }

        /// <summary>
        /// Цвет/номер провода (EPLAN CONNECTION_WIRENUMBER, #31004) в исходной строке EPLAN.
        /// Значение не нормализуется и не трактуется как код цвета: это может быть цвет
        /// (например, BN, BK, OG), номер жилы или пустая строка. Не путать с графическим
        /// цветом линии автосоединения <see cref="GraphicalLineColor"/>.
        /// </summary>
        public SnapshotValue<string> WireColorNumber { get; private set; }

        /// <summary>
        /// Графический цвет линии автосоединения (EPLAN CONNECTION_ACL_COLOR, #31005).
        /// Хранится отдельно и не используется как цвет/номер провода.
        /// </summary>
        public SnapshotValue<string> GraphicalLineColor { get; private set; }

        /// <summary>Сечение проводника и единица измерения.</summary>
        public WireCrossSectionSnapshot CrossSection { get; private set; }

        /// <summary>Ссылки на изделия, привязанные к соединению.</summary>
        public SnapshotValue<IReadOnlyList<ArticleReferenceSnapshot>> Articles { get; private set; }

        /// <summary>Признак защиты соединения от записи.</summary>
        public SnapshotValue<bool?> IsWriteProtected { get; private set; }
    }
}
