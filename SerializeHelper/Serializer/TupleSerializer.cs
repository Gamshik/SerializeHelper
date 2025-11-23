using System.Runtime.InteropServices;
using System.Text;

namespace Serializer
{
    public static class TupleSerializer
    {
        private static readonly Dictionary<Type, Func<object, byte[]>> _serializers = new Dictionary<Type, Func<object, byte[]>>
        {
            { typeof(short), o => BitConverter.GetBytes((short)o) },
            { typeof(ushort), o => BitConverter.GetBytes((ushort)o) },
            { typeof(int), o => BitConverter.GetBytes((int)o) },
            { typeof(uint), o => BitConverter.GetBytes((uint)o) },
            { typeof(long), o => BitConverter.GetBytes((long)o) },
            { typeof(ulong), o => BitConverter.GetBytes((ulong)o) },
            { typeof(float), o => BitConverter.GetBytes((float)o) },
            { typeof(double), o => BitConverter.GetBytes((double)o) },
            { typeof(bool), o => BitConverter.GetBytes((bool)o) },
            { typeof(char), o => BitConverter.GetBytes((char)o) },
            { typeof(decimal), o => serializeDecimal((decimal)o) },
            { typeof(string), o => serializeString((string)o) },
            { typeof(DateTime), o => serializeDateTime((DateTime)o) },
        };

        private static readonly Dictionary<Type, Func<byte[], object>> _deserializers = new Dictionary<Type, Func<byte[], object>>
        {
            { typeof(short), b => BitConverter.ToInt16(b, 0) },
            { typeof(ushort), b => BitConverter.ToInt16(b, 0) },
            { typeof(int), b => BitConverter.ToInt32(b, 0) },
            { typeof(uint), b => BitConverter.ToInt32(b, 0) },
            { typeof(long), b => BitConverter.ToInt64(b, 0) },
            { typeof(ulong), b => BitConverter.ToInt64(b, 0) },
            { typeof(float), b => BitConverter.ToSingle(b, 0) },
            { typeof(double), b => BitConverter.ToDouble(b, 0) },
            { typeof(bool), b => BitConverter.ToBoolean(b, 0) },
            { typeof(char), b => BitConverter.ToChar(b, 0) },
            { typeof(decimal), b => deserializeDecimal(b) },
            { typeof(string), b => deserializeString(b) },
            { typeof(DateTime), b => deserializeDateTime(b) },
        };


        public static byte[] Serialize<T1>(Tuple<T1> t1)
        {
            if (t1.Item1 == null) throw new ArgumentNullException(nameof(t1.Item1));

            Type type = typeof(T1);

            byte[] buffer = _serializers[type](t1.Item1);

            return buffer;
        }

        public static T1 Deserialize<T1>(byte[] buffer)
        {
            Type type = typeof(T1);

            object value = _deserializers[type](buffer);

            return (T1)value;
        }


        #region Вспомогательные методы для строк 

        /// <summary>
        /// Сериализует строку в массив байт,
        /// с учётом того, что первые 4 байта - длинна строки
        /// </summary>
        /// <param name="s"></param>
        /// <returns></returns>
        private static byte[] serializeString(string s)
        {
            byte[] stringBuffer = Encoding.UTF8.GetBytes(s);

            int bufferLength = stringBuffer.Length;

            // инт 4 байта
            byte[] result = new byte[4 + bufferLength];

            // MemoryMarshal чутка быстрее обычного конвертера
            MemoryMarshal.Write(result.AsSpan(0, 4), bufferLength);
            
            stringBuffer.CopyTo(result.AsSpan(4));

            return result;
        }

        /// <summary>
        /// Десериализует массив байт в строку,
        /// с учётом того, что первые 4 байта - длинна строки
        /// </summary>
        /// <param name="bytes"></param>
        /// <returns></returns>
        private static string deserializeString(byte[] bytes)
        {
            int length = BitConverter.ToInt32(bytes, 0);

            byte[] stringBytes = new byte[length];

            // длинна строки - первые 4 байта (инт)
            Array.Copy(bytes, 4, stringBytes, 0, length);

            return Encoding.UTF8.GetString(stringBytes);
        }

        #endregion

        #region Вспомогательные методы для decimal 

        /// <summary>
        /// Сериализует decimal в массив байты
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        private static byte[] serializeDecimal(decimal value)
        {
            int[] bits = decimal.GetBits(value);

            // состоит из 4 интов (flag, lo, mid, hi), можно прочитать по ссылке (код структуры Decimal)
            // https://github.com/dotnet/dotnet/blob/b0f34d51fccc69fd334253924abd8d6853fad7aa/src/runtime/src/libraries/System.Private.CoreLib/src/System/Decimal.cs#L116
            byte[] result = new byte[16];

            MemoryMarshal.Cast<int, byte>(bits).CopyTo(result);

            return result;
        }

        /// <summary>
        /// Десериализует массив байт в decimal
        /// </summary>
        /// <param name="data"></param>
        /// <returns></returns>
        private static decimal deserializeDecimal(byte[] data)
        {
            int[] bits = new int[4];

            MemoryMarshal.Cast<byte, int>(data).CopyTo(bits);

            return new decimal(bits);
        }

        #endregion

        #region Вспомогательные методы для DateTime 

        /// <summary>
        /// Сериализует DateTime в массив байты
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        private static byte[] serializeDateTime(DateTime value) => BitConverter.GetBytes(value.Ticks);

        /// <summary>
        /// Десериализует массив байт в DateTime (UTC)
        /// </summary>
        /// <param name="data"></param>
        /// <returns></returns>
        private static DateTime deserializeDateTime(byte[] data)
        {
            long value = BitConverter.ToInt64(data, 0);

            return new DateTime(value, DateTimeKind.Utc);
        }

        #endregion
    }
}
