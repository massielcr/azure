using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using QueueSenderConnectionString.Configuration;

namespace QueueSenderConnectionString.Workers
{
    public class SenderWorker(ServiceBusSender sender, IOptions<SenderOptions> configurationOptions, ILogger<SenderWorker> logger) : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                while (!stoppingToken.IsCancellationRequested)
                {
                    using ServiceBusMessageBatch messageBatch = await sender.CreateMessageBatchAsync();

                    for (int i = 0; i < configurationOptions.Value.BatchSize; i++)
                    {
                        if (!messageBatch.TryAddMessage(new ServiceBusMessage($"Message {i}")))
                        {
                            logger.LogWarning($"Message {i} is too large to fit in the batch.");
                        }
                    }

                    await sender.SendMessagesAsync(messageBatch);

                    logger.LogInformation($"A batch of {configurationOptions.Value.BatchSize} messages has been published to {configurationOptions.Value.QueueName}.");
                }               
            }
            catch (OperationCanceledException ex) when (stoppingToken.IsCancellationRequested)
            {
                logger.LogInformation(ex, "Operation was cancelled.");
            }
            catch (Exception ex)
            {
                logger.LogCritical(ex, "Unhandled error.");
            }
        }
    }
}
