using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace GraphQlClientGenerator.Test;

public class GraphQlGeneratorTest(ITestOutputHelper outputHelper)
{
    private static readonly GraphQlSchema TestSchema = DeserializeTestSchema("TestSchema");

    private static GraphQlSchema DeserializeTestSchema(string resourceName) =>
        GraphQlHttpUtilities.DeserializeGraphQlSchema(GetTestResource($"TestSchemas.{resourceName}"));

    private static TestSingleFileGenerationContext CreateGenerationContext(
        StringBuilder builder,
        GraphQlSchema schema,
        GeneratedObjectType objectTypes = GeneratedObjectType.All,
        Action<string> logMessage = null) =>
        new(schema, new StringWriter(builder), objectTypes) { LogMessage = logMessage };

    private static readonly IReadOnlyList<int> ExpectedFileSizes = [
        423, 452, 1376, 1156, 955, 4268, 496, 546, 2864, 1919, 432, 534, 1150, 2208, 1756, 901, 471, 1588, 475, 1415, 769, 468, 1446, 4129, 940, 739, 3680, 4960, 455, 1393, 543, 2207, 591, 2391, 1202, 6984, 424,
        1227, 548, 653, 2815, 2564, 466, 1470, 438, 1289, 553, 6174, 571, 2227, 1934, 898, 7970, 856, 1995, 470, 1496, 4745, 17332, 842, 1603, 604, 2689, 9978, 949, 5251, 1078, 529, 3309, 7221, 411, 1413, 520, 478,
        1526, 1978, 552, 2263, 508, 1803, 598, 2596, 744, 548, 2009, 558, 2180, 3632, 732, 3875, 565, 2175, 653, 514, 1837, 2946, 1049, 772, 3994, 5735, 875, 4517, 497, 1770, 400, 1357, 641, 728, 3556, 2890, 427,
        1179, 625, 566, 536, 1990, 525, 1853, 2304, 536, 2231, 816, 830, 4454, 915, 507, 1826, 849, 4570, 561, 2093, 478, 1469, 466, 2671, 5086, 563, 2219, 535, 1962, 538, 1207, 3629, 1962];

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MultipleFileGeneration(bool fileScopedNamespaces)
    {
        var configuration =
            new GraphQlGeneratorConfiguration
            {
                TargetNamespace = "GraphQlGeneratorTest",
                CodeDocumentationType = CodeDocumentationType.XmlSummary | CodeDocumentationType.DescriptionAttribute,
                CSharpVersion = CSharpVersion.CSharp6,
                FileScopedNamespaces = fileScopedNamespaces
            };

        var directoryInfo = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "GraphQlGeneratorTest"));
        outputHelper.WriteLine($"Temp path: {directoryInfo.FullName}");

        try
        {
            var context =
                new MultipleFileGenerationContext(
                    DeserializeTestSchema("TestSchema2"),
                    new FileSystemEmitter(directoryInfo.FullName),
                    "GraphQlGeneratorTest.csproj")
                {
                    LogMessage = outputHelper.WriteLine
                };

            var generator = new GraphQlGenerator(configuration);
            generator.Generate(context);

            var files = directoryInfo.GetFiles().OrderBy(f => f.Name).ToArray();
            var fileNames = files.Select(f => f.Name);
            fileNames.ShouldBe(
            [
                "About.cs",
                "AboutItem.cs",
                "AboutItemQueryBuilder.cs",
                "AboutQueryBuilder.cs",
                "Address.cs",
                "AddressQueryBuilder.cs",
                "AppState.cs",
                "AppStateFronScreen.cs",
                "AppStateFronScreenMutation.cs",
                "AppStateFronScreenQueryBuilder.cs",
                "AppStateJourney.cs",
                "AppStateJourneyMutation.cs",
                "AppStateJourneyQueryBuilder.cs",
                "AppStateMutation.cs",
                "AppStateQueryBuilder.cs",
                "Avatar.cs",
                "AwayMode.cs",
                "AwayModeQueryBuilder.cs",
                "AwayModeSettings.cs",
                "AwayModeSettingsQueryBuilder.cs",
                "BaseClasses.cs",
                "Comparison.cs",
                "ComparisonData.cs",
                "ComparisonDataQueryBuilder.cs",
                "ComparisonQueryBuilder.cs",
                "Consumption.cs",
                "ConsumptionMonth.cs",
                "ConsumptionMonthQueryBuilder.cs",
                "ConsumptionQueryBuilder.cs",
                "CreditCard.cs",
                "CreditCardQueryBuilder.cs",
                "DayNightSchedule.cs",
                "DayNightScheduleQueryBuilder.cs",
                "DayNightScheduleSettings.cs",
                "DayNightScheduleSettingsQueryBuilder.cs",
                "Disaggregation.cs",
                "DisaggregationQueryBuilder.cs",
                "EnergyDeal.cs",
                "EnergyDealQueryBuilder.cs",
                "Feed.cs",
                "FeedItem.cs",
                "FeedItemQueryBuilder.cs",
                "FeedQueryBuilder.cs",
                "GqlMutationError.cs",
                "GqlMutationErrorQueryBuilder.cs",
                "GqlMutationGeneralResponse.cs",
                "GqlMutationGeneralResponseQueryBuilder.cs",
                "GraphQlGeneratorTest.csproj",
                "GraphQlTypes.cs",
                "Greeting.cs",
                "GreetingQueryBuilder.cs",
                "Home.cs",
                "HomeMutation.cs",
                "HomeMutationQueryBuilder.cs",
                "HomeProfileQuestion.cs",
                "HomeProfileQuestionAnswer.cs",
                "HomeProfileQuestionInput.cs",
                "HomeProfileQuestionInputQueryBuilder.cs",
                "HomeProfileQuestionQueryBuilder.cs",
                "HomeQueryBuilder.cs",
                "IncludeDirective.cs",
                "Invoice.cs",
                "InvoicePayment.cs",
                "InvoicePaymentQueryBuilder.cs",
                "InvoiceQueryBuilder.cs",
                "InvoiceSection.cs",
                "InvoiceSectionQueryBuilder.cs",
                "Me.cs",
                "MeMutation.cs",
                "MeMutationQueryBuilder.cs",
                "MeQueryBuilder.cs",
                "Mutation.cs",
                "MutationQueryBuilder.cs",
                "PairableDevice.cs",
                "PairableDeviceOAuth.cs",
                "PairableDeviceOAuthQueryBuilder.cs",
                "PairableDeviceQueryBuilder.cs",
                "PairDeviceResult.cs",
                "PairDeviceResultQueryBuilder.cs",
                "PaymentMethod.cs",
                "PaymentMethodQueryBuilder.cs",
                "PreLiveComparison.cs",
                "PreLiveComparisonQueryBuilder.cs",
                "PriceRating.cs",
                "PriceRatingColorOffset.cs",
                "PriceRatingColorOffsetQueryBuilder.cs",
                "PriceRatingEntry.cs",
                "PriceRatingEntryQueryBuilder.cs",
                "PriceRatingQueryBuilder.cs",
                "PriceRatingRoot.cs",
                "PriceRatingRootQueryBuilder.cs",
                "ProcessStep.cs",
                "ProcessStepQueryBuilder.cs",
                "Producer.cs",
                "ProducerBullet.cs",
                "ProducerBulletQueryBuilder.cs",
                "ProducerQueryBuilder.cs",
                "Production.cs",
                "ProductionMonth.cs",
                "ProductionMonthQueryBuilder.cs",
                "ProductionQueryBuilder.cs",
                "ProductionValue.cs",
                "ProductionValueQueryBuilder.cs",
                "PushNotification.cs",
                "PushNotificationQueryBuilder.cs",
                "Query.cs",
                "QueryQueryBuilder.cs",
                "Report.cs",
                "ReportCell.cs",
                "ReportCellQueryBuilder.cs",
                "ReportQueryBuilder.cs",
                "ReportRoot.cs",
                "ReportRootQueryBuilder.cs",
                "Resolution.cs",
                "Sensor.cs",
                "SensorHistory.cs",
                "SensorHistoryQueryBuilder.cs",
                "SensorHistoryValue.cs",
                "SensorHistoryValueQueryBuilder.cs",
                "SensorQueryBuilder.cs",
                "SignupStatus.cs",
                "SignupStatusQueryBuilder.cs",
                "SkipDirective.cs",
                "Subscription.cs",
                "SubscriptionQueryBuilder.cs",
                "Thermostat.cs",
                "ThermostatCapability.cs",
                "ThermostatCapabilityQueryBuilder.cs",
                "ThermostatMeasurement.cs",
                "ThermostatMeasurementQueryBuilder.cs",
                "ThermostatMeasurements.cs",
                "ThermostatMeasurementsQueryBuilder.cs",
                "ThermostatMode.cs",
                "ThermostatModeQueryBuilder.cs",
                "ThermostatMutation.cs",
                "ThermostatMutationQueryBuilder.cs",
                "ThermostatQueryBuilder.cs",
                "ThermostatState.cs",
                "ThermostatStateQueryBuilder.cs",
                "Wallet.cs",
                "WalletQueryBuilder.cs",
                "Weather.cs",
                "WeatherEntry.cs",
                "WeatherEntryQueryBuilder.cs",
                "WeatherQueryBuilder.cs"
            ]);

            var fileSizes =
                files
                    .Where(f => f.Name != "BaseClasses.cs")
                    .Select(f => File.ReadAllText(f.FullName).ReplaceLineEndings(Environment.NewLine).Length);

            var resourceSuffix = String.Empty;
            if (fileScopedNamespaces)
                resourceSuffix = ".FileScoped";
            else
                fileSizes.ShouldBe(ExpectedFileSizes);

            var expectedOutput = GetTestResource($"ExpectedMultipleFilesContext.Avatar{resourceSuffix}");
            File.ReadAllText(Path.Combine(directoryInfo.FullName, "Avatar.cs")).ShouldBe(expectedOutput);
            expectedOutput = GetTestResource($"ExpectedMultipleFilesContext.Home{resourceSuffix}");
            File.ReadAllText(Path.Combine(directoryInfo.FullName, "Home.cs")).ShouldBe(expectedOutput);
            expectedOutput = GetTestResource($"ExpectedMultipleFilesContext.IncludeDirective{resourceSuffix}");
            File.ReadAllText(Path.Combine(directoryInfo.FullName, "IncludeDirective.cs")).ShouldBe(expectedOutput);
            expectedOutput = GetTestResource($"ExpectedMultipleFilesContext.MutationQueryBuilder{resourceSuffix}");
            File.ReadAllText(Path.Combine(directoryInfo.FullName, "MutationQueryBuilder.cs")).ShouldBe(expectedOutput);
        }
        finally
        {
            Directory.Delete(directoryInfo.FullName, true);
        }
    }

    [Fact]
    public Task GenerateFullClientCSharpFile()
    {
        var configuration =
            new GraphQlGeneratorConfiguration
            {
                TargetNamespace = "GraphQlGenerator.Test",
                CodeDocumentationType = CodeDocumentationType.XmlSummary | CodeDocumentationType.DescriptionAttribute
            };

        var generator = new GraphQlGenerator(configuration);
        var generatedSourceCode = generator.GenerateFullClientCSharpFile(TestSchema);

        var syntaxTree = CSharpSyntaxTree.ParseText(generatedSourceCode, new CSharpParseOptions(LanguageVersion.CSharp7_3), cancellationToken: TestContext.Current.CancellationToken);
        var compilation = CSharpCompilation.Create("CompatibleTestAssembly", [syntaxTree], CompilationHelper.References, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        compilation.GetDiagnostics(TestContext.Current.CancellationToken).Where(d => d.Severity == DiagnosticSeverity.Error).ShouldBeEmpty();

        return Verify(generatedSourceCode);
    }

    [Fact]
    public Task GenerateQueryBuilder()
    {
        var configuration = new GraphQlGeneratorConfiguration();
        configuration.CustomClassNameMapping.Add("AwayMode", "VacationMode");

        var stringBuilder = new StringBuilder();
        new GraphQlGenerator(configuration).Generate(CreateGenerationContext(stringBuilder, TestSchema, GeneratedObjectType.BaseClasses | GeneratedObjectType.QueryBuilders));

        var generatedSourceCode = StripBaseClasses(stringBuilder.ToString());
        return Verify(generatedSourceCode);
    }

    [Fact]
    public Task GenerateDataClasses()
    {
        var configuration = new GraphQlGeneratorConfiguration();
        configuration.CustomClassNameMapping.Add("AwayMode", "VacationMode");

        var stringBuilder = new StringBuilder();
        new GraphQlGenerator(configuration).Generate(CreateGenerationContext(stringBuilder, TestSchema, GeneratedObjectType.DataClasses));
        var generatedSourceCode = stringBuilder.ToString();
        return Verify(generatedSourceCode);
    }

    [Theory]
    [InlineData(CSharpVersion.Compatible)]
    [InlineData(CSharpVersion.CSharp12)]
    [InlineData(CSharpVersion.CSharp14)]
    public Task GenerateDataClassesWithTypeConfiguration(CSharpVersion csharpVersion)
    {
        var configuration =
            new GraphQlGeneratorConfiguration
            {
                IntegerTypeMapping = IntegerTypeMapping.Int64,
                FloatTypeMapping = FloatTypeMapping.Double,
                BooleanTypeMapping = BooleanTypeMapping.Custom,
                IdTypeMapping = IdTypeMapping.String,
                GeneratePartialClasses = false,
                PropertyGeneration = PropertyGenerationOption.BackingField,
                CSharpVersion = csharpVersion,
                ScalarFieldTypeMappingProvider = new TestCustomBooleanTypeMappingProvider()
            };

        var stringBuilder = new StringBuilder();
        new GraphQlGenerator(configuration).Generate(CreateGenerationContext(stringBuilder, TestSchema, GeneratedObjectType.DataClasses));
        var generatedSourceCode = stringBuilder.ToString();
        return Verify(generatedSourceCode).UseParameters(csharpVersion);
    }

    private class TestCustomBooleanTypeMappingProvider : IScalarFieldTypeMappingProvider
    {
        public ScalarFieldTypeDescription GetCustomScalarFieldType(ScalarFieldTypeProviderContext context) =>
            context.FieldType.Name == "Boolean"
                ? new ScalarFieldTypeDescription { NetTypeName = "bool" }
                : DefaultScalarFieldTypeMappingProvider.Instance.GetCustomScalarFieldType(context);
    }

    [Fact]
    public Task GenerateFormatMasks()
    {
        var configuration =
            new GraphQlGeneratorConfiguration
            {
                IdTypeMapping = IdTypeMapping.Custom,
                ScalarFieldTypeMappingProvider = TestFormatMaskScalarFieldTypeMappingProvider.Instance
            };

        var stringBuilder = new StringBuilder();
        var generator = new GraphQlGenerator(configuration);
        var schema = DeserializeTestSchema("TestSchema3");
        generator.Generate(CreateGenerationContext(stringBuilder, schema));

        var generatedSourceCode = StripBaseClasses(stringBuilder.ToString());
        return Verify(generatedSourceCode);
    }

    private class TestFormatMaskScalarFieldTypeMappingProvider : IScalarFieldTypeMappingProvider
    {
        public static readonly TestFormatMaskScalarFieldTypeMappingProvider Instance = new();

        public ScalarFieldTypeDescription GetCustomScalarFieldType(ScalarFieldTypeProviderContext context)
        {
            var unwrappedType = context.FieldType.UnwrapIfNonNull();
            if (unwrappedType.Name == "ID")
                return new ScalarFieldTypeDescription { NetTypeName = GenerationContext.GetNullableNetTypeName(context, nameof(Guid), false), FormatMask = "N" };

            if (context.FieldName is "before" or "after" or "time" || unwrappedType.Name == "DateTimeOffset")
                return new ScalarFieldTypeDescription
                {
                    NetTypeName = GenerationContext.GetNullableNetTypeName(context, nameof(DateTimeOffset), false),
                    FormatMask = "yyyy-MM-dd\"T\"HH\\:mm"
                };

            return DefaultScalarFieldTypeMappingProvider.Instance.GetCustomScalarFieldType(context);
        }
    }

    [Fact]
    public async Task NewCSharpSyntaxWithClassPrefixAndSuffix()
    {
        var configuration =
            new GraphQlGeneratorConfiguration
            {
                CSharpVersion = CSharpVersion.CSharp6,
                ClassPrefix = "Test",
                ClassSuffix = "V1",
                MemberAccessibility = MemberAccessibility.Internal
            };

        var schema = DeserializeTestSchema("TestSchema2");

        var stringBuilder = new StringBuilder();
        var generator = new GraphQlGenerator(configuration);
        generator.Generate(CreateGenerationContext(stringBuilder, schema));

        var generatedSourceCode = StripBaseClasses(stringBuilder.ToString());

        await Verify(generatedSourceCode);

        CompileIntoAssembly(stringBuilder.ToString(), "GraphQLTestAssembly").ShouldNotBeNull();

        Type.GetType("GraphQLTestAssembly.GraphQlQueryBuilder, GraphQLTestAssembly").ShouldNotBeNull();
    }

    [Fact]
    public Task WithNullableReferencesAndPropertyNullabilityBySchema()
    {
        var configuration =
            new GraphQlGeneratorConfiguration
            {
                CSharpVersion = CSharpVersion.CSharp6,
                EnableNullableReferences = true,
                DataClassMemberNullability = DataClassMemberNullability.DefinedBySchema
            };

        var schema = DeserializeTestSchema("TestSchema2");

        var stringBuilder = new StringBuilder();
        var generator = new GraphQlGenerator(configuration);
        generator.Generate(CreateGenerationContext(stringBuilder, schema));

        var generatedSourceCode = StripBaseClasses(stringBuilder.ToString());
        return Verify(generatedSourceCode);
    }

    [Fact]
    public Task WithUnions()
    {
        var configuration =
            new GraphQlGeneratorConfiguration
            {
                CSharpVersion = CSharpVersion.CSharp6,
                EnableNullableReferences = true,
                JsonPropertyGeneration = JsonPropertyGenerationOption.UseDefaultAlias,
                EnumValueNaming = EnumValueNamingOption.Original,
                ScalarFieldTypeMappingProvider = TestFormatMaskScalarFieldTypeMappingProvider.Instance
            };

        var schema = DeserializeTestSchema("TestSchemaWithUnions");

        var stringBuilder = new StringBuilder();
        var generator = new GraphQlGenerator(configuration);
        var logMessages = new List<string>();
        var generationContext = CreateGenerationContext(stringBuilder, schema, logMessage: logMessages.Add);

        generator.Generate(generationContext);

        logMessages.Count.ShouldBe(2);
        logMessages[0].ShouldBe("WARNING: duplicate \"skip\" directive definition");
        logMessages[1].ShouldBe("WARNING: duplicate union \"_UnionType\" possible type \"ConcreteType3\"");

        var generatedSourceCode = StripBaseClasses(stringBuilder.ToString());
        return Verify(generatedSourceCode);
    }

    [Fact]
    public void GeneratedQuery()
    {
        var configuration = new GraphQlGeneratorConfiguration { JsonPropertyGeneration = JsonPropertyGenerationOption.Always };

        var schema = DeserializeTestSchema("TestSchema2");
        var stringBuilder = new StringBuilder();
        var generator = new GraphQlGenerator(configuration);
        generator.Generate(CreateGenerationContext(stringBuilder, schema));

        stringBuilder.AppendLine();
        stringBuilder.AppendLine(
            """
            public class TestQueryBuilder : GraphQlQueryBuilder<TestQueryBuilder>
            {
                private static readonly GraphQlFieldMetadata[] AllFieldMetadata =
                    new []
                    {
                        new GraphQlFieldMetadata { Name = "testField" },
                        new GraphQlFieldMetadata { Name = "objectParameter" }
                    };

                protected override string TypeName { get; } = "Test";

                public override IReadOnlyList<GraphQlFieldMetadata> AllFields { get; } = AllFieldMetadata;

            	public TestQueryBuilder WithTestField(
                    QueryBuilderParameter<short?> valueInt16 = null,
                    QueryBuilderParameter<ushort?> valueUInt16 = null,
                    QueryBuilderParameter<byte?> valueByte = null,
                    QueryBuilderParameter<int?> valueInt32 = null,
                    QueryBuilderParameter<uint?> valueUInt32 = null,
                    QueryBuilderParameter<long?> valueInt64 = null,
                    QueryBuilderParameter<ulong?> valueUInt64 = null,
                    QueryBuilderParameter<float?> valueSingle = null,
                    QueryBuilderParameter<double?> valueDouble = null,
                    QueryBuilderParameter<decimal?> valueDecimal = null,
                    QueryBuilderParameter<DateTime?> valueDateTime = null,
                    QueryBuilderParameter<DateTimeOffset?> valueDateTimeOffset = null,
                    QueryBuilderParameter<Guid?> valueGuid = null,
                    QueryBuilderParameter<string> valueString = null)
            	{
            		var args = new List<QueryBuilderArgumentInfo>();
            		if (valueInt16 != null)
            			args.Add(new QueryBuilderArgumentInfo { ArgumentName = "valueInt16", ArgumentValue = valueInt16 });

            		if (valueUInt16 != null)
            			args.Add(new QueryBuilderArgumentInfo { ArgumentName = "valueUInt16", ArgumentValue = valueUInt16 });

            		if (valueByte != null)
            			args.Add(new QueryBuilderArgumentInfo { ArgumentName = "valueByte", ArgumentValue = valueByte });

            		if (valueInt32 != null)
            			args.Add(new QueryBuilderArgumentInfo { ArgumentName = "valueInt32", ArgumentValue = valueInt32 });

            		if (valueUInt32 != null)
            			args.Add(new QueryBuilderArgumentInfo { ArgumentName = "valueUInt32", ArgumentValue = valueUInt32 });

            		if (valueInt64 != null)
            			args.Add(new QueryBuilderArgumentInfo { ArgumentName = "valueInt64", ArgumentValue = valueInt64 });

            		if (valueUInt64 != null)
            			args.Add(new QueryBuilderArgumentInfo { ArgumentName = "valueUInt64", ArgumentValue = valueUInt64 });

            		if (valueSingle != null)
            			args.Add(new QueryBuilderArgumentInfo { ArgumentName = "valueSingle", ArgumentValue = valueSingle });

            		if (valueDouble != null)
            			args.Add(new QueryBuilderArgumentInfo { ArgumentName = "valueDouble", ArgumentValue = valueDouble });

            		if (valueDecimal != null)
            			args.Add(new QueryBuilderArgumentInfo { ArgumentName = "valueDecimal", ArgumentValue = valueDecimal });

            		if (valueDateTime != null)
            			args.Add(new QueryBuilderArgumentInfo { ArgumentName = "valueDateTime", ArgumentValue = valueDateTime, FormatMask = "yy-MM-dd HH:mmZ" });

            		if (valueDateTimeOffset != null)
            			args.Add(new QueryBuilderArgumentInfo { ArgumentName = "valueDateTimeOffset", ArgumentValue = valueDateTimeOffset });

            		if (valueGuid != null)
            			args.Add(new QueryBuilderArgumentInfo { ArgumentName = "valueGuid", ArgumentValue = valueGuid });

            		if (valueString != null)
            			args.Add(new QueryBuilderArgumentInfo { ArgumentName = "valueString", ArgumentValue = valueString });

            		return WithScalarField("testField", null, null, args);
            	}

                public TestQueryBuilder WithObjectParameterField(QueryBuilderParameter<object> objectParameter = null)
            	{
            		var args = new List<QueryBuilderArgumentInfo>();
            		if (objectParameter != null)
            			args.Add(new QueryBuilderArgumentInfo { ArgumentName = "objectParameter", ArgumentValue = objectParameter });

                    return WithScalarField("objectParameter", "fieldAlias", new GraphQlDirective[] { new IncludeDirective(new GraphQlQueryParameter<bool>("direct", "Boolean", true)), new SkipDirective((QueryBuilderParameter<bool>)false), new SkipDirective(null) }, args);
                }

                public TestQueryBuilder WithTestFragment(MeQueryBuilder queryBuilder) => WithFragment(queryBuilder, null);
            }
            """);

        const string assemblyName = "GeneratedQueryTestAssembly";
        CompileIntoAssembly(stringBuilder.ToString(), assemblyName);

        var builderType = Type.GetType($"{assemblyName}.TestQueryBuilder, {assemblyName}").ShouldNotBeNull();

        var builderInstance = Activator.CreateInstance(builderType);
        builderType
            .GetMethod("WithTestField", BindingFlags.Instance | BindingFlags.Public)
            .ShouldNotBeNull()
            .Invoke(
                builderInstance,
                new object[]
                {
                    (short)1,
                    (ushort)2,
                    (byte)3,
                    4,
                    (uint)5,
                    6L,
                    (ulong)7,
                    8.123f,
                    9.456d,
                    10.789m,
                    new DateTime(2019, 6, 30, 0, 27, 47, DateTimeKind.Utc).AddTicks(1234567),
                    new DateTimeOffset(2019, 6, 30, 2, 27, 47, TimeSpan.FromHours(2)).AddTicks(1234567),
                    Guid.Empty,
                    "\"string\" value /\b\f\n\r\t"
                }.Select(p => CreateParameter(assemblyName, p)).ToArray());

        builderType
            .GetMethod("WithObjectParameterField", BindingFlags.Instance | BindingFlags.Public)
            .ShouldNotBeNull()
            .Invoke(
                builderInstance,
                new object[]
                {
                    new []
                    {
                        JsonConvert.DeserializeObject("""{ "rootProperty1": "root value 1", "rootProperty2": 123.456, "rootProperty3": true, "rootProperty4": null, "rootProperty5": { "nestedProperty1": 987, "nestedProperty2": "a \"quoted\" value\\t\\r\\n" } }"""),
                        JsonConvert.DeserializeObject("""[{ "rootProperty1": "root value 2" }, { "rootProperty1": false }]"""),
                        CreateParameter(assemblyName, "Test Value", "stringParameter", "String"),
                        (sbyte)-8,
                        (Half)1.5
                    }
                }.Select(p => CreateParameter(assemblyName, p)).ToArray());

        var query = BuildQuery(builderInstance);
        query.ShouldBe("{testField(valueInt16:1,valueUInt16:2,valueByte:3,valueInt32:4,valueUInt32:5,valueInt64:6,valueUInt64:7,valueSingle:8.123,valueDouble:9.456,valueDecimal:10.789,valueDateTime:\"19-06-30 00:27Z\",valueDateTimeOffset:\"2019-06-30T02:27:47.1234567+02:00\",valueGuid:\"00000000-0000-0000-0000-000000000000\",valueString:\"\\\"string\\\" value \\/\\b\\f\\n\\r\\t\"),fieldAlias:objectParameter(objectParameter:[{rootProperty1:\"root value 1\",rootProperty2:123.456,rootProperty3:true,rootProperty4:null,rootProperty5:{nestedProperty1:987,nestedProperty2:\"a \\\"quoted\\\" value\\\\t\\\\r\\\\n\"}},[{rootProperty1:\"root value 2\"},{rootProperty1:false}],$stringParameter,-8,1.5])@include(if:$direct)@skip(if:false)@skip}");

        query = BuildQuery(builderInstance, "Indented");
        query.ShouldBe($"{{{Environment.NewLine}  testField(valueInt16: 1, valueUInt16: 2, valueByte: 3, valueInt32: 4, valueUInt32: 5, valueInt64: 6, valueUInt64: 7, valueSingle: 8.123, valueDouble: 9.456, valueDecimal: 10.789, valueDateTime: \"19-06-30 00:27Z\", valueDateTimeOffset: \"2019-06-30T02:27:47.1234567+02:00\", valueGuid: \"00000000-0000-0000-0000-000000000000\", valueString: \"\\\"string\\\" value \\/\\b\\f\\n\\r\\t\"){Environment.NewLine}  fieldAlias: objectParameter(objectParameter: [{Environment.NewLine}    {{{Environment.NewLine}      rootProperty1: \"root value 1\",{Environment.NewLine}      rootProperty2: 123.456,{Environment.NewLine}      rootProperty3: true,{Environment.NewLine}      rootProperty4: null,{Environment.NewLine}      rootProperty5: {{{Environment.NewLine}        nestedProperty1: 987,{Environment.NewLine}        nestedProperty2: \"a \\\"quoted\\\" value\\\\t\\\\r\\\\n\"}}}},{Environment.NewLine}    [{Environment.NewLine}    {{{Environment.NewLine}      rootProperty1: \"root value 2\"}},{Environment.NewLine}    {{{Environment.NewLine}      rootProperty1: false}}],{Environment.NewLine}    $stringParameter,{Environment.NewLine}    -8,{Environment.NewLine}    1.5]) @include(if: $direct) @skip(if: false) @skip{Environment.NewLine}}}");

        var rootQueryBuilderType = Type.GetType($"{assemblyName}.QueryQueryBuilder, {assemblyName}");
        rootQueryBuilderType.ShouldNotBeNull();
        var rootQueryBuilderInstance = rootQueryBuilderType.GetConstructor([typeof(string)]).ShouldNotBeNull().Invoke(new object[1]);
        WithAllFields(rootQueryBuilderInstance);
        BuildQuery(rootQueryBuilderInstance);

        builderType.GetMethod("ExceptField").ShouldNotBeNull().Invoke(builderInstance, ["objectParameter", "fieldAlias"]);
        BuildQuery(builderInstance).ShouldNotContain("fieldAlias");

        builderType
            .GetMethod("Clear", BindingFlags.Instance | BindingFlags.Public)
            .ShouldNotBeNull()
            .Invoke(builderInstance, null);

        var meBuilderType = Type.GetType($"{assemblyName}.MeQueryBuilder, {assemblyName}").ShouldNotBeNull();
        var childFragmentBuilderInstance = Activator.CreateInstance(meBuilderType);
        WithAllFields(childFragmentBuilderInstance, true);

        builderType
            .GetMethod("WithTestFragment", BindingFlags.Instance | BindingFlags.Public)
            .ShouldNotBeNull()
            .Invoke(builderInstance, [childFragmentBuilderInstance]);

        query = BuildQuery(builderInstance);
        query.ShouldBe("{...on Me{id,firstName,lastName,fullName,ssn,email,language,tone,mobile}}");
    }

    private static void WithAllFields(object queryBuilder, bool scalarOnly = false) =>
        queryBuilder
            .GetType()
            .GetMethod(scalarOnly ? "WithAllScalarFields" : "WithAllFields", BindingFlags.Instance | BindingFlags.Public)
            .ShouldNotBeNull()
            .Invoke(queryBuilder, null);

    private static string BuildQuery(object queryBuilder, string formatting = "None")
    {
        var builderType = queryBuilder.GetType();
        var assemblyName = builderType.Assembly.GetName().Name;
        var formattingType = Type.GetType($"{assemblyName}.Formatting, {assemblyName}").ShouldNotBeNull();

        return
            (string)builderType
                .GetMethod("Build", [formattingType, typeof(byte)])
                .ShouldNotBeNull()
                .Invoke(queryBuilder, [Enum.Parse(formattingType, formatting), (byte)2]);
    }

    [Fact]
    public Task GeneratedQueryWithAllFragments()
    {
        var configuration = new GraphQlGeneratorConfiguration { JsonPropertyGeneration = JsonPropertyGenerationOption.Always, IncludeDeprecatedFields = true, CodeDocumentationType = CodeDocumentationType.XmlSummary };

        var schema = DeserializeTestSchema("TestSchemaWithUnions");
        var stringBuilder = new StringBuilder();
        var generator = new GraphQlGenerator(configuration);
        generator.Generate(CreateGenerationContext(stringBuilder, schema));

        const string assemblyName = "GeneratedQueryWithFragmentsTestAssembly";
        CompileIntoAssembly(stringBuilder.ToString(), assemblyName);

        var rootQueryBuilderType = Type.GetType($"{assemblyName}.QueryQueryBuilder, {assemblyName}");
        rootQueryBuilderType.ShouldNotBeNull();
        var rootQueryBuilderInstance = rootQueryBuilderType.GetConstructor([typeof(string)]).ShouldNotBeNull().Invoke(new object[1]);
        WithAllFields(rootQueryBuilderInstance);

        var formattingType = Type.GetType($"{assemblyName}.Formatting, {assemblyName}");
        formattingType.ShouldNotBeNull();

        var query = BuildQuery(rootQueryBuilderInstance);
        query.ShouldBe("query{scalarValue,simpleObject{id,stringValueNullable,stringValue,stringArrayValue,to{id,stringValueNullable,stringValue,stringArrayValue}},objectWithOnlyDeprecatedFields{id},union{__typename,...on ConcreteType1{TypeName,name,concreteType1Field,value,deprecated_field,accessor{value},accessors{value},nestedAccessors{value}},...on ConcreteType2{name,concreteType2Field,value},...on ConcreteType3{name,concreteType3Field,VALUE},...on ConcreteType4{concreteType4Field{__typename,...on ConcreteType1{TypeName,name,concreteType1Field,value,deprecated_field,accessor{value},accessors{value},nestedAccessors{value}},...on ConcreteType2{name,concreteType2Field,value},...on ConcreteType3{name,concreteType3Field,VALUE},...on SimpleObjectType{id,stringValueNullable,stringValue,stringArrayValue},...on TypeWithOnlyDeprecatedFields{id}}},...on SimpleObjectType{id,stringValueNullable,stringValue,stringArrayValue,to{id,stringValueNullable,stringValue,stringArrayValue}},...on TypeWithOnlyDeprecatedFields{id}},underscore_named_field{underscore_named_field_enum,underscore_named_field_enum_collection},nestedLists,_,_collisions,collisions}");

        var interfaceQueryBuilder = Activator.CreateInstance(Type.GetType($"{assemblyName}.BaseTypeQueryBuilder, {assemblyName}").ShouldNotBeNull());
        WithAllFields(interfaceQueryBuilder);
        interfaceQueryBuilder.GetType().GetMethod("Clear").ShouldNotBeNull().Invoke(interfaceQueryBuilder, null);
        BuildQuery(interfaceQueryBuilder).ShouldBe("{__typename}");

        var generatedSourceCode = StripBaseClasses(stringBuilder.ToString());
        return Verify(generatedSourceCode);
    }

    [Fact]
    public Task DeprecatedAttributes()
    {
        var configuration =
            new GraphQlGeneratorConfiguration
            {
                CSharpVersion = CSharpVersion.CSharp6,
                CodeDocumentationType = CodeDocumentationType.XmlSummary | CodeDocumentationType.DescriptionAttribute,
                IncludeDeprecatedFields = true,
                GeneratePartialClasses = false
            };

        var schema = DeserializeTestSchema("TestSchemaWithDeprecatedFields");
        var stringBuilder = new StringBuilder();
        new GraphQlGenerator(configuration).Generate(CreateGenerationContext(stringBuilder, schema, GeneratedObjectType.DataClasses));
        var generatedSourceCode = stringBuilder.ToString();
        return Verify(generatedSourceCode);
    }

    private static object CreateParameter(string sourceAssembly, object value, string name = null, string graphQlType = null, Type netParameterType = null)
    {
        var genericType = netParameterType ?? value.GetType();
        if (genericType.IsValueType)
            genericType = typeof(Nullable<>).MakeGenericType(value.GetType());

        if (value is object[])
            genericType = typeof(object);

        var bindingFlags = BindingFlags.Instance;
        string parameterTypeName;
        object[] constructorArguments;
        if (name is null)
        {
            parameterTypeName = "QueryBuilderParameter";
            bindingFlags |= BindingFlags.NonPublic;
            constructorArguments = [value];
        }
        else
        {
            parameterTypeName = "GraphQlQueryParameter";
            bindingFlags |= BindingFlags.Public;
            constructorArguments = [name, graphQlType, value];
        }


        var parameterType = Type.GetType($"{sourceAssembly}.{parameterTypeName}`1, {sourceAssembly}").ShouldNotBeNull().MakeGenericType(genericType);
        return Activator.CreateInstance(parameterType, bindingFlags, null, constructorArguments, CultureInfo.InvariantCulture);
    }

    private static string GetTestResource(string name)
    {
        using var reader = new StreamReader(typeof(GraphQlGeneratorTest).Assembly.GetManifestResourceStream($"GraphQlClientGenerator.Test.{name}").ShouldNotBeNull());
        return reader.ReadToEnd().ReplaceLineEndings(Environment.NewLine);
    }

    private Assembly CompileIntoAssembly(string sourceCode, string assemblyName)
    {
        var compilation = CompilationHelper.CreateCompilation(sourceCode, assemblyName);
        var assemblyFileName = Path.GetTempFileName();
        var result = compilation.Emit(assemblyFileName);
        var compilationReport = String.Join(Environment.NewLine, result.Diagnostics.Where(l => l.Severity != DiagnosticSeverity.Hidden).Select(l => $"[{l.Severity}] {l}"));
        if (!String.IsNullOrEmpty(compilationReport))
            outputHelper.WriteLine(compilationReport);

        var errorReport = String.Join(Environment.NewLine, result.Diagnostics.Where(l => l.Severity == DiagnosticSeverity.Error).Select(l => $"[{l.Severity}] {l}"));
        errorReport.ShouldBeNullOrEmpty();

        return Assembly.LoadFrom(assemblyFileName);
    }

    [Fact]
    public void GeneratedMutation()
    {
        var schema = DeserializeTestSchema("TestSchema2");
        var stringBuilder = new StringBuilder();
        var generator = new GraphQlGenerator();
        generator.Generate(CreateGenerationContext(stringBuilder, schema));

        stringBuilder.AppendLine();
        stringBuilder.AppendLine(
            """
            public class TestMutationBuilder : GraphQlQueryBuilder<TestMutationBuilder>
            {
                private static readonly GraphQlFieldMetadata[] AllFieldMetadata =
                    new []
                    {
                        new GraphQlFieldMetadata { Name = "testAction" }
                    };

                protected override string TypeName { get; } = "TestMutation";

                public override IReadOnlyList<GraphQlFieldMetadata> AllFields { get; } = AllFieldMetadata;

                public TestMutationBuilder(string operationName = null) : base("mutation", operationName)
                {
                }

                public TestMutationBuilder WithParameter<T>(GraphQlQueryParameter<T> parameter) => WithParameterInternal(parameter);

            	public TestMutationBuilder WithTestAction(QueryBuilderParameter<TestInput> input = null)
            	{
            		var args = new List<QueryBuilderArgumentInfo>();
            		if (input != null)
            			args.Add(new QueryBuilderArgumentInfo { ArgumentName = "objectParameter", ArgumentValue = input });

                    return WithScalarField("testAction", null, null, args);
                }
            }

            public partial class TestInput : IGraphQlInputObject
            {
            	private InputPropertyInfo _inputObject1;
            	private InputPropertyInfo _inputObject2;
                private InputPropertyInfo _testProperty;
                private InputPropertyInfo _testNullValueProperty;
                private InputPropertyInfo _timestampProperty;

            	[JsonConverter(typeof(QueryBuilderParameterConverter<TestInput>))]
            	public QueryBuilderParameter<TestInput> InputObject1
            	{
            		get => (QueryBuilderParameter<TestInput>)_inputObject1.Value;
            		set => _inputObject1 = new InputPropertyInfo { Name = "inputObject1", Value = value };
            	}

            	[JsonConverter(typeof(QueryBuilderParameterConverter<TestInput>))]
            	public QueryBuilderParameter<TestInput> InputObject2
            	{
            		get => (QueryBuilderParameter<TestInput>)_inputObject2.Value;
            		set => _inputObject2 = new InputPropertyInfo { Name = "inputObject2", Value = value };
            	}

                [JsonConverter(typeof(QueryBuilderParameterConverter<string>))]
            	public QueryBuilderParameter<string> TestProperty
            	{
            		get => (QueryBuilderParameter<string>)_testProperty.Value;
            		set => _testProperty = new InputPropertyInfo { Name = "testProperty", Value = value };
            	}

                [JsonConverter(typeof(QueryBuilderParameterConverter<string>))]
            	public QueryBuilderParameter<string> TestNullValueProperty
            	{
            		get => (QueryBuilderParameter<string>)_testNullValueProperty.Value;
            		set => _testNullValueProperty = new InputPropertyInfo { Name = "testNullValueProperty", Value = value };
            	}

                [JsonConverter(typeof(QueryBuilderParameterConverter<DateTimeOffset?>))]
            	public QueryBuilderParameter<DateTimeOffset?> Timestamp
            	{
            		get => (QueryBuilderParameter<DateTimeOffset?>)_timestampProperty.Value;
            		set => _timestampProperty = new InputPropertyInfo { Name = "timestamp", Value = value, FormatMask = "yy-MM-dd HH:mm zzz" };
            	}

            	IEnumerable<InputPropertyInfo> IGraphQlInputObject.GetPropertyValues()
            	{
            		if (_inputObject1.Name != null) yield return _inputObject1;
            		if (_inputObject2.Name != null) yield return _inputObject2;
                    if (_testProperty.Name != null) yield return _testProperty;
                    if (_testNullValueProperty.Name != null) yield return _testNullValueProperty;
                    if (_timestampProperty.Name != null) yield return _timestampProperty;
            	}
            }
            """);

        const string assemblyName = "GeneratedMutationTestAssembly";
        CompileIntoAssembly(stringBuilder.ToString(), assemblyName);

        var builderType = Type.GetType($"{assemblyName}.TestMutationBuilder, {assemblyName}");
        builderType.ShouldNotBeNull();
        var formattingType = Type.GetType($"{assemblyName}.Formatting, {assemblyName}");
        formattingType.ShouldNotBeNull();

        var builderInstance = Activator.CreateInstance(builderType, [null]);

        var inputObjectType = Type.GetType($"{assemblyName}.TestInput, {assemblyName}");
        inputObjectType.ShouldNotBeNull();

        var queryParameter2Value = Activator.CreateInstance(inputObjectType).ShouldNotBeNull();
        var queryParameter1 = CreateParameter(assemblyName, "Test Value", "stringParameter", "String");
        var queryParameter2 = CreateParameter(assemblyName, queryParameter2Value, "objectParameter", "[TestInput!]");
        var testPropertyInfo = inputObjectType.GetProperty("TestProperty").ShouldNotBeNull();
        testPropertyInfo.SetValue(queryParameter2Value, CreateParameter(assemblyName, "Input Object Parameter Value"));
        var timestampPropertyInfo = inputObjectType.GetProperty("Timestamp").ShouldNotBeNull();
        timestampPropertyInfo.SetValue(queryParameter2Value, CreateParameter(assemblyName, new DateTimeOffset(2019, 6, 30, 2, 27, 47, TimeSpan.FromHours(2)).AddTicks(1234567)));

        var inputObject = Activator.CreateInstance(inputObjectType);
        testPropertyInfo.SetValue(inputObject, queryParameter1);
        var queryParameter3 = CreateParameter(assemblyName, new DateTimeOffset(2027, 1, 31, 10, 0, 0, TimeSpan.Zero), "timestampParameter", "DateTimeOffset");
        timestampPropertyInfo.SetValue(inputObject, queryParameter3);
        var nestedObject = Activator.CreateInstance(inputObjectType);
        testPropertyInfo.SetValue(nestedObject, CreateParameter(assemblyName, "Nested Value"));
        inputObjectType.GetProperty("InputObject1").ShouldNotBeNull().SetValue(inputObject, CreateParameter(assemblyName, nestedObject));
        inputObjectType.GetProperty("InputObject2").ShouldNotBeNull().SetValue(inputObject, queryParameter2);
        inputObjectType.GetProperty("TestNullValueProperty").ShouldNotBeNull().SetValue(inputObject, CreateParameter(assemblyName, null, null, "String", typeof(String)));

        builderType
            .GetMethod("WithTestAction", BindingFlags.Instance | BindingFlags.Public)
            .ShouldNotBeNull()
            .Invoke(builderInstance, [CreateParameter(assemblyName, inputObject)]);

        var withParameterMethod = builderType.GetMethod("WithParameter", BindingFlags.Instance | BindingFlags.Public).ShouldNotBeNull();
        withParameterMethod.MakeGenericMethod(typeof(String)).Invoke(builderInstance, [queryParameter1]);
        withParameterMethod.MakeGenericMethod(queryParameter2Value.GetType()).Invoke(builderInstance, [queryParameter2]);
        withParameterMethod.MakeGenericMethod(typeof(DateTimeOffset?)).Invoke(builderInstance, [queryParameter3]);

        var mutation = BuildQuery(builderInstance);

        mutation.ShouldBe("""mutation($stringParameter:String="Test Value",$objectParameter:[TestInput!]={testProperty:"Input Object Parameter Value",timestamp:"19-06-30 02:27 +02:00"},$timestampParameter:DateTimeOffset="27-01-31 10:00 +00:00"){testAction(objectParameter:{inputObject1:{testProperty:"Nested Value"},inputObject2:$objectParameter,testProperty:$stringParameter,testNullValueProperty:null,timestamp:$timestampParameter})}""");

        var otherBuilderInstance = Activator.CreateInstance(builderType, [null]);
        withParameterMethod.MakeGenericMethod(typeof(DateTimeOffset?)).Invoke(otherBuilderInstance, [queryParameter3]);
        BuildQuery(otherBuilderInstance).ShouldBe("""mutation($timestampParameter:DateTimeOffset="2027-01-31T10:00:00.0000000+00:00"){}""");

        queryParameter3.GetType().GetProperty("FormatMask").ShouldNotBeNull().SetValue(queryParameter3, "yyyy");
        var queryParameter4 = CreateParameter(assemblyName, new DateTimeOffset?[] { DateTimeOffset.UnixEpoch }, "timestampsParameter", "[DateTimeOffset]");
        queryParameter4.GetType().GetProperty("FormatMask").ShouldNotBeNull().SetValue(queryParameter4, "yyyy");
        withParameterMethod.MakeGenericMethod(typeof(DateTimeOffset?[])).Invoke(builderInstance, [queryParameter4]);
        BuildQuery(builderInstance).ShouldContain("""$timestampParameter:DateTimeOffset="2027",$timestampsParameter:[DateTimeOffset]=["1970"]""");

        var queryParameter5 = Activator.CreateInstance(queryParameter4.GetType().GetGenericTypeDefinition().MakeGenericType(typeof(int)), "countParameter", null).ShouldNotBeNull();
        withParameterMethod.MakeGenericMethod(typeof(int)).Invoke(builderInstance, [queryParameter5]);
        BuildQuery(builderInstance).ShouldContain("$countParameter:Int!)");
        queryParameter5.GetType().GetProperty("Value").ShouldNotBeNull().SetValue(queryParameter5, 3);
        BuildQuery(builderInstance).ShouldContain("$countParameter:Int=3)");

        var inputObjectJson = JsonConvert.SerializeObject(inputObject);
        inputObjectJson.ShouldBe("""{"InputObject1":{"InputObject1":null,"InputObject2":null,"TestProperty":"Nested Value","TestNullValueProperty":null,"Timestamp":null},"InputObject2":{"InputObject1":null,"InputObject2":null,"TestProperty":"Input Object Parameter Value","TestNullValueProperty":null,"Timestamp":"2019-06-30T02:27:47.1234567+02:00"},"TestProperty":"Test Value","TestNullValueProperty":null,"Timestamp":"2027-01-31T10:00:00+00:00"}""");

        var deserializedInputObject = JsonConvert.DeserializeObject(inputObjectJson, inputObjectType);
        var testPropertyValue = testPropertyInfo.GetValue(deserializedInputObject).ShouldNotBeNull();
        var converter = testPropertyValue.GetType().GetMethod("op_Implicit", [testPropertyValue.GetType()]).ShouldNotBeNull();
        var testPropertyPlainValue = converter.Invoke(null, [testPropertyValue]);
        testPropertyPlainValue.ShouldBe("Test Value");
        converter.Invoke(null, [null]).ShouldBeNull();
    }

    [Fact]
    public void SystemTextJsonSerialization()
    {
        var configuration = new GraphQlGeneratorConfiguration { JsonPropertyGeneration = JsonPropertyGenerationOption.Always, PropertyGeneration = PropertyGenerationOption.BackingField, IdTypeMapping = IdTypeMapping.String, ScalarFieldTypeMappingProvider = TestFormatMaskScalarFieldTypeMappingProvider.Instance };

        var schema = DeserializeTestSchema("TestSchemaWithUnions");
        var stringBuilder = new StringBuilder();
        new GraphQlGenerator(configuration).Generate(CreateGenerationContext(stringBuilder, schema));

        stringBuilder.AppendLine();
        stringBuilder.AppendLine(
            """
            public class TestQueryBuilder : GraphQlQueryBuilder<TestQueryBuilder>
            {
                private static readonly GraphQlFieldMetadata[] AllFieldMetadata = [new GraphQlFieldMetadata { Name = "testField" }];

                protected override string TypeName => "Test";

                public override IReadOnlyList<GraphQlFieldMetadata> AllFields => AllFieldMetadata;

                public TestQueryBuilder WithTestField(QueryBuilderParameter<object> objectParameter) =>
                    WithScalarField("testField", null, [new CustomDirectiveDirective(DateTimeOffset.UnixEpoch)], new List<QueryBuilderArgumentInfo> { new QueryBuilderArgumentInfo { ArgumentName = "objectParameter", ArgumentValue = objectParameter } });
            }

            public class TestResponse : GraphQlResponse<Query>;

            public class DerivedType : ConcreteType1;

            public static class TestOperations
            {
                public static string BuildMutation()
                {
                    var time = new GraphQlQueryParameter<DateTimeOffset?>("time", "DateTimeOffset", DateTimeOffset.UnixEpoch);
                    var times = new GraphQlQueryParameter<ICollection<DateTimeOffset?>>("times", "[DateTimeOffset]", [DateTimeOffset.UnixEpoch]);
                    var dynamic = new GraphQlQueryParameter<object>("dynamic");
                    var text = new GraphQlQueryParameter<string>("text");

                    var builder =
                        new MutationQueryBuilder("test")
                            .WithParameter(time)
                            .WithParameter(times)
                            .WithParameter(dynamic)
                            .WithParameter(text)
                            .WithCreateMessage(new collision_dataQueryBuilder().WithId(customDirective: new CustomDirectiveDirective(time)))
                            .WithCreateMessage(new collision_dataQueryBuilder().WithId(), inputMessage: new TextValueInput { TextValue = text }, alias: "other")
                            .WithPassDynamic(new[] { new Collision4 { CollisionRecord = times } })
                            .WithPassDynamic(UnderscoreNamedEnum.AnEnumValue1, "enum")
                            .WithPassDynamic(new Uri("https://localhost"), "uri")
                            .WithPassDynamic(dynamic, "variable");

                    return $"{builder.Build()}\n{builder.Build(Formatting.Indented)}";
                }

                public static string BuildQuery()
                {
                    var text = new GraphQlQueryParameter<string>("text");
                    var id = new GraphQlQueryParameter<string>("id", defaultValue: "1");
                    var flag = new GraphQlQueryParameter<bool?>("flag", "Boolean!", true);
                    var number = new GraphQlQueryParameter<global::System.Numerics.BigInteger?>("number", null, isNullable: false);

                    return
                        new QueryQueryBuilder()
                            .WithParameter(text)
                            .WithParameter(id)
                            .WithParameter(flag)
                            .WithParameter(number)
                            .WithUnion(new UnionTypeQueryBuilder().WithConcreteType3Fragment(new ConcreteType3QueryBuilder().WithFunction(text)))
                            .WithInterface(new NamedTypeQueryBuilder().WithName(), id)
                            .Withcollisions(alias: number, skip: flag)
                            .Build();
                }
            }
            """);

        const string assemblyName = "SystemTextJsonTestAssembly.System";
        CompileIntoAssembly(stringBuilder.ToString(), assemblyName);

        var queryType = Type.GetType($"{assemblyName}.Query, {assemblyName}").ShouldNotBeNull();

        var serializerOptions =
            new System.Text.Json.JsonSerializerOptions
            {
                DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
            };

        const string responseJson =
            """
            {
              "union": [
                { "__typename": "ConcreteType1", "name": "name 1", "concreteType1Field": "value 1", "accessor": { "value": "accessor value" } },
                { "__typename": "ConcreteType2", "name": "name 2", "concreteType2Field": "value 2" },
                { "__typename": "ConcreteType3", "name": "name 3", "concreteType3Field": "value 3" },
                { "__typename": "TypeWithOnlyDeprecatedFields" }
              ],
              "interface": { "__typename": "ConcreteType2", "name": "interface name" },
              "interfaces": [ { "__typename": "ConcreteType3", "name": "name 4" } ],
              "underscore_named_field": { "underscore_named_field_enum": "AN_ENUM_VALUE_2", "underscore_named_field_enum_collection": [ "an_enum_value_1", "an_enum_value_2" ] }
            }
            """;

        const string errorsJson = """[{"message":"test error","locations":[{"line":1,"column":2}]}]""";
        var responseType = Type.GetType($"{assemblyName}.TestResponse, {assemblyName}").ShouldNotBeNull();
        var response = System.Text.Json.JsonSerializer.Deserialize($$"""{"data":{{responseJson}},"errors":{{errorsJson}}}""", responseType, serializerOptions).ShouldNotBeNull();
        System.Text.Json.JsonSerializer.Serialize(GetPropertyValue(response, "Errors"), serializerOptions).ShouldBe(errorsJson);

        var query = GetPropertyValue(response, "Data").ShouldNotBeNull();

        var unionItems = ((IEnumerable)GetPropertyValue(query, "Union")).ShouldNotBeNull().Cast<object>().ToArray();
        unionItems.Length.ShouldBe(4);
        unionItems[0].GetType().FullName.ShouldBe($"{assemblyName}.ConcreteType1");
        GetPropertyValue(unionItems[0], "Name").ShouldBe("name 1");
        GetPropertyValue(unionItems[0], "ConcreteType1Field").ShouldBe("value 1");
        var accessor = GetPropertyValue(unionItems[0], "Accessor").ShouldNotBeNull();
        GetPropertyValue(accessor, "Value").ShouldBe("accessor value");
        unionItems[1].GetType().FullName.ShouldBe($"{assemblyName}.ConcreteType2");
        GetPropertyValue(unionItems[1], "ConcreteType2Field").ShouldBe("value 2");
        unionItems[2].GetType().FullName.ShouldBe($"{assemblyName}.ConcreteType3");
        GetPropertyValue(unionItems[2], "ConcreteType3Field").ShouldBe("value 3");
        unionItems[3].GetType().FullName.ShouldBe($"{assemblyName}.TypeWithOnlyDeprecatedFields");

        var interfaceValue = GetPropertyValue(query, "Interface").ShouldNotBeNull();
        interfaceValue.GetType().FullName.ShouldBe($"{assemblyName}.ConcreteType2");
        GetPropertyValue(interfaceValue, "Name").ShouldBe("interface name");

        var interfaceItems = ((IEnumerable)GetPropertyValue(query, "Interfaces")).ShouldNotBeNull().Cast<object>().ToArray();
        interfaceItems.Length.ShouldBe(1);
        interfaceItems[0].GetType().FullName.ShouldBe($"{assemblyName}.ConcreteType3");

        var underscoreNamedField = GetPropertyValue(query, "UnderscoreNamedField").ShouldNotBeNull();
        GetPropertyValue(underscoreNamedField, "UnderscoreNamedFieldEnum").ToString().ShouldBe("AnEnumValue2");
        ((IEnumerable)GetPropertyValue(underscoreNamedField, "UnderscoreNamedFieldEnumCollection")).Cast<object>().Select(v => v.ToString()).ShouldBe(["AnEnumValue1", "AnEnumValue2"]);

        var serializedQuery = System.Text.Json.JsonSerializer.Serialize(query, queryType, serializerOptions);
        serializedQuery.ShouldBe("""{"union":[{"name":"name 1","concreteType1Field":"value 1","accessor":{"value":"accessor value"}},{"name":"name 2","concreteType2Field":"value 2"},{"name":"name 3","concreteType3Field":"value 3"},{}],"interface":{"name":"interface name"},"interfaces":[{"name":"name 4"}],"underscore_named_field":{"underscore_named_field_enum":"an_enum_value_2","underscore_named_field_enum_collection":["an_enum_value_1","an_enum_value_2"]}}""");

        var inputObjectType = Type.GetType($"{assemblyName}.UnderscoreNamedInput, {assemblyName}").ShouldNotBeNull();
        var enumType = Type.GetType($"{assemblyName}.UnderscoreNamedEnum, {assemblyName}").ShouldNotBeNull();
        var inputObject = Activator.CreateInstance(inputObjectType);
        inputObjectType.GetProperty("UnderscoreNamedFieldEnum").ShouldNotBeNull().SetValue(inputObject, CreateParameter(assemblyName, Enum.Parse(enumType, "AnEnumValue1")));
        var enumCollection = Array.CreateInstance(enumType, 2);
        enumCollection.SetValue(Enum.Parse(enumType, "AnEnumValue1"), 0);
        enumCollection.SetValue(Enum.Parse(enumType, "AnEnumValue2"), 1);
        inputObjectType.GetProperty("UnderscoreNamedFieldEnumCollection").ShouldNotBeNull()
            .SetValue(inputObject, CreateParameter(assemblyName, enumCollection, netParameterType: typeof(ICollection<>).MakeGenericType(enumType)));

        var inputObjectJson = System.Text.Json.JsonSerializer.Serialize(inputObject, inputObjectType);
        inputObjectJson.ShouldBe("""{"underscore_named_field_enum":"an_enum_value_1","underscore_named_field_enum_collection":["an_enum_value_1","an_enum_value_2"]}""");

        var deserializedInputObject = System.Text.Json.JsonSerializer.Deserialize(inputObjectJson, inputObjectType);
        var enumParameterValue = GetPropertyValue(deserializedInputObject, "UnderscoreNamedFieldEnum").ShouldNotBeNull();
        var converter = enumParameterValue.GetType().GetMethod("op_Implicit", [enumParameterValue.GetType()]).ShouldNotBeNull();
        converter.Invoke(null, [enumParameterValue]).ShouldBe(Enum.Parse(enumType, "AnEnumValue1"));

        const string argumentJson = """{ "rootProperty1": "root \"quoted\" value", "rootProperty2": 123.456, "rootProperty3": true, "rootProperty4": null, "rootProperty5": { "nestedProperty": [ { "itemProperty": 987 } ] }, "rootProperty6": [ "item1", 2 ], "rootProperty7": "2027-01-31T10:00:00.123Z" }""";
        const string expectedQuery = """{testField(objectParameter:{rootProperty1:"root \"quoted\" value",rootProperty2:123.456,rootProperty3:true,rootProperty4:null,rootProperty5:{nestedProperty:[{itemProperty:987}]},rootProperty6:["item1",2],rootProperty7:"2027-01-31T10:00:00.123Z"})@custom_directive(directive_parameter:"1970-01-01T00:00")}""";

        var testQueryBuilderType = Type.GetType($"{assemblyName}.TestQueryBuilder, {assemblyName}").ShouldNotBeNull();
        var withTestFieldMethod = testQueryBuilderType.GetMethod("WithTestField", BindingFlags.Instance | BindingFlags.Public).ShouldNotBeNull();
        var clearMethod = testQueryBuilderType.GetMethod("Clear", BindingFlags.Instance | BindingFlags.Public).ShouldNotBeNull();
        var testQueryBuilderInstance = Activator.CreateInstance(testQueryBuilderType);

        using var jsonDocument = System.Text.Json.JsonDocument.Parse(argumentJson);
        var jsonNode = System.Text.Json.Nodes.JsonNode.Parse(argumentJson);
        var dictionary = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(argumentJson);
        var expandoObject = JsonConvert.DeserializeObject<System.Dynamic.ExpandoObject>(argumentJson, new JsonSerializerSettings { DateParseHandling = DateParseHandling.None });
        var anonymousObject = new { rootProperty1 = "root \"quoted\" value", rootProperty2 = 123.456, rootProperty3 = true, rootProperty4 = (object)null, rootProperty5 = new { nestedProperty = new[] { new { itemProperty = 987 } } }, rootProperty6 = new object[] { "item1", 2 }, rootProperty7 = "2027-01-31T10:00:00.123Z" };
        foreach (var argument in new object[] { jsonDocument, jsonNode, new JObject(JObject.Parse(argumentJson)) { ["rootProperty4"] = (string)null }, dictionary, expandoObject, anonymousObject })
        {
            withTestFieldMethod.Invoke(testQueryBuilderInstance, [CreateParameter(assemblyName, argument, netParameterType: typeof(object))]);
            BuildQuery(testQueryBuilderInstance).ShouldBe(expectedQuery, argument.GetType().Name);
            clearMethod.Invoke(testQueryBuilderInstance, null);
        }

        var testOperationsType = Type.GetType($"{assemblyName}.TestOperations, {assemblyName}").ShouldNotBeNull();
        testOperationsType.GetMethod("BuildMutation").ShouldNotBeNull().Invoke(null, null).ShouldBeOfType<string>()
            .ShouldBe(
                """
                mutation test($time:DateTimeOffset="1970-01-01T00:00",$times:[DateTimeOffset]=["1970-01-01T00:00"],$dynamic:Dynamic,$text:String!){createMessage{id@custom_directive(directive_parameter:$time)},other:createMessage(input_message:{text_value:$text}){id},passDynamic(object:[{collisionRecord:$times}]),enum:passDynamic(object:an_enum_value_1),uri:passDynamic(object:"https:\/\/localhost\/"),variable:passDynamic(object:$dynamic)}
                mutation test (
                  $time: DateTimeOffset = "1970-01-01T00:00"
                  $times: [DateTimeOffset] = [
                  "1970-01-01T00:00"]
                  $dynamic: Dynamic
                  $text: String!) {
                  createMessage {
                    id @custom_directive(directive_parameter: $time)
                  }
                  other: createMessage(input_message: {
                      text_value: $text
                    }) {
                    id
                  }
                  passDynamic(object: [
                    {
                      collisionRecord: $times
                    }])
                  enum: passDynamic(object: an_enum_value_1)
                  uri: passDynamic(object: "https:\/\/localhost\/")
                  variable: passDynamic(object: $dynamic)
                }
                """,
                StringCompareShould.IgnoreLineEndings);

        testOperationsType.GetMethod("BuildQuery").ShouldNotBeNull().Invoke(null, null)
            .ShouldBe("""query($text:String!,$id:ID="1",$flag:Boolean!,$number:BigInt!){union{__typename,...on ConcreteType3{function(value:$text)}},interface(parameter:$id){__typename,name},collisions(alias:$number,skip:$flag)}""");
    }

    [Fact]
    public void NewtonsoftJsonDecimalDeserialization()
    {
        var stringBuilder = new StringBuilder();
        new GraphQlGenerator().Generate(CreateGenerationContext(stringBuilder, DeserializeTestSchema("TestSchemaWithUnions")));
        stringBuilder.AppendLine("""[GraphQlObjectType("DecimalType")] public class DecimalType : IUnionType { public decimal Value { get; set; } }""");

        const string assemblyName = "NewtonsoftJsonDecimalTestAssembly";
        var assembly = CompileIntoAssembly(stringBuilder.ToString(), assemblyName);

        var interfaceConverter = (JsonConverter)Activator.CreateInstance(assembly.GetType($"{assemblyName}.GraphQlInterfaceJsonConverter").ShouldNotBeNull());
        var unionType = assembly.GetType($"{assemblyName}.IUnionType");
        var unionValue = JsonConvert.DeserializeObject("""{ "__typename": "DecimalType", "value": 1.23 }""", unionType, interfaceConverter);
        GetPropertyValue(unionValue, "Value").ShouldBe(1.23m);
        unionValue = new JObject { ["__typename"] = "DecimalType", ["value"] = 1.23f }.ToObject(unionType, new JsonSerializer { Converters = { interfaceConverter } });
        GetPropertyValue(unionValue, "Value").ShouldBe(1.23m);

        var query = JsonConvert.DeserializeObject("""{ "union": [ { "__typename": "ConcreteType2", "name": "name 2" } ] }""", assembly.GetType($"{assemblyName}.Query").ShouldNotBeNull());
        GetPropertyValue(((IEnumerable)GetPropertyValue(query, "Union")).Cast<object>().ShouldHaveSingleItem(), "Name").ShouldBe("name 2");

        var parameterConverter = (JsonConverter)Activator.CreateInstance(assembly.GetType($"{assemblyName}.QueryBuilderParameterConverter`1").ShouldNotBeNull().MakeGenericType(typeof(decimal?)));
        var parameterType = assembly.GetType($"{assemblyName}.QueryBuilderParameter`1").ShouldNotBeNull().MakeGenericType(typeof(decimal?));
        var parameter = JsonConvert.DeserializeObject("1.23", parameterType, parameterConverter);
        GetPropertyValue(parameter, "Value").ShouldBe(1.23m);
        parameter = new JValue(1.23f).ToObject(parameterType, new JsonSerializer { Converters = { parameterConverter } });
        GetPropertyValue(parameter, "Value").ShouldBe(1.23m);
    }

    private static object GetPropertyValue(object @object, string propertyName) =>
        @object.GetType().GetProperty(propertyName).ShouldNotBeNull().GetValue(@object);

    [Fact]
    public void QueryParameterReverseMapping()
    {
        var schema = DeserializeTestSchema("TestSchemaWithUnions");
        var stringBuilder = new StringBuilder();
        var generator = new GraphQlGenerator();
        generator.Generate(CreateGenerationContext(stringBuilder, schema));
        const string assemblyName = "QueryParameterReverseMappingTestAssembly";
        CompileIntoAssembly(stringBuilder.ToString(), assemblyName);

        GetQueryParameterGraphQlType(GetGeneratedType("UnderscoreNamedEnum"), true).ShouldBe("underscore_named_enum");
        GetQueryParameterGraphQlType(GetGeneratedType("UnderscoreNamedInput"), true).ShouldBe("underscore_named_input");
        GetQueryParameterGraphQlType(GetGeneratedType("UnderscoreNamedInput").MakeArrayType(), false).ShouldBe("[underscore_named_input]!");
        GetQueryParameterGraphQlType(typeof(ICollection<>).MakeGenericType(typeof(Int32?)), true).ShouldBe("[Int]");
        GetQueryParameterGraphQlType(typeof(ICollection<>).MakeGenericType(typeof(Int32)), true).ShouldBe("[Int!]");
        GetQueryParameterGraphQlType(typeof(Int32[]), true).ShouldBe("[Int!]");
        GetQueryParameterGraphQlType(typeof(Double?), true).ShouldBe("Float");
        GetQueryParameterGraphQlType(typeof(Decimal), false).ShouldBe("Float!");
        GetQueryParameterGraphQlType(typeof(Single), true).ShouldBe("Float");
        GetQueryParameterGraphQlType(typeof(Boolean[]), true).ShouldBe("[Boolean!]");
        foreach (var integerType in new[] { typeof(SByte), typeof(Byte), typeof(Int16), typeof(UInt16), typeof(UInt32), typeof(Int64), typeof(UInt64) })
            GetQueryParameterGraphQlType(integerType, true).ShouldBe("Int", integerType.Name);

        GetQueryParameterGraphQlType(typeof(Guid), true).ShouldBe("ID");
        GetQueryParameterGraphQlType(typeof(String), false).ShouldBe("String!");
        return;

        static string GetQueryParameterGraphQlType(Type valueType, bool nullable)
        {
            var queryParameterType = GetGeneratedType("GraphQlQueryParameter`1");
            var queryParameter = Activator.CreateInstance(queryParameterType.MakeGenericType(valueType), "parameter_name", null, nullable);
            return (string)queryParameterType.GetProperty("GraphQlTypeName", BindingFlags.Instance | BindingFlags.NonPublic).ShouldNotBeNull().GetValue(queryParameter);
        }

        static Type GetGeneratedType(string typeName)
        {
            typeName = $"{assemblyName}.{typeName}, {assemblyName}";
            return Type.GetType(typeName) ?? throw new InvalidOperationException($"value type \"{typeName}\" not found");
        }
    }

    [Fact]
    public Task WithNestedListsOfComplexObjects()
    {
        var configuration = new GraphQlGeneratorConfiguration { GeneratePartialClasses = false, ScalarFieldTypeMappingProvider = null };

        var schema = DeserializeTestSchema("TestSchemaWithNestedListsOfComplexObjects");

        var stringBuilder = new StringBuilder();
        var generator = new GraphQlGenerator(configuration);
        generator.Generate(CreateGenerationContext(stringBuilder, schema));
        CompileIntoAssembly(stringBuilder.ToString(), "NestedListsTestAssembly");

        var generatedSourceCode = StripBaseClasses(stringBuilder.ToString());
        return Verify(generatedSourceCode);
    }

    private static string StripBaseClasses(string sourceCode)
    {
        const string regionStart = "#region base classes";
        const string regionEnd = "#endregion";
        var startIndex = sourceCode.IndexOf(regionStart, StringComparison.Ordinal);
        startIndex.ShouldBeGreaterThanOrEqualTo(0);
        var endIndex = sourceCode.IndexOf(regionEnd, startIndex, StringComparison.Ordinal);
        endIndex.ShouldBeGreaterThan(startIndex);
        return sourceCode.Remove(startIndex, endIndex + regionEnd.Length - startIndex).Trim();
    }

    private class TestSingleFileGenerationContext(GraphQlSchema schema, TextWriter writer, GeneratedObjectType objectTypes = GeneratedObjectType.All)
        : SingleFileGenerationContext(schema, writer, objectTypes)
    {
        public override byte IndentationSize => 0;

        public override void BeforeGeneration()
        {
        }

        public override void AfterGeneration() =>
            typeof(SingleFileGenerationContext)
                .GetMethod("ExitNullableReferenceScope", BindingFlags.NonPublic | BindingFlags.Instance)
                .ShouldNotBeNull()
                .Invoke(this, null);
    }
}