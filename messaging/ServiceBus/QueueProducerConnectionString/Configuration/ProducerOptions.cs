using Azure.Messaging.ServiceBus;

namespace QueueSenderConnectionString.Configuration
{
    public class ProducerOptions
    {
        public const string SectionName = "ServiceBus";

        public string ConnectionString { get; set; } = string.Empty;
        public ServiceBusTransportType TransportType { get; set; } = ServiceBusTransportType.AmqpWebSockets;
        public string QueueName { get; set; } = string.Empty;
        public int BatchSize { get; set; } = 3;
        public int TotalSize { get; set; }
    }
}
