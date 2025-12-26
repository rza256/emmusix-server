using EmmusixTCP.Enums;
using EmmusixTCP.Packets;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EmmusixTCP.Models
{
    internal class StartFilePacket
    {
        // EMMUSIXSTART--
        public static byte[] signature = Constraints.StartFileSignature;
        public UInt32 fileLength; // in, max 
        public byte protocolVersion;
        public string fileName; // minimize so turn it into base64
        public EmmusixTCP.Enums.CheckSumType checksumType; // checksum type
        public string checkSum; // sha-1
        public uint expectedPartialPackets; // fileLength / 256
        private PacketType packetType = PacketType.StartFile;

        public StartFilePacket(
            string fileName, 
            uint fileLength, 
            string checkSum,
            EmmusixTCP.Enums.CheckSumType checksumType,
            byte protocolVersion
        )
        {
            this.fileName = fileName; // Utilities.Base64.toBase64(fileName);
            this.fileLength = fileLength;
            this.expectedPartialPackets = (uint)((fileLength + 511) / 512);

            this.checkSum = checkSum;
            this.checksumType = checksumType;
            this.protocolVersion = protocolVersion;
        }

        public byte[] ToPacket()
        {
#if DEBUG
            Console.WriteLine("ToPacket called for StartFilePacket");
#endif

            byte[] fileNameBytes = Encoding.UTF8.GetBytes(this.fileName);
            byte[] checkSumBytes = Encoding.UTF8.GetBytes(this.checkSum);

            using var ms = new MemoryStream();
            using var bw = new BinaryWriter(ms);

            // signature (14 bytes)
            bw.Write(signature);

            // protocol ver (1 byte)
            bw.Write(protocolVersion);

            // file length (4 bytes)
            bw.Write(fileLength);

            // expected packet count (4 bytes)
            bw.Write(expectedPartialPackets);

            // checksum type (1 byte)
            bw.Write((byte)checksumType);

            // checksum (length-prefixed)
            bw.Write((ushort)checkSumBytes.Length);
            bw.Write(checkSumBytes);

            // filename (length-prefixed)
            bw.Write((ushort)fileNameBytes.Length);
            bw.Write(fileNameBytes);

            return ms.ToArray();
        }

        public StartFilePacket(byte[] data)
        {
            using var ms = new MemoryStream(data);
            using var br = new BinaryReader(ms, Encoding.UTF8);

            byte[] incomingSignature = br.ReadBytes(signature.Length);
            if (!incomingSignature.SequenceEqual(signature))
            {
                throw new InvalidDataException("Invalid StartFilePacket signature.");
            }

            this.protocolVersion = br.ReadByte();
            this.fileLength = br.ReadUInt32();
            this.expectedPartialPackets = br.ReadUInt32();
            this.checksumType = (EmmusixTCP.Enums.CheckSumType)br.ReadByte();

            ushort checksumLength = br.ReadUInt16();
            this.checkSum = Encoding.UTF8.GetString(br.ReadBytes(checksumLength));

            ushort fileNameLength = br.ReadUInt16();
            this.fileName = Encoding.UTF8.GetString(br.ReadBytes(fileNameLength));
        }

        public static bool IsStartFilePacket(byte[] data)
        {
            if (data == null || data.Length < signature.Length) return false;
            for (int i = 0; i < signature.Length; i++)
            {
                if (data[i] != signature[i]) return false;
            }
            return true;
        }

        public static bool TryParse(byte[] data, out StartFilePacket packet)
        {
            packet = null;
            if (data == null) return false;
            try
            {
                using var ms = new MemoryStream(data);
                using var br = new BinaryReader(ms, Encoding.UTF8);

                var incoming = br.ReadBytes(signature.Length);
                if (incoming.Length != signature.Length) return false;
                for (int i = 0; i < signature.Length; i++)
                {
                    if (incoming[i] != signature[i]) return false;
                }

                if (ms.Length - ms.Position < 1 + 4 + 4 + 1 + 2) return false;

                byte protocolVersion = br.ReadByte();
                uint fileLength = br.ReadUInt32();
                uint expectedPartialPackets = br.ReadUInt32();
                var checksumType = (EmmusixTCP.Enums.CheckSumType)br.ReadByte();

                if (ms.Length - ms.Position < 2) return false;
                ushort checksumLength = br.ReadUInt16();
                if (ms.Length - ms.Position < checksumLength) return false;
                string checksum = Encoding.UTF8.GetString(br.ReadBytes(checksumLength));

                if (ms.Length - ms.Position < 2) return false;
                ushort fileNameLength = br.ReadUInt16();
                if (ms.Length - ms.Position < fileNameLength) return false;
                string fileName = Encoding.UTF8.GetString(br.ReadBytes(fileNameLength));

                var p = new StartFilePacket(fileName, fileLength, checksum, checksumType, protocolVersion);
                p.expectedPartialPackets = expectedPartialPackets;

                packet = p;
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
