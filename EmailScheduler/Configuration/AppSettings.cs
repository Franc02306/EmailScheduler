namespace EmailScheduler.Configuration
{
    public class AppSettings
    {
        public ConnectionStrings ConnectionStrings { get; set; } = new();
        public SmtpSettings SmtpSettings { get; set; } = new();
        public EmailSettings EmailSettings { get; set; } = new();
    }
}
