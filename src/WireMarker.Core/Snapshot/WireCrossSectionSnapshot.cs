namespace WireMarker.Core.Snapshot
{
    /// <summary>
    /// Сечение проводника с единицей измерения. Значение и единица хранятся раздельно:
    /// недоступное значение отличается от пустого (не заданного в EPLAN).
    /// </summary>
    public sealed class WireCrossSectionSnapshot
    {
        public WireCrossSectionSnapshot(
            SnapshotValue<double?> value,
            SnapshotValue<string> unit)
        {
            Value = value;
            Unit = unit;
        }

        /// <summary>Числовое значение сечения. Доступное null — значение в EPLAN не задано.</summary>
        public SnapshotValue<double?> Value { get; private set; }

        /// <summary>Единица измерения в виде, полученном из EPLAN (например, мм²).</summary>
        public SnapshotValue<string> Unit { get; private set; }

        /// <summary>Сечение недоступно целиком.</summary>
        public static WireCrossSectionSnapshot Unavailable()
        {
            return new WireCrossSectionSnapshot(
                SnapshotValue<double?>.Unavailable(),
                SnapshotValue<string>.Unavailable());
        }
    }
}
