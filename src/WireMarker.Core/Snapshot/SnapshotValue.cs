using System;
using System.Collections.Generic;
using System.Globalization;

namespace WireMarker.Core.Snapshot
{
    /// <summary>
    /// Поле снимка проекта. Различает два состояния: значение доступно (<see cref="IsAvailable"/> = true)
    /// и значение недоступно (прочитать не удалось или источник отсутствует).
    /// Пустое значение — это доступное значение пустого содержимого: пустая строка,
    /// пустой список или <c>null</c> для <see cref="Nullable{T}"/>.
    /// </summary>
    /// <typeparam name="T">Тип значения поля.</typeparam>
    public struct SnapshotValue<T> : IEquatable<SnapshotValue<T>>
    {
        private readonly bool _isAvailable;
        private readonly T _value;

        private SnapshotValue(T value)
        {
            _isAvailable = true;
            _value = value;
        }

        /// <summary>Признак того, что значение было прочитано из источника.</summary>
        public bool IsAvailable
        {
            get { return _isAvailable; }
        }

        /// <summary>Значение поля. Для недоступного поля выбрасывает <see cref="InvalidOperationException"/>.</summary>
        public T Value
        {
            get
            {
                if (!_isAvailable)
                {
                    throw new InvalidOperationException(
                        "Значение недоступно в снимке. Проверьте свойство IsAvailable.");
                }

                return _value;
            }
        }

        /// <summary>Создаёт доступное значение, в том числе пустое.</summary>
        public static SnapshotValue<T> Available(T value)
        {
            return new SnapshotValue<T>(value);
        }

        /// <summary>Создаёт недоступное значение.</summary>
        public static SnapshotValue<T> Unavailable()
        {
            return default(SnapshotValue<T>);
        }

        /// <summary>Возвращает значение либо запасное значение, если поле недоступно.</summary>
        public T GetValueOrDefault(T fallback)
        {
            return _isAvailable ? _value : fallback;
        }

        public bool Equals(SnapshotValue<T> other)
        {
            if (_isAvailable != other._isAvailable)
            {
                return false;
            }

            if (!_isAvailable)
            {
                return true;
            }

            return EqualityComparer<T>.Default.Equals(_value, other._value);
        }

        public override bool Equals(object obj)
        {
            return obj is SnapshotValue<T> && Equals((SnapshotValue<T>)obj);
        }

        public override int GetHashCode()
        {
            if (!_isAvailable)
            {
                return 0;
            }

            return EqualityComparer<T>.Default.GetHashCode(_value);
        }

        public override string ToString()
        {
            if (!_isAvailable)
            {
                return "<unavailable>";
            }

            return _value == null
                ? "<empty>"
                : Convert.ToString(_value, CultureInfo.InvariantCulture) ?? string.Empty;
        }

        public static bool operator ==(SnapshotValue<T> left, SnapshotValue<T> right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(SnapshotValue<T> left, SnapshotValue<T> right)
        {
            return !left.Equals(right);
        }
    }

    /// <summary>Вспомогательные фабрики для <see cref="SnapshotValue{T}"/>.</summary>
    public static class SnapshotValue
    {
        public static SnapshotValue<T> Available<T>(T value)
        {
            return SnapshotValue<T>.Available(value);
        }

        public static SnapshotValue<T> Unavailable<T>()
        {
            return SnapshotValue<T>.Unavailable();
        }
    }
}
