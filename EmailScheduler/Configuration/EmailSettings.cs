namespace EmailScheduler.Configuration
{
    public class EmailSettings
    {
        public bool Enabled { get; set; } = true;
        public int MaxRetries { get; set; } = 3;
        public int TimeoutSeconds { get; set; } = 60;
    }
}
