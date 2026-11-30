using EmailScheduler.Configuration;
using EmailScheduler.Helpers;
using EmailScheduler.Models;
using EmailScheduler.Services;
using Microsoft.Extensions.Configuration;

namespace EmailScheduler
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            try
            {
                var builder = new ConfigurationBuilder().SetBasePath(AppContext.BaseDirectory).AddJsonFile("appsettings.json", optional: false);

#if DEBUG
                builder.AddJsonFile("appsettings.Development.json", optional: false);
#endif

                var settings = builder.Build().Get<AppSettings>()
                    ?? throw new Exception("No se pudo cargar la configuración.");

                var hanaService = new HanaService(settings.ConnectionStrings);
                var emailService = new EmailService(settings.SmtpSettings, settings.EmailSettings);

                var result = hanaService.ExecuteQuery("TestConnection.sql");

                Console.WriteLine($"Conexión exitosa: {result.Rows[0]["Schema"]}");

                if (settings.EmailSettings.Enabled)
                {
                    var html = TemplateHelper.LoadTemplate("NotificationEmail.html", new Dictionary<string, string>
                    {
                        ["Titulo"] = "Prueba de notificación",
                        ["Destinatario"] = "Administrador",
                        ["Mensaje"] = "La conexión a SAP HANA y el envío de correos funcionan correctamente."
                    });

                    var email = new EmailMessage
                    {
                        To = new() { "fasalazar@koplastindustrial.com" },
                        Subject = "EmailScheduler - Prueba de envío",
                        HtmlBody = html
                    };

                    await emailService.SendAsync(email);

                    Console.WriteLine("Correo enviado correctamente.");
                }

                Environment.ExitCode = 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error: {ex.Message}");
                Environment.ExitCode = 1;
            }
        }
    }
}