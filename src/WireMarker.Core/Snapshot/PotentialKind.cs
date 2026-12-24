namespace WireMarker.Core.Snapshot
{
    /// <summary>
    /// Тип потенциала вывода в терминах EPLAN. Значения перечислены без попытки
    /// определить полярность по чётности или иным косвенным признакам (NR-05).
    /// </summary>
    public enum PotentialKind
    {
        /// <summary>Тип не распознан или не задан.</summary>
        Unknown = 0,

        /// <summary>Нейтральный тип.</summary>
        Neutral,

        /// <summary>Фаза L.</summary>
        L,

        /// <summary>Нейтраль N.</summary>
        N,

        /// <summary>Защитный проводник PE.</summary>
        PE,

        /// <summary>Плюс (EPLAN Plus).</summary>
        Plus,

        /// <summary>Минус (EPLAN Minus).</summary>
        Minus,

        /// <summary>Тип M. Трактовка не согласована (D05).</summary>
        M,

        /// <summary>Тип SH.</summary>
        SH,

        /// <summary>Тип PEN.</summary>
        PEN
    }
}
