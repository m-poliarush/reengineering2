using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using EchoServer.Interfaces;
using EchoServer;

namespace NetSdrClientAppTests
{
    public class NetworkWrappersTests
    {
        private int _testPort;
        private readonly IPAddress _testAddress = IPAddress.Loopback;
        private IServerTcpListener _listenerWrapper;

        [SetUp]
        public void Setup()
        {
            var tempListener = new TcpListener(IPAddress.Loopback, 0);
            tempListener.Start();
            _testPort = ((IPEndPoint)tempListener.LocalEndpoint).Port;
            tempListener.Stop();

            _listenerWrapper = new TcpListenerWrapper(_testAddress, _testPort);
        }

        [TearDown]
        public void TearDown()
        {
            _listenerWrapper?.Stop();
        }

        [Test]
        public async Task Wrappers_FullEchoTest_HappyPath()
        {
            // --- Arrange ---
            _listenerWrapper.Start();

            var testMessage = "hello-wrapper";
            var testBytes = Encoding.UTF8.GetBytes(testMessage);
            var readBuffer = new byte[1024];

            // --- Act ---
            Task<IServerTcpClient> acceptTask = _listenerWrapper.AcceptTcpClientAsync();

            using var client = new System.Net.Sockets.TcpClient();
            await client.ConnectAsync(_testAddress, _testPort);
            using var clientStream = client.GetStream();
            using var serverClientWrapper = await acceptTask;

            Assert.That(serverClientWrapper, Is.InstanceOf<TcpClientWrapper>());

            using var serverStreamWrapper = serverClientWrapper.GetStream();
            Assert.That(serverStreamWrapper, Is.InstanceOf<NetworkStreamWrapper>());

            await clientStream.WriteAsync(testBytes, 0, testBytes.Length);

            int bytesRead = await serverStreamWrapper.ReadAsync(readBuffer, 0, readBuffer.Length, CancellationToken.None);

            await serverStreamWrapper.WriteAsync(readBuffer, 0, bytesRead, CancellationToken.None);

            int echoBytesRead = await clientStream.ReadAsync(readBuffer, 0, readBuffer.Length);

            // --- Assert ---
            var echoMessage = Encoding.UTF8.GetString(readBuffer, 0, echoBytesRead);

            Assert.That(echoMessage, Is.EqualTo(testMessage));
            Assert.That(bytesRead, Is.EqualTo(testBytes.Length));
        }
    }
}
