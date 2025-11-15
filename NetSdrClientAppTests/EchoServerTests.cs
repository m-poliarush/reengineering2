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
        // Створюємо "фальшивий" listener
        _listenerMock = new Mock<IServerTcpListener>();

        // Створюємо "фальшивого" клієнта та його "фальшивий" потік
        _clientMock = new Mock<IServerTcpClient>();
        _streamMock = new Mock<IServerNetworkStream>();

        // Налаштовуємо моки: коли сервер попросить потік у клієнта, 
        // повертаємо наш фальшивий потік
        _clientMock.Setup(c => c.GetStream()).Returns(_streamMock.Object);

        // Створюємо сервер, передаючи йому фальшивий listener
        _server = new EchoServer.EchoServer(_listenerMock.Object);
    }

    [Test]
    public void Stop_CallsListenerStop()
    {
        // Act
        _server.Stop();

        // Assert
        // Перевіряємо, що метод Stop() на listener був викликаний 1 раз
        _listenerMock.Verify(l => l.Stop(), Times.Once());
    }

    [Test]
    public async Task HandleClientAsync_EchoesData_WhenDataReceived()
    {
        // Arrange
        var inputData = Encoding.UTF8.GetBytes("hello");

        // Створимо змінну, щоб відстежувати, скільки разів ми викликали ReadAsync
        int callCount = 0;

        // Використовуємо ОДИН .Setup(), а не SetupSequence
        _streamMock.Setup(s => s.ReadAsync(It.IsAny<byte[]>(), 0, It.IsAny<int>(), It.IsAny<CancellationToken>()))

            // 1. Викликаємо Callback, щоб заповнити буфер
            //    Цей Callback буде викликатися КОЖЕН раз
            .Callback<byte[], int, int, CancellationToken>((buffer, offset, count, token) =>
            {
                // Ми заповнюємо буфер "hello" ТІЛЬКИ під час першого виклику
                if (callCount == 0)
                {
                    inputData.CopyTo(buffer, 0);
                }
            })

            // 2. Викликаємо ReturnsAsync, щоб повернути кількість прочитаних байт
            //    Цей ReturnsAsync також буде викликатися КОЖЕН раз
            .ReturnsAsync(() =>
            {
                // Збільшуємо лічильник
                callCount++;

                // Якщо це ПЕРШИЙ виклик, повертаємо 5 (довжина "hello")
                if (callCount == 1)
                {
                    return inputData.Length;
                }

                // Якщо це ДРУГИЙ (або будь-який наступний) виклик, 
                // повертаємо 0, щоб завершити цикл while
                return 0;
            });

        // Act
        // Викликаємо метод, який ми зробили 'internal'
        await _server.HandleClientAsync(_clientMock.Object, CancellationToken.None);

        // Assert
        // Перевіряємо, що сервер відправив (WriteAsync) назад *саме* ті дані,
        // які він отримав ("hello")
        _streamMock.Verify(
            s => s.WriteAsync(It.Is<byte[]>(b => b[0] == 'h' && b[4] == 'o'), 0, inputData.Length, It.IsAny<CancellationToken>()),
            Times.Once()
        );

        // Перевіряємо, що клієнт був закритий
        _clientMock.Verify(c => c.Close(), Times.Once());
    }

    [Test]
    public async Task HandleClientAsync_DoesNotWrite_WhenNoDataReceived()
    {
        // Arrange
        // Налаштовуємо потік, щоб він одразу повернув 0 (немає даних)
        _streamMock.Setup(s => s.ReadAsync(It.IsAny<byte[]>(), 0, It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        // Act
        await _server.HandleClientAsync(_clientMock.Object, CancellationToken.None);

        // Assert
        // Перевіряємо, що сервер *ніколи* не викликав WriteAsync
        _streamMock.Verify(
            s => s.WriteAsync(It.IsAny<byte[]>(), 0, It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never() // Ніколи
        );

        // Клієнт все одно має бути закритий
        _clientMock.Verify(c => c.Close(), Times.Once());
    }
}