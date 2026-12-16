using Azure.Messaging.ServiceBus;

public class Program
{
    private const string _connectionString = "";
    private const string _queueName = "orders-queue";

    public static async Task Main(string[] args)
    {
        await Consume();
    }

    public static async Task Consume()
    {
        ServiceBusClientOptions options = new()
        {
            TransportType = ServiceBusTransportType.AmqpWebSockets
        };

        ServiceBusClient client = new(_connectionString, options);
        ServiceBusProcessor processor = client.CreateProcessor(_queueName);

        try
        {
            processor.ProcessMessageAsync += MessageHandler;
            processor.ProcessErrorAsync += ErrorHandler;

            await processor.StartProcessingAsync();

            Console.WriteLine("Press key to stop processing");
            Console.ReadKey();
            await processor.StopProcessingAsync();
        }
        finally
        {
            await processor.DisposeAsync();
            await client.DisposeAsync();

        }
    }

    private static async Task MessageHandler(ProcessMessageEventArgs args)
    {
        string body = args.Message.Body.ToString();

        Console.WriteLine($"Received: {body}");

        await args.CompleteMessageAsync(args.Message);
    }

    private static Task ErrorHandler(ProcessErrorEventArgs args)
    {
        Console.WriteLine(args.Exception.ToString());

        return Task.CompletedTask;
    }
}


