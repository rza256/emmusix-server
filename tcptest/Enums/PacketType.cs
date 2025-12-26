using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EmmusixTCP.Enums
{
    enum PacketType : byte
    {
        RequestFile = 1,
        RequestResponse = 2,
        StartFile = 3,
        FilePartial = 4,
        EndFile = 5,
        Unknown = 255
    }
}
