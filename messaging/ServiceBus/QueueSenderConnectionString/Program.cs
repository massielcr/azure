

using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using QueueSenderConnectionString.Configuration;
using QueueSenderConnectionString.Workers;

var builder = Host.CreateApplicationBuilder(args);


builder.Services.AddOptions<SenderOptions>()
    .Bind(builder.Configuration.GetSection(SenderOptions.SectionName))
    .Validate(o => !string.IsNullOrWhiteSpace(o.ConnectionString), "ServiceBus:ConnectionString is required")
    .Validate(o => !string.IsNullOrWhiteSpace(o.QueueName), "ServiceBus:QueueName is required")
    .ValidateOnStart();

builder.Services.AddSingleton(sp =>
{
    var configurationOptions = sp.GetRequiredService<IOptions<SenderOptions>>().Value;

    ServiceBusClientOptions options = new()
    {
        TransportType = configurationOptions.TransportType
    };

    return new ServiceBusClient(configurationOptions.ConnectionString, options);
});


builder.Services.AddSingleton(sp =>
{
    var configurationOptions = sp.GetRequiredService<IOptions<SenderOptions>>().Value;

    var client = sp.GetRequiredService<ServiceBusClient>();

    return client.CreateSender(configurationOptions.QueueName);
});

builder.Services.AddHostedService<SenderWorker>();


IHost host = builder.Build();
await host.RunAsync();