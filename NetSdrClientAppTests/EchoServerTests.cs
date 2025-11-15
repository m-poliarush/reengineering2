using NUnit.Framework;
using Moq;
using EchoServer;
using System.Threading.Tasks;
using System.Threading;
using System.Text;
using EchoServer.Interfaces;

namespace NetSdrClientAppTests;

[TestFixture]
public class EchoServerTests
{
    private Mock<IServerTcpListener> _listenerMock;
    private EchoServer.EchoServer _server;
    private Mock<IServerTcpClient> _clientMock;
    private Mock<IServerNetworkStream> _streamMock;

    [SetUp]
    public void Setup()
    {
        _listenerMock = new Mock<IServerTcpListener>();
        _clientMock = new Mock<IServerTcpClient>();
        _streamMock = new Mock<IServerNetworkStream>();
        _clientMock.Setup(c => c.GetStream()).Returns(_streamMock.Object);
        _server = new EchoServer.EchoServer(_listenerMock.Object);
    }

    [Test]
    public void Stop_CallsListenerStop()
    {
        // Act
        _server.Stop();

        // Assert
        _listenerMock.Verify(l => l.Stop(), Times.Once());
    }

    [Test]
    public async Task HandleClientAsync_EchoesData_WhenDataReceived()
    {
        // Arrange
        var inputData = Encoding.UTF8.GetBytes("hello");
        int callCount = 0;

        _streamMock.Setup(s => s.ReadAsync(It.IsAny<byte[]>(), 0, It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Callback<byte[], int, int, CancellationToken>((buffer, offset, count, token) =>
            {
                if (callCount == 0)
                {
                    inputData.CopyTo(buffer, 0);
                }
            })
            .ReturnsAsync(() =>
            {
                callCount++;
                if (callCount == 1)
                {
                    return inputData.Length;
                }
                return 0;
            });

        // Act
        await EchoServer.EchoServer.HandleClientAsync(_clientMock.Object, CancellationToken.None);

        // Assert
        _streamMock.Verify(
            s => s.WriteAsync(It.Is<byte[]>(b => b[0] == 'h' && b[4] == 'o'), 0, inputData.Length, It.IsAny<CancellationToken>()),
            Times.Once()
        );
        _clientMock.Verify(c => c.Close(), Times.Once());
    }

    [Test]
    public async Task HandleClientAsync_DoesNotWrite_WhenNoDataReceived()
    {
        // Arrange
        _streamMock.Setup(s => s.ReadAsync(It.IsAny<byte[]>(), 0, It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        // Act
        await EchoServer.EchoServer.HandleClientAsync(_clientMock.Object, CancellationToken.None);

        // Assert
        _streamMock.Verify(
            s => s.WriteAsync(It.IsAny<byte[]>(), 0, It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never()
        );
        _clientMock.Verify(c => c.Close(), Times.Once());
    }

    [Test]
    public async Task StartAsync_CoversHappyPathAndObjectDisposedException()
    {
        // Arrange
        _listenerMock.SetupSequence(l => l.AcceptTcpClientAsync())
            .ReturnsAsync(_clientMock.Object)
            .ThrowsAsync(new ObjectDisposedException("Listener stopped"));

        // Act
        await _server.StartAsync();

        // Assert
        _listenerMock.Verify(l => l.Start(), Times.Once());
        _listenerMock.Verify(l => l.AcceptTcpClientAsync(), Times.Exactly(2));
    }

    [Test]
    public async Task StartAsync_CoversGenericExceptionAndContinues()
    {
        // Arrange
        _listenerMock.SetupSequence(l => l.AcceptTcpClientAsync())
            .ThrowsAsync(new Exception("Generic test error"))
            .ThrowsAsync(new ObjectDisposedException("Stopping loop"));

        // Act
        await _server.StartAsync();

        // Assert
        _listenerMock.Verify(l => l.Start(), Times.Once());
        _listenerMock.Verify(l => l.AcceptTcpClientAsync(), Times.Exactly(2));
    }
}