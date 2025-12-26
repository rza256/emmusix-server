using EmmusixTCP.Enums;
using EmmusixTCP.Utilities;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EmmusixTCP.Packet
{
    internal class PacketUtil
    {
        public static PacketType GetPacketTypeFromPacket(byte[] packet)
        {
            string packetString = System.Text.Encoding.UTF8.GetString(packet);
            string sig = packetString.Left(14);

            switch (sig)
            {
                case "EMMUSIXSTART--":
                    return PacketType.StartFile;
                case "EMMUSIXREQST--":
                    return PacketType.RequestFile;
                default:
                    return PacketType.Unknown;
            }
        }
    }
}
