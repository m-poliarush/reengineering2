using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using EchoServer.Interfaces;

namespace EchoServer
{
    public class TcpListenerWrapper : IServerTcpListener
    {
        private readonly TcpListener _listener;

        public TcpListenerWrapper(IPAddress address, int port)
        {
            _listener = new TcpListener(address, port);
        }

        public async Task<IServerTcpClient> AcceptTcpClientAsync()
        {
            var client = await _listener.AcceptTcpClientAsync();
            return new TcpClientWrapper(client); // Повертаємо нашу обгортку
        }

        public void Start() => _listener.Start();
        public void Stop() => _listener.Stop();
    }
}
