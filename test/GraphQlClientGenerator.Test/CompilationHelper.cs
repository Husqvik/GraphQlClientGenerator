using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace GraphQlClientGenerator.Test;

internal static class CompilationHelper
{
    private static readonly MetadataReference[] References =
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") ?? throw new InvalidOperationException("TRUSTED_PLATFORM_ASSEMBLIES not set"))
        .Split(Path.PathSeparator)
        .Select(path => MetadataReference.CreateFromFile(path))
        .ToArray();

    public static CSharpCompilation CreateCompilation(string sourceCode, string assemblyName, NullableContextOptions nullableContextOptions = NullableContextOptions.Disable)
    {
        var syntaxTree =
            SyntaxFactory.ParseSyntaxTree(
                $$"""
                {{GraphQlGenerator.RequiredNamespaces}}
                using Newtonsoft.Json;

                namespace {{assemblyName}}
                {
                {{sourceCode}}
                }
                """,
                CSharpParseOptions.Default.WithLanguageVersion(Enum.GetValues<LanguageVersion>().Max()));

        var compilationOptions =
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: nullableContextOptions)
                .WithPlatform(Platform.AnyCpu)
                .WithOverflowChecks(true)
                .WithOptimizationLevel(OptimizationLevel.Release)
                .WithSpecificDiagnosticOptions(
                    new Dictionary<string, ReportDiagnostic>
                    {
                        { "CS1701", ReportDiagnostic.Suppress }
                    });

        return CSharpCompilation.Create(assemblyName, [syntaxTree], References, compilationOptions);
    }
}