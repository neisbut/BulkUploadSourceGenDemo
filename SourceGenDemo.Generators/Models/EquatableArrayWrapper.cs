using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace SourceGenDemo.Generators.Models
{
    internal readonly struct EquatableArrayWrapper<T>(T[] array) : IEquatable<EquatableArrayWrapper<T>>
    {
        public readonly T[] Value = array;

        public readonly bool Equals(EquatableArrayWrapper<T> other)
        {
            return Value.SequenceEqual(other.Value);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public override readonly bool Equals(object obj)
        {
            return obj is EquatableArrayWrapper<T> array && Equals(array);
        }

        public override readonly int GetHashCode()
        {
            unchecked
            {
                return Value.Aggregate(0, static (h, col) => h * 31 + (col?.GetHashCode() ?? 0));
            }
        }

        public static bool operator ==(EquatableArrayWrapper<T> left, EquatableArrayWrapper<T> right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(EquatableArrayWrapper<T> left, EquatableArrayWrapper<T> right)
        {
            return !left.Equals(right);
        }

        public static implicit operator EquatableArrayWrapper<T>(T[] array) => new(array);
    }
}
