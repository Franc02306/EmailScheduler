namespace EmailScheduler.Models
{
    public class EmailMessage
    {
        public List<string> To { get; set; } = new();
        public List<string> Cc { get; set; } = new();
        public List<string> Bcc { get; set; } = new();
        public string Subject { get; set; } = string.Empty;
        public string HtmlBody { get; set; } = string.Empty;
        public List<string> Attachments { get; set; } = new();
        public bool IsHighPriority { get; set; } = false;
    }
}
