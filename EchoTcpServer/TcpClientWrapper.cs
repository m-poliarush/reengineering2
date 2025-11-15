using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using EchoServer.Interfaces;

namespace EchoServer
{
    public class TcpClientWrapper : IServerTcpClient
    {
        private readonly TcpClient _client;
        private IServerNetworkStream _streamWrapper;

        public TcpClientWrapper(TcpClient client)
        {
            _client = client;
        }

        public IServerNetworkStream GetStream()
        {
            // Використовуємо "ліниву" ініціалізацію
            if (_streamWrapper == null)
            {
                _streamWrapper = new NetworkStreamWrapper(_client.GetStream());
            }
            return _streamWrapper;
        }

        public void Close() => _client.Close();
        public void Dispose() => _client.Dispose();
    }
}
