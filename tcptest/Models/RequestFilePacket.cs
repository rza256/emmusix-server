using EmmusixTCP.Enums;
using EmmusixTCP.Packets;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EmmusixTCP.Models
{
    internal class RequestFilePacket
    {
        public static byte[] signature = Constraints.RequestPartialSignature;
        private PacketType packetType = PacketType.RequestFile;
        public string fileName;
        public byte protocolVersion;

        public RequestFilePacket(string fileName, byte protocolVersion) {
            this.fileName = fileName;
            this.protocolVersion = protocolVersion;
        }

        public byte[] ToPacket()
        {
#if DEBUG
            Console.WriteLine("ToPacket called for StartFilePacket");
#endif

            byte[] fileNameBytes = Encoding.UTF8.GetBytes(this.fileName);

            using var ms = new MemoryStream();
            using var bw = new BinaryWriter(ms);

            // signature (14 bytes)
            bw.Write(signature);

            // protocol ver (1 byte)
            bw.Write(protocolVersion);

            // filename (length-prefixed)
            bw.Write((ushort)fileNameBytes.Length);
            bw.Write(fileNameBytes);

            return ms.ToArray();
        }

        public RequestFilePacket(byte[] data)
        {
            using var ms = new MemoryStream(data);
            using var br = new BinaryReader(ms, Encoding.UTF8);

            byte[] incomingSignature = br.ReadBytes(signature.Length);
            if (!incomingSignature.SequenceEqual(signature))
            {
                throw new InvalidDataException("Invalid RequestFilePacket signature.");
            }

            this.protocolVersion = br.ReadByte();

            ushort fileNameLength = br.ReadUInt16();
            this.fileName = Encoding.UTF8.GetString(br.ReadBytes(fileNameLength));
        }

        public static bool IsRequestFilePacket(byte[] data)
        {
            if (data == null || data.Length < signature.Length) return false;
            for (int i = 0; i < signature.Length; i++)
            {
                if (data[i] != signature[i]) return false;
            }
            return true;
        }

        public static bool TryParse(byte[] data, out RequestFilePacket packet)
        {
            packet = null;
            if (data == null) return false;

            try
            {
                using var ms = new MemoryStream(data);
                using var br = new BinaryReader(ms, Encoding.UTF8);

                // Signature
                var incoming = br.ReadBytes(signature.Length);
                if (incoming.Length != signature.Length) return false;
                for (int i = 0; i < signature.Length; i++)
                {
                    if (incoming[i] != signature[i]) return false;
                }

                if (ms.Length - ms.Position < 1 + 2) return false;

                byte protocolVersion = br.ReadByte();

                ushort fileNameLength = br.ReadUInt16();
                if (ms.Length - ms.Position < fileNameLength) return false;

                string fileName = Encoding.UTF8.GetString(br.ReadBytes(fileNameLength));

                packet = new RequestFilePacket(fileName, protocolVersion);
                return true;
            }
            catch
            {
                packet = null;
                return false;
            }
        }
    }
}
