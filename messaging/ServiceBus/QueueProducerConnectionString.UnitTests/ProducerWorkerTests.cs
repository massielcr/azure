using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using QueueSenderConnectionString.Configuration;
using QueueSenderConnectionString.Workers;

namespace QueueSenderConnectionString.UnitTests
{
    [TestFixture]
    public class ProducerWorkerTests
    {
        [Test]
        public async Task ExecuteAsync_WhenMessageSizeIsLessThan256KB_SendMessageSuccess()
        {
            var messages = new List<ServiceBusMessage>();
            using var cts = new CancellationTokenSource();

            //Arrange
            var senderMock = new Mock<ServiceBusSender>();
            var batch = ServiceBusModelFactory.ServiceBusMessageBatch(
                batchSizeBytes: 1024,
                batchMessageStore: messages,
                tryAddCallback: _ => true);

            senderMock.Setup(s => s.CreateMessageBatchAsync(It.IsAny<CancellationToken>()))
                                   .ReturnsAsync(batch);

            senderMock.Setup(s => s.SendMessagesAsync(batch, It.IsAny<CancellationToken>()))
                      .Callback(() => cts.Cancel())
                      .Returns(Task.CompletedTask);

            var configurationOptions = Options.Create(new ProducerOptions
            {
                BatchSize = 5,
                TotalSize = 10,
                QueueName = "orders-queue-connectionstring"
            });

            //Act
            var sut = new ProducerWorker(senderMock.Object, configurationOptions, NullLogger<ProducerWorker>.Instance);

            await sut.StartAsync(cts.Token);
            await sut.ExecuteTask!;


            //Assert
            Assert.That(messages, Has.Count.EqualTo(5));
            Assert.That(messages[0].Body.ToString(), Is.EqualTo("Message 0"));
            senderMock.Verify(s => s.SendMessagesAsync(batch, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Test]
        public async Task ExecuteAsync_WhenMessageSizeIsGreaterThan256KB_ThrowInvalidOperationException()
        {
            var messages = new List<ServiceBusMessage>();
            using var cts = new CancellationTokenSource();

            var senderMock = new Mock<ServiceBusSender>();
            var loggerMock = new Mock<ILogger<ProducerWorker>>();

            //Arrange
            var batch = ServiceBusModelFactory.ServiceBusMessageBatch(
                batchSizeBytes: 1024,
                batchMessageStore: messages,
                tryAddCallback: msg => msg.Body.ToString() != "Message 0");

            senderMock.Setup(s => s.CreateMessageBatchAsync(It.IsAny<CancellationToken>()))
                                   .ReturnsAsync(batch);

            senderMock.Setup(s => s.SendMessagesAsync(batch, It.IsAny<CancellationToken>()))
                      .Callback(() => cts.Cancel())
                      .Returns(Task.CompletedTask);


            var configurationOptions = Options.Create(new ProducerOptions
            {
                BatchSize = 5,
                TotalSize = 10,
                QueueName = "orders-queue"
            });

            //Act
            var sut = new ProducerWorker(senderMock.Object, configurationOptions, loggerMock.Object);

            await sut.StartAsync(cts.Token);
            await sut.ExecuteTask!;

            //Assert
            Assert.That(messages, Has.Count.EqualTo(4));
            Assert.That(messages.Select(m => m.Body.ToString()), Does.Not.Contain("Message 0"));
            senderMock.Verify(s => s.SendMessagesAsync(batch, It.IsAny<CancellationToken>()), Times.Once);

            loggerMock.Verify(
                x => x.Log(
                    LogLevel.Warning,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, _) => v.ToString()!.Contains("Message 0 is too large to fit in the batch.")),
                    null,
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }
    }
}
