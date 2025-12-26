using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EmmusixTCP.Packets
{
    internal class Constraints
    {
        public static readonly byte[] StartFileSignature = Encoding.ASCII.GetBytes("EMMUSIXSTART--");
        public static readonly byte[] RequestPartialSignature = Encoding.ASCII.GetBytes("EMMUSIXREQST--");
        public static readonly byte[] PartialPacketSignature = Encoding.ASCII.GetBytes("EMMUSIXPRTLF--");
    }
}
