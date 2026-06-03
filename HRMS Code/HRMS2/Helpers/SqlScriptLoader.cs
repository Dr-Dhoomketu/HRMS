using System.Reflection;

namespace HRMS2.Helpers
{
    public static class SqlScriptLoader
    {
        public static IEnumerable<string> GetAllEmbeddedSql()
        {
            var assembly = Assembly.GetExecutingAssembly();

            return assembly
                .GetManifestResourceNames()
                .Where(r => r.EndsWith(".sql", StringComparison.OrdinalIgnoreCase));
        }

        public static string LoadSql(string resourceName)
        {
            var assembly = Assembly.GetExecutingAssembly();

            using var stream = assembly.GetManifestResourceStream(resourceName)
                ?? throw new InvalidOperationException($"SQL resource not found: {resourceName}");

            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }
    }
}
