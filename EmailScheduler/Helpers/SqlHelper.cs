namespace EmailScheduler.Helpers
{
    public static class SqlHelper
    {
        /// <summary>
        /// Cargar una consulta SQL desde un archivo en la carpeta "Queries"
        /// </summary>
        public static string LoadQuery(string fileName)
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Queries", fileName);

            if (!File.Exists(path))
                throw new FileNotFoundException($"No se encontró la consulta SQL: {fileName}", path);

            return File.ReadAllText(path);
        }
    }
}
