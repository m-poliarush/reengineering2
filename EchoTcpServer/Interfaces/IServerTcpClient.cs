using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EchoServer.Interfaces
{
    public interface IServerTcpClient : IDisposable
    {
        IServerNetworkStream GetStream();
        void Close();
    }
}
