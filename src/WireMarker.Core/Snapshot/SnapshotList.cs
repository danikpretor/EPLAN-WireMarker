using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace WireMarker.Core.Snapshot
{
    /// <summary>
    /// Фабрики для полей-списков снимка. Списки копируются и доступны только для чтения,
    /// чтобы снимок не зависел от изменяемых коллекций адаптера.
    /// </summary>
    public static class SnapshotList
    {
        /// <summary>Создаёт доступный список (в том числе пустой).</summary>
        public static SnapshotValue<IReadOnlyList<T>> Available<T>(IEnumerable<T> items)
        {
            if (items == null)
            {
                throw new ArgumentNullException(nameof(items));
            }

            return SnapshotValue<IReadOnlyList<T>>.Available(
                new ReadOnlyCollection<T>(new List<T>(items)));
        }

        /// <summary>Создаёт недоступный список.</summary>
        public static SnapshotValue<IReadOnlyList<T>> Unavailable<T>()
        {
            return SnapshotValue<IReadOnlyList<T>>.Unavailable();
        }
    }
}
