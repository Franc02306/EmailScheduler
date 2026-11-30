namespace EmailScheduler.Models
{
    public class EmailSendException : Exception
    {
        public bool IsInfrastructureError { get; }
        public bool StopBatch { get; }

        public EmailSendException(string message, bool isInfrastructureFailure = false, 
            bool stopBatch = false, Exception? innerException = null) : base(message, innerException)
        {
            IsInfrastructureError = isInfrastructureFailure;
            StopBatch = stopBatch;
        }
    }
}
