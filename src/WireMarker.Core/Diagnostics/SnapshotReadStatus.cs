namespace WireMarker.Core.Diagnostics
{
    /// <summary>Статус полноты снимка проекта.</summary>
    public enum SnapshotReadStatus
    {
        /// <summary>
        /// Список соединений получен и обойдён полностью. Ошибки чтения отдельных полей
        /// отражаются в диагностике и не меняют статус на Partial или Failed.
        /// </summary>
        Complete = 0,

        /// <summary>
        /// Обход списка соединений прерван после чтения части соединений.
        /// Прочитанная часть сохранена в снимке.
        /// </summary>
        Partial = 1,

        /// <summary>Список соединений получить не удалось; снимок не содержит соединений.</summary>
        Failed = 2
    }
}
