using Azure.Messaging.ServiceBus;

public class Program
{
    private const string _connectionString = "";
    private const string _queueName = "orders-queue";
    private const int _batchSize = 3;

    public static async Task Main(string[] args)
    {
        await Produce();
    }

    public static async Task Produce()
    {
        ServiceBusClientOptions options = new()
        {
            TransportType = ServiceBusTransportType.AmqpWebSockets
        };

        ServiceBusClient client = new ServiceBusClient(_connectionString, options);
        ServiceBusSender sender = client.CreateSender(_queueName);

        using ServiceBusMessageBatch messageBatch = await sender.CreateMessageBatchAsync();

        for(int i = 0; i < _batchSize; i++)
        {
            if (!messageBatch.TryAddMessage(new ServiceBusMessage($"Message {i}")))
            {
                throw new Exception($"The message {i} is too large.");
            }
        }

        try
        {
            await sender.SendMessagesAsync(messageBatch);
            Console.WriteLine($"A batch of {_batchSize} messages has been published to {_queueName}");

        }
        finally
        {
            await sender.DisposeAsync();
            await client.DisposeAsync();
        }
    }
}
