using EmmusixTCP.Enums;
using EmmusixTCP.Utilities;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace EmmusixTCP.Models
{
    internal class TransferFile
    {
        public UInt32 fileLength;
        public string fileName;
        public CheckSumType checksumType;
        public string checkSum;

        public TransferFile(string fileName, CheckSumType checkSumType)
        {
            this.fileLength = (uint)new System.IO.FileInfo(fileName).Length;
            this.fileName = fileName;
            this.checksumType = checkSumType;
            this.checkSum = GetChecksum();
        }

        // redundancy
        public bool FileStillExists()
        {
            return File.Exists(fileName);
        }

        public string GetFileNameTruncated()
        {
            return Path.GetFileName(fileName);
        }

        public static byte[] ReadFileChunk(
            string filePath,
            uint offset,
            int maxLength = 256)
        {
            using var fs = new FileStream(
                filePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read);

            fs.Seek(offset, SeekOrigin.Begin);

            int remaining = (int)Math.Min(maxLength, fs.Length - fs.Position);
            if (remaining <= 0)
                return Array.Empty<byte>();

            byte[] buffer = new byte[remaining];
            int bytesRead = fs.Read(buffer, 0, remaining);

            if (bytesRead != remaining)
                Array.Resize(ref buffer, bytesRead);

            return buffer;
        }

        public static void WriteBytesAtOffset(string filePath, byte[] data, uint offset)
        {
            if (data == null || data.Length == 0) return;
            if (string.IsNullOrEmpty(filePath)) throw new ArgumentNullException(nameof(filePath));

            using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Write, FileShare.None);
            if (offset < 0) throw new ArgumentOutOfRangeException(nameof(offset));
            if ((long)offset + data.Length > fs.Length)
                throw new InvalidOperationException("Write would exceed preallocated file length.");

            fs.Seek(offset, SeekOrigin.Begin);
            fs.Write(data, 0, data.Length);
            fs.Flush(true);
        }

        public static string GetChecksum(byte[] buffer, CheckSumType checksumType)
        {
            byte[] hash;

            switch (checksumType)
            {
                case CheckSumType.SHA1:
                    using (SHA1 sha1 = SHA1.Create())
                    {
                        hash = sha1.ComputeHash(buffer);
                    }
                    break;

                case CheckSumType.SHA256:
                    using (SHA256 sha256 = SHA256.Create())
                    {
                        hash = sha256.ComputeHash(buffer);
                    }
                    break;

                case CheckSumType.SHA384:
                    using (SHA384 sha384 = SHA384.Create())
                    {
                        hash = sha384.ComputeHash(buffer);
                    }
                    break;

                default:
                    throw new NotSupportedException($"Unsupported checksum type: {checksumType}");
            }

            var sb = new StringBuilder(hash.Length * 2);
            foreach (byte b in hash)
            {
                sb.Append(b.ToString("x2"));
            }

            return sb.ToString();
        }

        public string GetChecksum()
        {
            if (!FileStillExists())
            {
                throw new FileNotFoundException("File not found for checksum calculation.", fileName);
            }

            using FileStream fs = File.OpenRead(fileName);
            byte[] hash;

            switch (checksumType)
            {
                case CheckSumType.SHA1:
                    using (SHA1 sha1 = SHA1.Create())
                    {
                        hash = sha1.ComputeHash(fs);
                    }
                    break;

                case CheckSumType.SHA256:
                    using (SHA256 sha256 = SHA256.Create())
                    {
                        hash = sha256.ComputeHash(fs);
                    }
                    break;

                case CheckSumType.SHA384:
                    using (SHA384 sha384 = SHA384.Create())
                    {
                        hash = sha384.ComputeHash(fs);
                    }
                    break;

                default:
                    throw new NotSupportedException($"Unsupported checksum type: {checksumType}");
            }

            var sb = new StringBuilder(hash.Length * 2);
            foreach (byte b in hash)
            {
                sb.Append(b.ToString("x2"));
            }

            return sb.ToString();
        }
    }
}
