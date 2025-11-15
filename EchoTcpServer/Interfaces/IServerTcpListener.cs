using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EchoServer.Interfaces
{
    public interface IServerTcpListener
    {
        void Start();
        void Stop();
        Task<IServerTcpClient> AcceptTcpClientAsync();
    }
}
