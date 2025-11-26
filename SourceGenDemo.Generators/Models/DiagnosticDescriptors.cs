using Microsoft.CodeAnalysis;

namespace SourceGenDemo.Generators.Models
{
    internal static class DiagnosticDescriptors
    {
        internal static readonly DiagnosticDescriptor NotSupportedProgrammingLanguage = new(
            id: "MYWARN0001",
            title: "Not supported programming language",
            messageFormat: "This generator is supposed to work with C# code only",
            category: "SourceGenDemo",
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true);
    }
}
