using EmailScheduler.Configuration;
using EmailScheduler.Helpers;
using EmailScheduler.Models;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using System.Net.Sockets;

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
        /// Enviar un correo electrónico con reintentos controlados
        /// </summary>
        public async Task SendAsync(EmailMessage email)
        {
            if (!_emailSettings.Enabled)
                throw new EmailSendException("El envío de correos está deshabilitado.", stopBatch: true);

            if (email.To.Count == 0)
                throw new EmailSendException("No se especificaron destinatarios.");

            if (_emailSettings.MaxRetries < 0 || _emailSettings.RetryDelaySeconds < 0 || _emailSettings.TimeoutSeconds <= 0)
                throw new EmailSendException("La configuración de reintentos es inválida.", stopBatch: true);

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

            var recipients = string.Join(", ", email.To);
            var maxAttempts = _emailSettings.MaxRetries + 1;

            for (int attempt = 1; attempt <= maxAttempts; attempt++)
            {
                bool sending = false;

                using var client = new SmtpClient();
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(_emailSettings.TimeoutSeconds));

                client.Timeout = _emailSettings.TimeoutSeconds * 1000;

                try
                {
                    var security = _smtpSettings.UseSsl ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;

                    await client.ConnectAsync(_smtpSettings.Host, _smtpSettings.Port, security, timeout.Token);
                    await client.AuthenticateAsync(_smtpSettings.UserName, _smtpSettings.Password, timeout.Token);

                    sending = true;

                    await client.SendAsync(new SendRequest(message), timeout.Token);

                    try
                    {
                        await client.DisconnectAsync(true, timeout.Token);
                    }
                    catch (Exception ex)
                    {
                        LogHelper.Warning($"Correo aceptado por SMTP, pero falló la desconexión: {ex.Message}");
                    }

                    return;
                }
                catch (Exception ex)
                {
                    var (retryable, infrastructureFailure, stopBatch) = ClassifyError(ex, sending);

                    if (!retryable || attempt == maxAttempts)
                        throw new EmailSendException(
                            $"Envío fallido a {recipients} | Intentos: {attempt} | {ex.Message}",
                            infrastructureFailure, stopBatch, ex);

                    LogHelper.Warning($"Envío fallido a {recipients} | Intento {attempt}/{maxAttempts} | {ex.Message}");
                }

                LogHelper.Info($"Reintentando envío a {recipients} en {_emailSettings.RetryDelaySeconds} segundos.");

                await Task.Delay(TimeSpan.FromSeconds(_emailSettings.RetryDelaySeconds));
            }
        }

        /// <summary>
        /// Clasificar los errores SMTP para determinar si corresponde reintentar
        /// </summary>
        private static (bool Retryable, bool InfrastructureFailure, bool StopBatch) ClassifyError(Exception ex, bool sending)
        {
            if (ex is MailKit.Security.AuthenticationException or ServiceNotAuthenticatedException or SslHandshakeException)
                return (false, true, true);

            if (ex is SmtpCommandException smtpEx)
            {
                int statusCode = (int)smtpEx.StatusCode;

                if (smtpEx.Message.Contains("SendAsDenied", StringComparison.OrdinalIgnoreCase))
                    return (false, true, true);

                if (statusCode >= 400 && statusCode < 500)
                    return (true, statusCode == 421 || smtpEx.ErrorCode != SmtpErrorCode.RecipientNotAccepted, false);

                if (!sending || smtpEx.ErrorCode == SmtpErrorCode.SenderNotAccepted || statusCode == 530 || statusCode == 535)
                    return (false, true, true);

                return (false, false, false);
            }

            if (ex is SocketException or IOException or TimeoutException or OperationCanceledException or SmtpProtocolException or ServiceNotConnectedException)
                return (!sending, true, false);

            return (false, sending, !sending);
        }
    }
}