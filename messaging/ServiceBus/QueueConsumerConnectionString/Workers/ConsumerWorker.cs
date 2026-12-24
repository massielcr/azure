using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace QueueProcesorConnectionString.Workers
{
    public class ConsumerWorker(ServiceBusProcessor processor, ILogger<ConsumerWorker> logger) : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            processor.ProcessMessageAsync += MessageHandler;
            processor.ProcessErrorAsync += ErrorHandler;

            try
            {
                while (!stoppingToken.IsCancellationRequested)
                {
                    logger.LogInformation("Starting processor worker");

                    await processor.StartProcessingAsync(stoppingToken);
                }              
            }
            catch(OperationCanceledException ex) when (stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning($"Operation was cancelled. {ex.Message}");
            }
            catch(Exception ex)
            {
                logger.LogCritical(ex, "Unhandled Error");
            }
            finally
            {
                logger.LogInformation("Stopping processor worker");

                await processor.StopProcessingAsync();

                processor.ProcessMessageAsync -= MessageHandler;
                processor.ProcessErrorAsync -= ErrorHandler;

                logger.LogInformation("Stopped processor worker");
            }           
        }

        private async Task MessageHandler(ProcessMessageEventArgs args)
        {
            string body = args.Message.Body.ToString();

            logger.LogInformation($"Received: {body}");

            await args.CompleteMessageAsync(args.Message, args.CancellationToken);
        }

        private Task ErrorHandler(ProcessErrorEventArgs args)
        {
            logger.LogError(args.Exception, "Error ocurred");

            return Task.CompletedTask;
        }
    }
}
