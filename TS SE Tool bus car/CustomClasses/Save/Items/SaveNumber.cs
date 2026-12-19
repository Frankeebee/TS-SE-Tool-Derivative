using System;
using System.Globalization;
using System.Numerics;

namespace TS_SE_Tool.Save.Items
{
    /// <summary>
    /// 存档标量用的任意精度整数，保留原始文本以便原样写回。
    /// </summary>
    public struct SaveNumber : IComparable<SaveNumber>, IComparable, IEquatable<SaveNumber>
    {
        private const int MaxNumericTextLength = 1024;
        internal const int MaxCollectionCapacity = 1000000;

        private readonly BigInteger _value;
        private readonly string _lexeme;
        private readonly bool _isInteger;
        private readonly bool _isNil;

        private SaveNumber(BigInteger value, string lexeme, bool isInteger, bool isNil)
        {
            _value = value;
            _lexeme = lexeme;
            _isInteger = isInteger;
            _isNil = isNil;
        }

        internal BigInteger Value
        {
            get { return _value; }
        }

        internal bool IsInteger
        {
            get { return _isInteger; }
        }

        internal bool IsNil
        {
            get { return _isNil; }
        }

        internal bool IsNegative
        {
            get { return _value.Sign < 0; }
        }

        internal static SaveNumber Parse(string text)
        {
            string lexeme = (text ?? string.Empty).Trim();
            BigInteger value;

            if (TryParseInteger(lexeme, out value))
            {
                return new SaveNumber(value, lexeme, true, false);
            }

            bool isNil = string.Equals(lexeme, "nil", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(lexeme, "null", StringComparison.OrdinalIgnoreCase);
            return new SaveNumber(BigInteger.Zero, lexeme, false, isNil);
        }

        internal static bool TryParseInteger(string text, out BigInteger value)
        {
            value = BigInteger.Zero;
            string lexeme = (text ?? string.Empty).Trim();
            if (lexeme.Length == 0 || lexeme.Length > MaxNumericTextLength)
            {
                return false;
            }

            if (BigInteger.TryParse(lexeme, NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
            {
                return true;
            }

            string hex = null;
            if (lexeme.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            {
                hex = lexeme.Substring(2);
            }
            else if (lexeme.StartsWith("&", StringComparison.Ordinal))
            {
                hex = lexeme.Substring(1);
            }

            if (string.IsNullOrEmpty(hex))
            {
                return false;
            }

            BigInteger parsed = BigInteger.Zero;
            foreach (char c in hex)
            {
                int digit;
                if (c >= '0' && c <= '9') digit = c - '0';
                else if (c >= 'a' && c <= 'f') digit = c - 'a' + 10;
                else if (c >= 'A' && c <= 'F') digit = c - 'A' + 10;
                else return false;
                parsed = parsed * 16 + digit;
            }

            value = parsed;
            return true;
        }

        private static SaveNumber FromInteger(BigInteger value)
        {
            return new SaveNumber(value, null, true, false);
        }

        internal static int ParseCapacity(string text, SiiNBlockCore owner, string currentLine)
        {
            BigInteger parsed;
            if (TryParseInteger(text, out parsed) &&
                parsed >= BigInteger.Zero &&
                parsed <= new BigInteger(MaxCollectionCapacity))
            {
                return (int)parsed;
            }

            if (owner != null)
            {
                owner.PreserveRawLine(currentLine);
            }
            return 0;
        }

        internal static int ParseIndex(string text, SiiNBlockCore owner, string currentLine, int upperExclusive)
        {
            BigInteger parsed;
            if (TryParseInteger(text, out parsed) &&
                parsed >= BigInteger.Zero &&
                parsed < new BigInteger(Math.Max(0, upperExclusive)))
            {
                return (int)parsed;
            }

            if (owner != null)
            {
                owner.PreserveRawLine(currentLine);
            }
            return -1;
        }

        internal int ClampToInt32()
        {
            if (_value < new BigInteger(int.MinValue)) return int.MinValue;
            if (_value > new BigInteger(int.MaxValue)) return int.MaxValue;
            return (int)_value;
        }

        internal byte ClampToByte()
        {
            if (_value < BigInteger.Zero) return byte.MinValue;
            if (_value > new BigInteger(byte.MaxValue)) return byte.MaxValue;
            return (byte)_value;
        }

        internal short ClampToInt16()
        {
            if (_value < new BigInteger(short.MinValue)) return short.MinValue;
            if (_value > new BigInteger(short.MaxValue)) return short.MaxValue;
            return (short)_value;
        }

        internal ushort ClampToUInt16()
        {
            if (_value < BigInteger.Zero) return ushort.MinValue;
            if (_value > new BigInteger(ushort.MaxValue)) return ushort.MaxValue;
            return (ushort)_value;
        }

        internal uint ClampToUInt32()
        {
            if (_value < BigInteger.Zero) return uint.MinValue;
            if (_value > new BigInteger(uint.MaxValue)) return uint.MaxValue;
            return (uint)_value;
        }

        internal long ClampToInt64()
        {
            if (_value < new BigInteger(long.MinValue)) return long.MinValue;
            if (_value > new BigInteger(long.MaxValue)) return long.MaxValue;
            return (long)_value;
        }

        internal ulong ClampToUInt64()
        {
            if (_value < BigInteger.Zero) return ulong.MinValue;
            if (_value > new BigInteger(ulong.MaxValue)) return ulong.MaxValue;
            return (ulong)_value;
        }

        internal decimal ClampToDecimal()
        {
            if (_value < new BigInteger(decimal.MinValue)) return decimal.MinValue;
            if (_value > new BigInteger(decimal.MaxValue)) return decimal.MaxValue;
            return (decimal)_value;
        }

        public override string ToString()
        {
            if (_lexeme != null) return _lexeme;
            return _value.ToString(CultureInfo.InvariantCulture);
        }

        public int CompareTo(SaveNumber other)
        {
            return _value.CompareTo(other._value);
        }

        public int CompareTo(object obj)
        {
            if (obj == null) return 1;
            if (!(obj is SaveNumber)) throw new ArgumentException("Object is not a SaveNumber.");
            return CompareTo((SaveNumber)obj);
        }

        public bool Equals(SaveNumber other)
        {
            return _value.Equals(other._value);
        }

        public override bool Equals(object obj)
        {
            return obj is SaveNumber && Equals((SaveNumber)obj);
        }

        public override int GetHashCode()
        {
            return _value.GetHashCode();
        }

        public static implicit operator SaveNumber(byte value) { return FromInteger(new BigInteger(value)); }
        public static implicit operator SaveNumber(sbyte value) { return FromInteger(new BigInteger(value)); }
        public static implicit operator SaveNumber(short value) { return FromInteger(new BigInteger(value)); }
        public static implicit operator SaveNumber(ushort value) { return FromInteger(new BigInteger(value)); }
        public static implicit operator SaveNumber(int value) { return FromInteger(new BigInteger(value)); }
        public static implicit operator SaveNumber(uint value) { return FromInteger(new BigInteger(value)); }
        public static implicit operator SaveNumber(long value) { return FromInteger(new BigInteger(value)); }
        public static implicit operator SaveNumber(ulong value) { return FromInteger(new BigInteger(value)); }
        public static implicit operator SaveNumber(BigInteger value) { return FromInteger(value); }

        public static implicit operator SaveNumber(decimal value)
        {
            return FromInteger(new BigInteger(decimal.Truncate(value)));
        }

        public static implicit operator SaveNumber(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)) return FromInteger(BigInteger.Zero);
            return FromInteger(new BigInteger(Math.Truncate(value)));
        }

        public static implicit operator SaveNumber(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) return FromInteger(BigInteger.Zero);
            return FromInteger(new BigInteger(Math.Truncate((double)value)));
        }

        public static explicit operator int(SaveNumber value)
        {
            BigInteger n = value._value;
            if (n < new BigInteger(int.MinValue) || n > new BigInteger(int.MaxValue))
                throw new OverflowException("SaveNumber does not fit Int32: " + value);
            return (int)n;
        }

        public static explicit operator uint(SaveNumber value)
        {
            BigInteger n = value._value;
            if (n < BigInteger.Zero || n > new BigInteger(uint.MaxValue))
                throw new OverflowException("SaveNumber does not fit UInt32: " + value);
            return (uint)n;
        }

        public static explicit operator long(SaveNumber value)
        {
            BigInteger n = value._value;
            if (n < new BigInteger(long.MinValue) || n > new BigInteger(long.MaxValue))
                throw new OverflowException("SaveNumber does not fit Int64: " + value);
            return (long)n;
        }

        public static explicit operator ulong(SaveNumber value)
        {
            BigInteger n = value._value;
            if (n < BigInteger.Zero || n > new BigInteger(ulong.MaxValue))
                throw new OverflowException("SaveNumber does not fit UInt64: " + value);
            return (ulong)n;
        }

        public static explicit operator decimal(SaveNumber value)
        {
            BigInteger n = value._value;
            if (n < new BigInteger(decimal.MinValue) || n > new BigInteger(decimal.MaxValue))
                throw new OverflowException("SaveNumber does not fit Decimal: " + value);
            return (decimal)n;
        }

        public static explicit operator double(SaveNumber value)
        {
            return (double)value._value;
        }

        public static explicit operator float(SaveNumber value)
        {
            return (float)value._value;
        }

        public static SaveNumber operator +(SaveNumber left, SaveNumber right) { return FromInteger(left._value + right._value); }
        public static SaveNumber operator -(SaveNumber left, SaveNumber right) { return FromInteger(left._value - right._value); }
        public static SaveNumber operator *(SaveNumber left, SaveNumber right) { return FromInteger(left._value * right._value); }
        public static SaveNumber operator /(SaveNumber left, SaveNumber right) { return right._value.IsZero ? left : FromInteger(left._value / right._value); }
        public static SaveNumber operator %(SaveNumber left, SaveNumber right) { return right._value.IsZero ? left : FromInteger(left._value % right._value); }
        public static SaveNumber operator +(SaveNumber value) { return value; }
        public static SaveNumber operator -(SaveNumber value) { return FromInteger(-value._value); }
        public static SaveNumber operator ++(SaveNumber value) { return FromInteger(value._value + BigInteger.One); }
        public static SaveNumber operator --(SaveNumber value) { return FromInteger(value._value - BigInteger.One); }

        public static bool operator ==(SaveNumber left, SaveNumber right) { return left._value == right._value; }
        public static bool operator !=(SaveNumber left, SaveNumber right) { return left._value != right._value; }
        public static bool operator <(SaveNumber left, SaveNumber right) { return left._value < right._value; }
        public static bool operator >(SaveNumber left, SaveNumber right) { return left._value > right._value; }
        public static bool operator <=(SaveNumber left, SaveNumber right) { return left._value <= right._value; }
        public static bool operator >=(SaveNumber left, SaveNumber right) { return left._value >= right._value; }
    }
}
