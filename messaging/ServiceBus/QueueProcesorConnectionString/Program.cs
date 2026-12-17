using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using QueueProcesorConnectionString.Configuration;
using QueueProcesorConnectionString.Workers;


var builder = Host.CreateApplicationBuilder(args);


builder.Services.AddOptions<ProcessorOptions>()
    .Bind(builder.Configuration.GetSection(ProcessorOptions.SectionName))
    .Validate(o => !string.IsNullOrWhiteSpace(o.ConnectionString), "ServiceBus:ConnectionString is required")
    .Validate(o => !string.IsNullOrWhiteSpace(o.QueueName), "ServiceBus:QueueName is required")
    .ValidateOnStart();


builder.Services.AddSingleton(sp =>
{
    var configurationOptions = sp.GetRequiredService<IOptions<ProcessorOptions>>().Value;

    return new ServiceBusClient(configurationOptions.ConnectionString);
});

builder.Services.AddSingleton(sp =>
{
    var configurationOptions = sp.GetRequiredService<IOptions<ProcessorOptions>>().Value;

    var client = sp.GetRequiredService<ServiceBusClient>();

    ServiceBusProcessorOptions serviceOptions = new()
    {
        MaxConcurrentCalls = configurationOptions.MaxConcurrentCalls,
        AutoCompleteMessages = configurationOptions.AutoCompleteMessages
    };

    return client.CreateProcessor(configurationOptions.QueueName, serviceOptions);
});


builder.Services.AddHostedService<ProcessorWorker>();


IHost host = builder.Build();
await host.RunAsync();
