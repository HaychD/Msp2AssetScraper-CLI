using System;
using System.Text;

namespace Msp2AssetScraper.Extensions
{
    public static class Base64
    {

        private static string FixBase64(string text)
        {
            var res = text.Replace("_", "/").Replace("-", "+");

            switch(res.Length % 4)
            {
                case 2:
                    res += "==";
                    break;
                case 3:
                    res += "=";
                    break;
            }

            return res;
        }

        public static string Base64EncodeEx(this string text)
            => Convert.ToBase64String(Encoding.UTF8.GetBytes(text));

        public static string Base64EncodeEx(this string text, Encoding encoding)
            => Convert.ToBase64String(encoding.GetBytes(text));

        public static string Base64EncodeEx(this string text, int offset, int length)
            => Convert.ToBase64String(Encoding.UTF8.GetBytes(text), offset, length);

        public static string Base64EncodeEx(this string text, int offset, int length, Encoding encoding)
            => Convert.ToBase64String(encoding.GetBytes(text), offset, length);

        public static string Encode(string text)
            => Convert.ToBase64String(Encoding.UTF8.GetBytes(text));

        public static string Encode(string text, Encoding encoding)
            => Convert.ToBase64String(encoding.GetBytes(text));

        public static string Encode(byte[] bytes)
            => Convert.ToBase64String(bytes);

        public static string Encode(byte[] bytes, int offset, int length)
            => Convert.ToBase64String(bytes, offset, length);

        public static string Encode(string text, int offset, int length)
            => Convert.ToBase64String(Encoding.UTF8.GetBytes(text), offset, length);

        public static string Encode(string text, int offset, int length, Encoding encoding)
            => Convert.ToBase64String(encoding.GetBytes(text), offset, length);

        public static string Base64DecodeEx(this string text)
            => Encoding.UTF8.GetString(Convert.FromBase64String(FixBase64(text)));

        public static string Base64DecodeEx(this string text, Encoding encoding)
            => encoding.GetString(Convert.FromBase64String(FixBase64(text)));

        public static string Decode(string text)
            => Encoding.UTF8.GetString(Convert.FromBase64String(FixBase64(text)));

        public static string Decode(string text, Encoding encoding)
            => encoding.GetString(Convert.FromBase64String(FixBase64(text)));

    }
}
