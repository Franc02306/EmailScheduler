using Microsoft.Extensions.Configuration;
using EmailScheduler.Configuration;
using EmailScheduler.Services;

namespace EmailScheduler
{
    internal class Program
    {
        static void Main(string[] args)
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

                var result = hanaService.ExecuteQuery("TestConnection.sql");

                Console.WriteLine($"Conexión exitosa: {result.Rows[0]["Schema"]}");
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error: {ex.Message}");
                Environment.ExitCode = 1;
            }
        }
    }
}