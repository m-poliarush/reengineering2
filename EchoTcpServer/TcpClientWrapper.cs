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

        private IServerNetworkStream? _streamWrapper;
        private bool _disposed = false;

        public TcpClientWrapper(TcpClient client)
        {
            _client = client;
        }

        public IServerNetworkStream GetStream()
        {
            if (_streamWrapper == null)
            {
                _streamWrapper = new NetworkStreamWrapper(_client.GetStream());
            }
            return _streamWrapper;
        }

        public void Close() => _client.Close();

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (_disposed) return;

            if (disposing)
            {
                _streamWrapper?.Dispose();
                _client?.Dispose();
            }

            _disposed = true;
        }
    }
}
