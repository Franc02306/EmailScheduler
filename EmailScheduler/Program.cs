using EmailScheduler.Configuration;
using EmailScheduler.Services;
using EmailScheduler.Helpers;
using Microsoft.Extensions.Configuration;

namespace EmailScheduler
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            try
            {
                LogHelper.Info("Inicio de ejecución de EmailScheduler.");

                var builder = new ConfigurationBuilder().SetBasePath(AppContext.BaseDirectory).AddJsonFile("appsettings.json", optional: false);

                #if DEBUG
                builder.AddJsonFile("appsettings.Development.json", optional: false);

                #endif
                var settings = builder.Build().Get<AppSettings>() 
                    ?? throw new Exception("No se pudo cargar la configuración.");

                var hanaService = new HanaService(settings.ConnectionStrings);
                var emailService = new EmailService(settings.SmtpSettings, settings.EmailSettings);

                var result = hanaService.ExecuteQuery("TestConnection.sql");

                LogHelper.Info($"Conexión exitosa: {result.Rows[0]["Schema"]}");

                var pendingTravelExpenseService = new PendingTravelExpenseService(hanaService, emailService, settings.EmailSettings);

                int failed;

                if (args.Length == 0)
                    failed = await pendingTravelExpenseService.ExecuteAsync();
                else if (args.Length == 1 && args[0] == "--send-viaticos")
                    failed = await pendingTravelExpenseService.ExecuteAsync(send: true);
                else if (args.Length == 2 && args[0] == "--test-viaticos")
                    failed = await pendingTravelExpenseService.ExecuteAsync(testRecipient: args[1]);
                else
                    throw new ArgumentException("Argumentos de ejecución inválidos.");

                LogHelper.Info(failed == 0 ? "Proceso finalizado correctamente." : "Proceso finalizado con errores.");

                Environment.ExitCode = failed == 0 ? 0 : 1;
            }
            catch (Exception ex)
            {
                LogHelper.Error(ex.Message);
                Environment.ExitCode = 1;
            }
        }
    }
}