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
    public class NetworkingWrappersTests
    {
        private int _testPort;
        private readonly IPAddress _testAddress = IPAddress.Loopback;
        private TcpListenerWrapper? _listenerWrapper;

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
        public async Task Wrappers_FullEchoTest_PassesDataCorrectly()
        {
            // Arrange
            _listenerWrapper!.Start();
            var testMessage = "hello-wrapper-test";
            var testBytes = Encoding.UTF8.GetBytes(testMessage);
            var readBuffer = new byte[1024];

            // Act
            Task<IServerTcpClient> acceptTask = _listenerWrapper.AcceptTcpClientAsync();
            using var client = new System.Net.Sockets.TcpClient();
            await client.ConnectAsync(_testAddress, _testPort);
            using var clientStream = client.GetStream();

            using var serverClientWrapper = await acceptTask;
            using var serverStreamWrapper = serverClientWrapper.GetStream();

            await clientStream.WriteAsync(testBytes.AsMemory(), CancellationToken.None);
            int bytesRead = await serverStreamWrapper.ReadAsync(readBuffer, 0, readBuffer.Length, CancellationToken.None);
            await serverStreamWrapper.WriteAsync(readBuffer, 0, bytesRead, CancellationToken.None);
            int echoBytesRead = await clientStream.ReadAsync(readBuffer.AsMemory(), CancellationToken.None);

            // Assert
            var echoMessage = Encoding.UTF8.GetString(readBuffer, 0, echoBytesRead);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(echoMessage, Is.EqualTo(testMessage), "Повідомлення не співпало");
                Assert.That(bytesRead, Is.EqualTo(testBytes.Length), "Кількість байт не співпала");
            }
        }
    }
}
