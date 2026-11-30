using System.Net;
using System.Text.RegularExpressions;

namespace EmailScheduler.Helpers
{
    public static class TemplateHelper
    {
        /// <summary>
        /// Cargar una plantilla HTML desde un archivo y reemplazar las variables con los valores proporcionados
        /// </summary>
        public static string LoadTemplate(string fileName, Dictionary<string, string> values, Dictionary<string, string>? htmlValues = null)
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Templates", fileName);

            if (!File.Exists(path))
                throw new FileNotFoundException($"No se encontró la plantilla: {fileName}", path);

            var html = File.ReadAllText(path);

            return Regex.Replace(html, @"\{\{(\w+)\}\}", match =>
            {
                var key = match.Groups[1].Value;

                if (values.TryGetValue(key, out var value))
                    return WebUtility.HtmlEncode(value);

                if (htmlValues != null && htmlValues.TryGetValue(key, out var htmlValue))
                    return htmlValue;

                throw new InvalidOperationException($"No se configuró la variable: {key}");
            });
        }
    }
}
