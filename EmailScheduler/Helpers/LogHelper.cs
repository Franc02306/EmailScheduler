namespace EmailScheduler.Helpers
{
    public static class LogHelper
    {
        private static readonly string _logDirectory = Path.Combine(AppContext.BaseDirectory, "Logs");
        private static readonly object _lock = new();

        public static void Info(string message) => Write("INFO", message);

        public static void Warning(string message) => Write("WARNING", message);

        public static void Error(string message) => Write("ERROR", message);

        /// <summary>
        /// Método para escribir mensajes en el log
        /// </summary>
        private static void Write(string level, string message)
        {
            var now = DateTime.Now;
            var line = $"[{now:yyyy-MM-dd HH:mm:ss}] [{level}] {message}";

            if (level == "ERROR")
                Console.Error.WriteLine(line);
            else
                Console.WriteLine(line);

            try
            {
                lock (_lock)
                {
                    Directory.CreateDirectory(_logDirectory);

                    var path = Path.Combine(_logDirectory, $"{now:yyyy-MM-dd}.log");

                    File.AppendAllText(path, line + Environment.NewLine);
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"No se pudo escribir el log: {ex.Message}");
            }
        }
    }
}
