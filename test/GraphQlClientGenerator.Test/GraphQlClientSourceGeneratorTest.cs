using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace GraphQlClientGenerator.Test;

public class GraphQlClientSourceGeneratorTest : IDisposable
{
    private const string FileNameTestSchema = "GraphQlClientSourceGeneratorTest";

    private readonly AdditionalFile _fileGraphQlSchema =
        CreateAdditionalFile("GraphQlClientGenerator.Test.TestSchemas.TestSchema3", $"{FileNameTestSchema}.GQL.Schema.Json");

    private readonly AdditionalFile _fileMappingRules =
        CreateAdditionalFile("GraphQlClientGenerator.Test.RegexCustomScalarFieldTypeMappingRules", "RegexScalarFieldTypeMappingProvider.gql.config.JSON");

    private static AdditionalFile CreateAdditionalFile(string resourceName, string fileName)
    {
        var resourceStream =
            typeof(GraphQlGeneratorTest).Assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"resource \"{resourceName}\" not found");

        var fullFileName = Path.Combine(Path.GetTempPath(), fileName);
        using var fileStream = File.Create(fullFileName);
        resourceStream.CopyTo(fileStream);
        return new AdditionalFile(fullFileName);
    }

    public void Dispose()
    {
        if (File.Exists(_fileGraphQlSchema.Path))
            File.Delete(_fileGraphQlSchema.Path);

        if (File.Exists(_fileMappingRules.Path))
            File.Delete(_fileMappingRules.Path);
    }

    [Theory]
    [InlineData("GraphQlClientGenerator.DefaultScalarFieldTypeMappingProvider, GraphQlClientGenerator", false)]
    [InlineData(null, true)]
    public Task SourceGeneration(string scalarFieldTypeMappingProviderTypeName, bool useFileScopedNamespace)
    {
        var generatedSource = GenerateSource(SetupGeneratorOptions(OutputType.SingleFile, useFileScopedNamespace, scalarFieldTypeMappingProviderTypeName), null);

        generatedSource.Encoding.ShouldBe(Encoding.UTF8);
        var sourceCode = generatedSource.ToString();
        return Verify(sourceCode).UseParameters(useFileScopedNamespace);
    }

    [Fact]
    public Task SourceGenerationWithRegexCustomScalarFieldTypeMappingProvider()
    {
        var options = SetupGeneratorOptions(OutputType.SingleFile, false, null);
        options.Add("build_property.GraphQlClientGenerator_DataClassMemberNullability", nameof(DataClassMemberNullability.DefinedBySchema));
        options.Add("build_property.GraphQlClientGenerator_GenerationOrder", nameof(GenerationOrder.Alphabetical));
        options.Add("build_property.GraphQlClientGenerator_EnableNullableReferences", "true");
        options.Add("build_property.GraphQlClientGenerator_InputObjectMode", "POCO");
        options.Add("build_property.GraphQlClientGenerator_IntegerTypeMapping", nameof(IntegerTypeMapping.Int64));

        var generatedSource = GenerateSource(options, _fileMappingRules, NullableContextOptions.Enable);
        var sourceCode = generatedSource.ToString();
        return Verify(sourceCode);
    }

    [Fact]
    public void SourceGenerationWithOneClassPerFile()
    {
        var options = SetupGeneratorOptions(OutputType.OneClassPerFile, true, null);
        options["build_property.GraphQlClientGenerator_InputObjectMode"] = nameof(InputObjectMode.Poco);
        options["build_property.GraphQlClientGenerator_BooleanTypeMapping"] = "Bolean";
        var result = RunGenerator(options, null, NullableContextOptions.Disable);
        result.Diagnostics.Single(d => d.Severity is DiagnosticSeverity.Error).GetMessage().ShouldBe("\"GraphQlClientGenerator_BooleanTypeMapping\" value \"Bolean\" is not valid; allowed values: Boolean, Custom");
        result.GeneratedSources.Length.ShouldBe(70);
        var fileSizes = result.GeneratedSources.Where(s => s.HintName != "BaseClasses.cs").Select(s => s.SourceText.ToString().ReplaceLineEndings().Length).ToArray();
        fileSizes.ShouldBe(
            [4055, 877, 711, 924, 1537, 618, 753, 1059, 672, 690, 1422, 2853, 10653, 3351, 4473, 1354, 3776, 3516, 3634, 2596, 2482, 5537, 4035, 1573, 2452, 4560, 4360, 1603, 2431, 4116, 3513, 1592, 1131, 4193, 1768, 1555, 1840, 8701, 1641, 4868, 1710, 782, 2160, 7341, 2844, 4203, 1153, 3707, 3016, 2024, 2713, 1406, 4905, 842, 1139, 1401, 5165, 3717, 1003, 1397, 4759, 3033, 1001, 843, 1725, 1274, 1047, 853, 10473]);

        options["build_property.GraphQlClientGenerator_EnableNullableReferences"] = "true";
        result = RunGenerator(options, null, NullableContextOptions.Enable);
        result.GeneratedSources.Count(s => s.SourceText.ToString().Contains("#nullable")).ShouldBe(61);

        options["build_property.GraphQlClientGenerator_IgnoreServiceUrlCertificateErrors"] =
            options["build_property.GraphQlClientGenerator_IncludeDeprecatedFields"] =
                options["build_property.GraphQlClientGenerator_EnableNullableReferences"] =
                    options["build_property.GraphQlClientGenerator_FileScopedNamespaces"] = "ture";

        var errorMessages = RunGenerator(options, null, NullableContextOptions.Disable).Diagnostics.Where(d => d.Severity is DiagnosticSeverity.Error).Select(d => d.GetMessage()).ToArray();
        errorMessages.Length.ShouldBe(5);
        errorMessages.ShouldContain("\"GraphQlClientGenerator_IncludeDeprecatedFields\" value \"ture\" is not valid; allowed values: true, false");

        options["build_property.GraphQlClientGenerator_ServiceUrl"] = "https://localhost";
        RunGenerator(options, null, NullableContextOptions.Disable).Diagnostics.Count(d => d.Severity is DiagnosticSeverity.Error).ShouldBe(1);
    }

    private static Dictionary<string, string> SetupGeneratorOptions(OutputType outputType, bool useFileScopedNamespaces, string scalarFieldTypeMappingProviderTypeName)
    {
        var configurationOptions =
            new Dictionary<string, string>
            {
                { "build_property.GraphQlClientGenerator_ClassPrefix", "SourceGenerated" },
                { "build_property.GraphQlClientGenerator_ClassSuffix", "V2" },
                { "build_property.GraphQlClientGenerator_IncludeDeprecatedFields", "true" },
                { "build_property.GraphQlClientGenerator_CodeDocumentationType", nameof(CodeDocumentationType.XmlSummary) },
                { "build_property.GraphQlClientGenerator_FloatTypeMapping", nameof(FloatTypeMapping.Double) },
                { "build_property.GraphQlClientGenerator_BooleanTypeMapping", nameof(BooleanTypeMapping.Boolean) },
                { "build_property.GraphQlClientGenerator_IdTypeMapping", nameof(IdTypeMapping.String) },
                { "build_property.GraphQlClientGenerator_JsonPropertyGeneration", nameof(JsonPropertyGenerationOption.CaseSensitive) },
                { "build_property.GraphQlClientGenerator_CustomClassMapping", "Query:Tibber|RootMutation:TibberMutation Consumption:ConsumptionEntry;Production:ProductionEntry" },
                { "build_property.GraphQlClientGenerator_Headers", "Authorization:Basic XXX|X-REQUEST-ID:123456789" },
                { "build_property.GraphQlClientGenerator_HttpMethod", "" },
                { "build_property.GraphQlClientGenerator_ScalarFieldTypeMappingProvider", scalarFieldTypeMappingProviderTypeName ?? "" },
                { "build_property.GraphQlClientGenerator_EnumValueNaming", nameof(EnumValueNamingOption.CSharp) },
                { "build_property.GraphQlClientGenerator_OutputType", outputType.ToString() }
            };

        if (useFileScopedNamespaces)
            configurationOptions.Add("build_property.GraphQlClientGenerator_FileScopedNamespaces", "true");

        return configurationOptions;
    }

    private SourceText GenerateSource(Dictionary<string, string> options, AdditionalText additionalFile, NullableContextOptions nullableContextOptions = NullableContextOptions.Disable)
    {
        var result = RunGenerator(options, additionalFile, nullableContextOptions);
        result.GeneratedSources.Length.ShouldBe(1);
        return result.GeneratedSources[0].SourceText;
    }

    private GeneratorRunResult RunGenerator(Dictionary<string, string> options, AdditionalText additionalFile, NullableContextOptions nullableContextOptions)
    {
        var compilerAnalyzerConfigOptionsProvider = new CompilerAnalyzerConfigOptionsProvider(new CompilerAnalyzerConfigOptions(options));

        var compilation = CompilationHelper.CreateCompilation(null, "SourceGenerator.TestProject", nullableContextOptions);

        var additionalFiles = new List<AdditionalText> { _fileGraphQlSchema };

        if (additionalFile is not null)
            additionalFiles.Add(additionalFile);

        var sourceGenerator = new GraphQlClientSourceGenerator().AsSourceGenerator();
        var driver =
            CSharpGeneratorDriver.Create([sourceGenerator], parseOptions: new(documentationMode: DocumentationMode.Diagnose), driverOptions: new(default, trackIncrementalGeneratorSteps: true))
                .WithUpdatedAnalyzerConfigOptions(compilerAnalyzerConfigOptionsProvider)
                .AddAdditionalTexts([.. additionalFiles]);

        var result = driver.RunGenerators(compilation).RunGenerators(compilation.Clone()).GetRunResult().Results.ShouldHaveSingleItem();
        result.TrackedOutputSteps.Values.SelectMany(s => s).SelectMany(s => s.Outputs).ShouldAllBe(o => o.Reason == IncrementalStepRunReason.Cached);
        compilation.AddSyntaxTrees(result.GeneratedSources.Select(s => s.SyntaxTree)).GetDiagnostics().Where(d => d.Severity >= DiagnosticSeverity.Warning).ShouldBeEmpty();
        return result;
    }

    private class AdditionalFile(string path) : AdditionalText
    {
        public override SourceText GetText(CancellationToken cancellationToken = default) =>
            SourceText.From(File.ReadAllText(Path), Encoding.UTF8);

        public override string Path { get; } = path;
    }

    private class CompilerAnalyzerConfigOptionsProvider(AnalyzerConfigOptions globalOptions) : AnalyzerConfigOptionsProvider
    {
        private static readonly CompilerAnalyzerConfigOptions DummyOptions = new([]);

        public override AnalyzerConfigOptions GlobalOptions { get; } = globalOptions;

        public override AnalyzerConfigOptions GetOptions(SyntaxTree tree) => DummyOptions;

        public override AnalyzerConfigOptions GetOptions(AdditionalText textFile) => DummyOptions;
    }

    private class CompilerAnalyzerConfigOptions(Dictionary<string, string> options) : AnalyzerConfigOptions
    {
        public override bool TryGetValue(string key, out string value) => options.TryGetValue(key, out value);
    }
}