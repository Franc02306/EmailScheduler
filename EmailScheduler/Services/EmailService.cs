using EmailScheduler.Configuration;
using EmailScheduler.Models;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace EmailScheduler.Services
{
    public class EmailService
    {
        private readonly SmtpSettings _smtpSettings;
        private readonly EmailSettings _emailSettings;

        public EmailService(SmtpSettings smtpSettings, EmailSettings emailSettings)
        {
            _smtpSettings = smtpSettings;
            _emailSettings = emailSettings;
        }

        /// <summary>
        /// Enviar un correo electrónico mediante SMTP
        /// </summary>
        public async Task SendAsync(EmailMessage email)
        {
            if (!_emailSettings.Enabled)
                throw new InvalidOperationException("El envío de correos está deshabilitado.");

            if (email.To.Count == 0)
                throw new InvalidOperationException("No se especificaron destinatarios.");

            var message = new MimeMessage();

            message.From.Add(new MailboxAddress(_smtpSettings.SenderName, _smtpSettings.SenderEmail));

            foreach (var address in email.To)
                message.To.Add(MailboxAddress.Parse(address));

            foreach (var address in email.Cc)
                message.Cc.Add(MailboxAddress.Parse(address));

            foreach (var address in email.Bcc)
                message.Bcc.Add(MailboxAddress.Parse(address));

            message.Subject = email.Subject;

            if (email.IsHighPriority)
            {
                message.Importance = MessageImportance.High;
                message.Priority = MessagePriority.Urgent;
                message.XPriority = XMessagePriority.Highest;
            }

            var body = new BodyBuilder { HtmlBody = email.HtmlBody };

            foreach (var attachment in email.Attachments)
                body.Attachments.Add(attachment);

            message.Body = body.ToMessageBody();

            using var client = new SmtpClient();

            client.Timeout = _emailSettings.TimeoutSeconds * 1000;

            var security = _smtpSettings.UseSsl ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;

            await client.ConnectAsync(_smtpSettings.Host, _smtpSettings.Port, security);
            await client.AuthenticateAsync(_smtpSettings.UserName, _smtpSettings.Password);
            await client.SendAsync(new SendRequest(message));
            await client.DisconnectAsync(true);
        }
    }
}