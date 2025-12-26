using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using EmmusixTCP.Enums;
using EmmusixTCP.Packets;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace EmmusixTCP.Models
{
    internal class FilePartialPacket
    {
        public static byte[] signature = Constraints.PartialPacketSignature;
        public uint length;
        public uint offset;
        public byte[] data;
        public string checksum;
        public CheckSumType checkSumType;
        public PacketType packetType = PacketType.FilePartial;

        public FilePartialPacket(uint length, uint offset, byte[] data, string checksum, CheckSumType checkSumType)
        {
            this.length = length;
            this.data = data;
            this.offset = offset;
            this.checksum = checksum;
            this.checkSumType = checkSumType;
        }

        public byte[] ToPacket()
        {
            using var ms = new MemoryStream();
            using var bw = new BinaryWriter(ms);
            byte[] checkSumBytes = Encoding.UTF8.GetBytes(this.checksum);

            bw.Write(signature);
            bw.Write((byte)packetType);
            bw.Write((byte)checkSumType);

            bw.Write((ushort)checkSumBytes.Length);
            bw.Write(checkSumBytes);

            bw.Write(offset);
            bw.Write(length);
            bw.Write(data);

            return ms.ToArray();
        }

        public FilePartialPacket(byte[] packetBytes)
        {
            using var ms = new MemoryStream(packetBytes);
            using var br = new BinaryReader(ms, Encoding.UTF8);

            // sig
            var incomingSignature = br.ReadBytes(signature.Length);
            if (!incomingSignature.SequenceEqual(signature))
                throw new InvalidDataException("Invalid FilePartialPacket signature.");

            // type
            var packetType = (PacketType)br.ReadByte();
            if (packetType != PacketType.FilePartial)
                throw new InvalidDataException("Invalid packet type for FilePartialPacket.");

            // checksum type
            var checkSumType = (CheckSumType)br.ReadByte();

            // checksum
            ushort checksumLength = br.ReadUInt16();
            this.checksum = Encoding.UTF8.GetString(br.ReadBytes(checksumLength));


            // offset + length
            offset = br.ReadUInt32();
            length = br.ReadUInt16();

            if (length > 512)
                throw new InvalidDataException("Invalid FilePartialPacket length.");

            if (ms.Length - ms.Position < length)
                throw new InvalidDataException("Truncated FilePartialPacket.");

            Console.WriteLine(offset + " " + length);

            // Payload
            byte[] dataBuff = br.ReadBytes((int)length);
            byte[] dataBuff_ = new byte[dataBuff.Length - 2];
            Array.Copy(dataBuff, 2, dataBuff_, 0, dataBuff_.Length);

            data = dataBuff_;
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

        public static bool TryParse(byte[] data, out FilePartialPacket packet)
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

                // Need at least packetType (1) + offset (4) + length (2)
                if (ms.Length - ms.Position < 1 + 4 + 2) return false;

                // Packet type
                var packetType = (PacketType)br.ReadByte();
                if (packetType != PacketType.FilePartial) return false;

                // Checksum
                var checksumType = (EmmusixTCP.Enums.CheckSumType)br.ReadByte();

                if (ms.Length - ms.Position < 2) return false;
                ushort checksumLength = br.ReadUInt16();
                if (ms.Length - ms.Position < checksumLength) return false;
                string checksum = Encoding.UTF8.GetString(br.ReadBytes(checksumLength));

                uint offset = br.ReadUInt32();
                uint length16 = br.ReadUInt32();

                if (length16 > 512) return false; // enforce maximum chunk size

                if (ms.Length - ms.Position < length16) return false;

                byte[] payload = br.ReadBytes((int)length16);
                // byte[] dataBuff = br.ReadBytes((int)length16);
                // byte[] dataBuff_ = new byte[dataBuff.Length - 2];
                // Array.Copy(dataBuff, 2, dataBuff_, 0, dataBuff_.Length);

                packet = new FilePartialPacket(length16, offset, payload, checksum, checksumType);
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
