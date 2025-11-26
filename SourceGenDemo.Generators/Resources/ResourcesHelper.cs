using System.Reflection;

namespace SourceGenDemo.Generators.Resources
{
    internal static class ResourcesHelper
    {
        internal static string ReadResource(string name)
        {
            var assembly = Assembly.GetExecutingAssembly();

            string resourcePath = Assembly.GetExecutingAssembly().GetManifestResourceNames().Single(str => str.EndsWith(name));

            using Stream stream = assembly.GetManifestResourceStream(resourcePath);
            using StreamReader reader = new(stream);
            return reader.ReadToEnd();
        }
    }
}
