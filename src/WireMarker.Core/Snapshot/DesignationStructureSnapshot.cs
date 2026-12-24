using System.Text;

namespace WireMarker.Core.Snapshot
{
    /// <summary>
    /// Одно структурное обозначение EPLAN в исходном виде. Значение хранится целиком,
    /// включая префикс и цифровые части. <see cref="LetterPart"/> — механически выделенные
    /// буквы для диагностики, а не самостоятельное инженерное правило.
    /// </summary>
    public sealed class DesignationStructureSnapshot
    {
        private DesignationStructureSnapshot(
            SnapshotValue<string> fullDesignation,
            SnapshotValue<string> letterPart)
        {
            FullDesignation = fullDesignation;
            LetterPart = letterPart;
        }

        /// <summary>Полное исходное обозначение структурного блока.</summary>
        public SnapshotValue<string> FullDesignation { get; private set; }

        /// <summary>Буквенная часть полного обозначения (только буквы, в исходном порядке).</summary>
        public SnapshotValue<string> LetterPart { get; private set; }

        /// <summary>Создаёт описание из исходного значения, не изменяя его.</summary>
        public static DesignationStructureSnapshot FromValue(SnapshotValue<string> fullDesignation)
        {
            if (!fullDesignation.IsAvailable)
            {
                return new DesignationStructureSnapshot(
                    SnapshotValue<string>.Unavailable(),
                    SnapshotValue<string>.Unavailable());
            }

            string raw = fullDesignation.Value ?? string.Empty;
            return new DesignationStructureSnapshot(
                SnapshotValue<string>.Available(raw),
                SnapshotValue<string>.Available(ExtractLetters(raw)));
        }

        private static string ExtractLetters(string designation)
        {
            if (string.IsNullOrEmpty(designation))
            {
                return string.Empty;
            }

            var letters = new StringBuilder(designation.Length);
            foreach (char c in designation)
            {
                if (char.IsLetter(c))
                {
                    letters.Append(c);
                }
            }

            return letters.ToString();
        }
    }
}
