namespace WireMarker.Core.Diagnostics
{
    /// <summary>Код диагностики чтения снимка.</summary>
    public enum SnapshotDiagnosticCode
    {
        Unknown = 0,

        /// <summary>Не удалось получить открытый проект.</summary>
        ProjectUnavailable,

        /// <summary>Не удалось получить список соединений проекта (ошибка получения коллекции).</summary>
        ConnectionsReadFailed,

        /// <summary>Обход списка соединений прерван; прочитанная часть сохранена.</summary>
        ConnectionTraversalInterrupted,

        /// <summary>Не удалось прочитать свойство соединения.</summary>
        ConnectionFieldUnavailable,

        /// <summary>Не удалось прочитать начальный вывод соединения.</summary>
        StartPinUnavailable,

        /// <summary>Не удалось прочитать конечный вывод соединения.</summary>
        EndPinUnavailable,

        /// <summary>Не удалось прочитать список точек определения соединения.</summary>
        DefinitionPointsUnavailable,

        /// <summary>Не удалось прочитать свойство точки определения соединения.</summary>
        DefinitionPointFieldUnavailable,

        /// <summary>Не удалось прочитать список определений потенциалов.</summary>
        PotentialDefinitionsUnavailable,

        /// <summary>Не удалось прочитать свойство определения потенциала.</summary>
        PotentialDefinitionFieldUnavailable,

        /// <summary>Не удалось прочитать список ссылок на изделия.</summary>
        ArticlesUnavailable,

        /// <summary>Не удалось прочитать свойство ссылки на изделие.</summary>
        ArticleFieldUnavailable,

        /// <summary>Не удалось прочитать свойство вывода или его устройства.</summary>
        EndpointFieldUnavailable,

        /// <summary>Не удалось прочитать место установки выводов соединения.</summary>
        InstallationPlaceUnavailable
    }
}
