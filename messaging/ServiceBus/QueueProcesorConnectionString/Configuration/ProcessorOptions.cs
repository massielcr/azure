namespace QueueProcesorConnectionString.Configuration
{
    public class ProcessorOptions
    {
        public const string SectionName = "ServiceBus";

        public string ConnectionString { get; set; } = string.Empty;
        public string QueueName { get; set; } = string.Empty;
        public int MaxConcurrentCalls { get; set; } = 5;
        public bool AutoCompleteMessages { get; set; } = false;

    }
}
