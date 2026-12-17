using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using QueueSenderConnectionString.Configuration;
using QueueSenderConnectionString.Workers;

namespace QueueSenderConnectionString.UnitTests
{
    [TestFixture]
    public class SenderWorkerTests
    {
        [Test]
        public async Task ExecuteAsync_WhenMessageSizeIsLessThan256KB_SendMessageSuccess()
        {
            var messages = new List<ServiceBusMessage>();

            //Arrange
            var senderMock = new Mock<ServiceBusSender>();
            var batch = ServiceBusModelFactory.ServiceBusMessageBatch(
                batchSizeBytes: 1024,
                batchMessageStore: messages,
                tryAddCallback: _ => true);

            senderMock.Setup(s => s.CreateMessageBatchAsync(It.IsAny<CancellationToken>()))
                                   .ReturnsAsync(batch);

            var configurationOptions = Options.Create(new SenderOptions
            {
                BatchSize = 5,
                QueueName = "orders-queue"
            });

            //Act
            var sut = new SenderWorker(senderMock.Object, configurationOptions, NullLogger<SenderWorker>.Instance);

            await sut.StartAsync(CancellationToken.None);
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

            //Arrange
            var senderMock = new Mock<ServiceBusSender>();
            var batch = ServiceBusModelFactory.ServiceBusMessageBatch(
                batchSizeBytes: 262144,
                batchMessageStore: messages,
                tryAddCallback: _ => false);

            senderMock.Setup(s => s.CreateMessageBatchAsync(It.IsAny<CancellationToken>()))
                                   .ReturnsAsync(batch);

            var configurationOptions = Options.Create(new SenderOptions
            {
                BatchSize = 5,
                QueueName = "orders-queue"
            });

            //Act
            var sut = new SenderWorker(senderMock.Object, configurationOptions, NullLogger<SenderWorker>.Instance);

            await sut.StartAsync(CancellationToken.None);

            //Assert
            var ex = Assert.ThrowsAsync<InvalidOperationException>(async () => await sut.ExecuteTask!);
            Assert.That(ex.Message, Does.Contain("Message 0 is too large"));
            senderMock.Verify(s => s.SendMessagesAsync(It.IsAny<ServiceBusMessageBatch>(), It.IsAny<CancellationToken>()), Times.Never);
        }
    }
}
