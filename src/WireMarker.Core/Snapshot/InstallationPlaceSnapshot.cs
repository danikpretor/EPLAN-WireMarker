using System;
using System.Text;

namespace WireMarker.Core.Snapshot
{
    /// <summary>Вид места установки по правилу NR-01.</summary>
    public enum InstallationPlaceKind
    {
        /// <summary>Место установки отсутствует или не распознано.</summary>
        Unknown = 0,

        /// <summary>Шкаф: буквенная часть SC или CC.</summary>
        Cabinet,

        /// <summary>Узел/место установки, не являющееся шкафом (например, +0FR1).</summary>
        Node
    }

    /// <summary>
    /// Место установки снимка. Хранит полное исходное обозначение вместе с цифровыми частями
    /// (например, +0SC1 и +0CC1 — разные места установки) и его классификацию по NR-01.
    /// </summary>
    public sealed class InstallationPlaceSnapshot
    {
        private InstallationPlaceSnapshot(
            SnapshotValue<string> designation,
            SnapshotValue<string> letterPart,
            InstallationPlaceKind kind)
        {
            Designation = designation;
            LetterPart = letterPart;
            Kind = kind;
        }

        /// <summary>Полное обозначение места установки в виде, полученном из EPLAN.</summary>
        public SnapshotValue<string> Designation { get; private set; }

        /// <summary>Буквенная часть обозначения места установки.</summary>
        public SnapshotValue<string> LetterPart { get; private set; }

        /// <summary>Классификация по NR-01. Для недоступного или пустого обозначения — Unknown.</summary>
        public InstallationPlaceKind Kind { get; private set; }

        /// <summary>Создаёт описание места установки из исходного обозначения.</summary>
        public static InstallationPlaceSnapshot FromDesignation(SnapshotValue<string> designation)
        {
            if (!designation.IsAvailable)
            {
                return new InstallationPlaceSnapshot(
                    designation,
                    SnapshotValue<string>.Unavailable(),
                    InstallationPlaceKind.Unknown);
            }

            string letters = ExtractLetters(designation.Value);
            return new InstallationPlaceSnapshot(
                SnapshotValue<string>.Available(designation.Value ?? string.Empty),
                SnapshotValue<string>.Available(letters),
                Classify(letters));
        }

        /// <summary>Создаёт описание недоступного места установки.</summary>
        public static InstallationPlaceSnapshot Unavailable()
        {
            return FromDesignation(SnapshotValue<string>.Unavailable());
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

        private static InstallationPlaceKind Classify(string letters)
        {
            if (string.IsNullOrEmpty(letters))
            {
                return InstallationPlaceKind.Unknown;
            }

            if (string.Equals(letters, "SC", StringComparison.OrdinalIgnoreCase)
                || string.Equals(letters, "CC", StringComparison.OrdinalIgnoreCase))
            {
                return InstallationPlaceKind.Cabinet;
            }

            return InstallationPlaceKind.Node;
        }
    }
}
