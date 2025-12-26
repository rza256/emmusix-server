using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EmmusixTCP.Utilities
{
    internal class Base64
    {
        // https://stackoverflow.com/questions/11743160/how-do-i-encode-and-decode-a-base64-string

        public static string toBase64(string input)
        {
            return System.Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(input));
        }

        public static string Base64Decode(string input)
        {
            return System.Text.Encoding.UTF8.GetString(System.Convert.FromBase64String(input));
        }
    }
}
