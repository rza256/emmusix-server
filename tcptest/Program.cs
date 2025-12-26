// See https://aka.ms/new-console-template for more information

using EmmusixTCP.Enums;
using EmmusixTCP.Models;
using EmmusixTCP.Packet;
using EmmusixTCP.Utilities;
using ENet;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.AccessControl;
using System.Text;
using System.Threading.Channels;

namespace EmmusixTCP {
    class Program
    {
        /*
            client connects to server 
                => client asks server for file (RequestFilePacket) 
                => server returns packet (RequestResponsePacket) 
                    => if response is no, client expects no response back and ignores subsequent packets, disconnect. 
                    => if response is yes, it expects a whole bunch of FilePartialPackets which have         
                        public uint length;
                        public uint offset;
                        public byte[] data;
                        and it will start writing to specific parts of the file depending on the packet.
         */
        public static void Main(String[] args)
        {
            string downloadsFolder = Environment.CurrentDirectory + "/downloads";
            // CurrentUserSecurity currentUserSecurity = new CurrentUserSecurity();
            // DirectoryInfo directoryInfo = new DirectoryInfo(downloadsFolder);

            // does downloads folder exist
            if (Directory.Exists(downloadsFolder)) //  && currentUserSecurity.HasAccess(directoryInfo, FileSystemRights.DeleteSubdirectoriesAndFiles)
            {
#if DEBUG
                Console.WriteLine("/downloads folder exists");
#endif
            }

            string dummy = downloadsFolder + "/" + "Bloc Party - Compliments (Session).mp3";

            ENet.Library.Initialize();

            Console.WriteLine("a to server b to connect");
            String option = Console.ReadLine();

            string writingfile = null;
            long expectedFileLength = 0;
            uint recievedPartialPackets = 0;
            uint expectedPartialPackets = 0;
            string checksumFinal = "";

            if (option == "a")
            {
                using (Host server = new Host())
                {
                    Address address = new Address();

                    address.Port = 53640;
                    address.SetIP("127.0.0.1");
                    server.Create(address, 50);

                    Event netEvent;

                    bool isRunning = true;
                    while (isRunning)
                    {
                        bool polled = false;

                        while (!polled)
                        {
                            if (server.CheckEvents(out netEvent) <= 0)
                            {
                                if (server.Service(15, out netEvent) <= 0)
                                    break;

                                polled = true;
                            }

                            switch (netEvent.Type)
                            {
                                case EventType.None:
                                    break;

                                case EventType.Connect:
                                    Console.WriteLine("Client connected - ID: " + netEvent.Peer.ID + ", IP: " + netEvent.Peer.IP);
                                    
                                    break;

                                case EventType.Disconnect:
                                    Console.WriteLine("Client disconnected - ID: " + netEvent.Peer.ID + ", IP: " + netEvent.Peer.IP);
                                    break;

                                case EventType.Timeout:
                                    Console.WriteLine("Client timeout - ID: " + netEvent.Peer.ID + ", IP: " + netEvent.Peer.IP);
                                    break;

                                case EventType.Receive:
                                    Console.WriteLine("Packet received from - ID: " + netEvent.Peer.ID + ", IP: " + netEvent.Peer.IP + ", Channel ID: " + netEvent.ChannelID + ", Data length: " + netEvent.Packet.Length);

                                    byte[] buffer = new byte[netEvent.Packet.Length];
                                    netEvent.Packet.CopyTo(buffer);

                                    // PacketType type = PacketUtil.GetPacketTypeFromPacket(buffer);
                                    Console.WriteLine(Hex.HexDump(buffer));

                                    if (RequestFilePacket.TryParse(buffer, out var rfp))
                                    {
                                        Console.WriteLine("rfp requesting: " + rfp.fileName);
                                        Console.WriteLine("rfp protocol ver: " + rfp.protocolVersion);

                                        if (File.Exists("downloads/" + rfp.fileName))
                                        {
                                            Console.WriteLine("File does exist. sending back packet");

                                            ENet.Packet packet = default(ENet.Packet);
                                            TransferFile file = new TransferFile("downloads/" + rfp.fileName, Enums.CheckSumType.SHA1);
                                            StartFilePacket sfp = new Models.StartFilePacket(file.GetFileNameTruncated(), file.fileLength, file.checkSum, Enums.CheckSumType.SHA1, 0x01);
                                            byte[] bytes = sfp.ToPacket();
                                            packet.Create(bytes);
                                            netEvent.Peer.Send(netEvent.ChannelID, ref packet);
                                            packet.Dispose();

                                            // now, start sending back a whole bunch of packets...
                                            uint expectedPartials = sfp.expectedPartialPackets;
                                            for (uint i = 0; i < expectedPartials; i++)
                                            {
                                                uint offset = i * 512u;
                                                byte[] chunk = TransferFile.ReadFileChunk("downloads/" + rfp.fileName, offset, 512);

                                                Console.WriteLine($"sending partial packet {i} (offset={offset}, size={chunk.Length})");

                                                CheckSumType checkSumType = CheckSumType.SHA1;
                                                string checksum = TransferFile.GetChecksum(chunk, checkSumType);

                                                var fpp = new FilePartialPacket((uint)chunk.Length, offset, chunk, checksum, checkSumType);
                                                byte[] fppBytes = fpp.ToPacket();

                                                ENet.Packet partialPacket = default;
                                                partialPacket.Create(fppBytes, PacketFlags.Reliable);
                                                netEvent.Peer.Send(netEvent.ChannelID, ref partialPacket);
                                                partialPacket.Dispose();

                                                Console.WriteLine(Hex.HexDump(fpp.data));
                                            }
                                        }
                                    }
                                    

                                    netEvent.Packet.Dispose();
                                    break;
                            }
                        }
                    }

                    server.Flush();
                }
            }
            else
            {
                using (Host client = new Host())
                {
                    Address address = new Address();

                    address.SetHost("127.0.0.1");
                    address.Port = 53640;
                    client.Create();

                    Peer peer = client.Connect(address);

                    Event netEvent;

                    while (!Console.KeyAvailable)
                    {
                        bool polled = false;

                        while (!polled)
                        {
                            if (client.CheckEvents(out netEvent) <= 0)
                            {
                                if (client.Service(15, out netEvent) <= 0)
                                    break;

                                polled = true;
                            }

                            switch (netEvent.Type)
                            {
                                case EventType.None:
                                    break;

                                case EventType.Connect:
                                    Console.WriteLine("Client connected to server");

                                    ENet.Packet packet = default(ENet.Packet);
                                    TransferFile file = new TransferFile(dummy, Enums.CheckSumType.SHA1);
                                    RequestFilePacket rfp = new RequestFilePacket(file.GetFileNameTruncated(), 0x01);
                                    packet.Create(rfp.ToPacket());
                                    netEvent.Peer.Send(netEvent.ChannelID, ref packet);
                                    break;

                                case EventType.Disconnect:
                                    Console.WriteLine("Client disconnected from server");
                                    break;

                                case EventType.Timeout:
                                    Console.WriteLine("Client connection timeout");
                                    break;

                                case EventType.Receive:
                                    Console.WriteLine("Packet received from server - Channel ID: " + netEvent.ChannelID + ", Data length: " + netEvent.Packet.Length);

                                    byte[] buffer = new byte[netEvent.Packet.Length];
                                    netEvent.Packet.CopyTo(buffer);

                                    if (StartFilePacket.TryParse(buffer, out var sfp))
                                    {
                                        Console.WriteLine($"Start: {sfp.fileName} length={sfp.fileLength}");
                                        writingfile = sfp.fileName + ".download";

                                        expectedFileLength = sfp.fileLength;
                                        expectedPartialPackets = sfp.expectedPartialPackets;

                                        using (var fs = new FileStream(writingfile, FileMode.Create, FileAccess.Write, FileShare.None))
                                        {
                                            fs.SetLength(sfp.fileLength);
                                        }

                                        Console.WriteLine(sfp.fileName);
                                        Console.WriteLine(sfp.fileLength);
                                        Console.WriteLine(sfp.expectedPartialPackets);
                                        Console.WriteLine(sfp.protocolVersion);
                                        Console.WriteLine(sfp.checkSum);

                                        // hex dump
                                        Console.WriteLine(Hex.HexDump(buffer));

                                        checksumFinal = sfp.checkSum;

                                        // we got it? send an aknowledgement back,
                                        // ask for server to send file.
                                        /*
                                        Packet packet = default(Packet);
                                        byte[] bytes = Encoding.ASCII.GetBytes("Hello " + netEvent.Peer.IP);
                                        packet.Create(bytes);
                                        netEvent.Peer.Send(netEvent.ChannelID, ref packet);
                                        */

                                        // write file
                                    }
                                    else if (!string.IsNullOrEmpty(writingfile) && FilePartialPacket.TryParse(buffer, out var fpp))
                                    {
                                        recievedPartialPackets++;

                                        Console.WriteLine($"Received partial offset={fpp.offset}, length={fpp.length}, recievedPartialPackets={recievedPartialPackets}, expectedPartialPackets={expectedPartialPackets}");
                                        TransferFile.WriteBytesAtOffset(writingfile, fpp.data, fpp.offset);
                                        Console.WriteLine("offset: " + fpp.offset);
                                        Console.WriteLine("length: " + fpp.length);
                                        Console.WriteLine("checksum (original): " + fpp.checksum);

                                        string checksumCalculated = TransferFile.GetChecksum(fpp.data, CheckSumType.SHA1);
                                        Console.WriteLine("checksum (calculated): " + checksumCalculated);

                                        if (checksumCalculated != fpp.checksum)
                                        {
                                            Console.WriteLine("!!! FPP CHECKSUM NOT VALID! !!!");
                                        }                                        

                                        if (expectedPartialPackets < recievedPartialPackets)
                                        {
                                            Console.WriteLine("[warn] recieved more data than expected!!!");
                                            Console.WriteLine("[warn] expecting " + expectedPartialPackets + ", in total got " + recievedPartialPackets);
                                        }

                                        if (expectedPartialPackets == recievedPartialPackets)
                                        {
                                            Console.WriteLine("Finished file transfer");
                                            TransferFile tf = new TransferFile(writingfile, Enums.CheckSumType.SHA1);
                                        
                                            if (tf.checkSum == checksumFinal)
                                            {
                                                Console.WriteLine("checksum integrity matched");
                                            }
                                            else
                                            {
                                                Console.WriteLine("checksum integrity not matched");
                                            }
                                            Console.WriteLine(checksumFinal + " " + tf.checkSum);
                                        }

                                        Console.WriteLine(Hex.HexDump(fpp.data));
                                        // Console.ReadLine();
                                    }

                                    // Console.WriteLine(Hex.HexDump(buffer));


                                    netEvent.Packet.Dispose();
                                    break;
                            }
                        }
                    }

                    client.Flush();
                }
            }
        }
    }
}