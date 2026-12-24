namespace WireMarker.Core.Snapshot
{
    /// <summary>Ссылка на изделие, связанная с соединением или проводом.</summary>
    public sealed class ArticleReferenceSnapshot
    {
        public ArticleReferenceSnapshot(
            SnapshotValue<string> partNumber,
            SnapshotValue<string> variant,
            SnapshotValue<string> manufacturer)
        {
            PartNumber = partNumber;
            Variant = variant;
            Manufacturer = manufacturer;
        }

        /// <summary>Номер изделия (артикул).</summary>
        public SnapshotValue<string> PartNumber { get; private set; }

        /// <summary>Вариант изделия.</summary>
        public SnapshotValue<string> Variant { get; private set; }

        /// <summary>Производитель, если он доступен в свойствах ссылки.</summary>
        public SnapshotValue<string> Manufacturer { get; private set; }
    }
}
