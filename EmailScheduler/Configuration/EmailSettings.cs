namespace EmailScheduler.Configuration
{
    public class EmailSettings
    {
        public bool Enabled { get; set; } = true;
        public int MaxRetries { get; set; } = 3;
        public int RetryDelaySeconds { get; set; } = 10;
        public int TimeoutSeconds { get; set; } = 60;
        public int MaxConsecutiveFailures { get; set; } = 5;
    }
}
