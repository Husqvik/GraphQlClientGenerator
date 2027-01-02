using System.Runtime.CompilerServices;

namespace GraphQlClientGenerator;

[Flags]
public enum GeneratedObjectType
{
    BaseClasses = 1,
    QueryBuilders = 2,
    DataClasses = 4,
    All = BaseClasses | QueryBuilders | DataClasses
}

public abstract class GenerationContext
{
    private readonly Dictionary<string, GraphQlDirective> _directives = [];
    private readonly Dictionary<string, string> _csharpDirectiveNames = [];
    private readonly Dictionary<string, string> _csharpTypeNames = [];
    private readonly Dictionary<string, string> _nameCollisionMapping = [];
    private readonly Dictionary<string, string> _reverseMapping = [];
    private readonly HashSet<(string GraphQlTypeName, string FieldName)> _typeFieldCovarianceRequired = [];

    private GraphQlGeneratorConfiguration _configuration;
    private IReadOnlyDictionary<string, GraphQlType> _complexTypes;
    private ILookup<string, string> _typeUnionMembership;

    protected GraphQlGeneratorConfiguration Configuration => _configuration ?? throw NotInitializedException();

    protected internal abstract TextWriter Writer { get; }

    internal IReadOnlyCollection<GraphQlType> Types { get; private set; }

    internal IReadOnlyDictionary<string, GraphQlType> ComplexTypes => _complexTypes;

    internal ILookup<string, FieldGenerationInfo> FieldsToGenerate { get; private set; }

    internal IReadOnlyCollection<GraphQlDirective> Directives => _directives.Values;

    internal IReadOnlyDictionary<string, string> ReverseMapping => _reverseMapping;

    internal ILookup<string, string> TypeUnionMembership => _typeUnionMembership ?? throw NotInitializedException();

    public virtual byte IndentationSize => 0;

    public GraphQlSchema Schema { get; }

    public GeneratedObjectType ObjectTypes { get; }

    public Action<string> LogMessage { private get; set; }

    protected GenerationContext(GraphQlSchema schema, GeneratedObjectType objectTypes)
    {
        var optionsInteger = (int)objectTypes;
        if (optionsInteger is < 1 or > 7)
            throw new ArgumentOutOfRangeException(nameof(objectTypes), objectTypes, "invalid value");

        Schema = schema ?? throw new ArgumentNullException(nameof(schema));
        ObjectTypes = objectTypes;
    }

    protected internal void Initialize(GraphQlGeneratorConfiguration configuration)
    {
        _directives.Clear();
        _csharpDirectiveNames.Clear();
        _csharpTypeNames.Clear();
        _nameCollisionMapping.Clear();
        _reverseMapping.Clear();
        _typeFieldCovarianceRequired.Clear();
        Types = Schema.Types.Where(t => !t.IsBuiltIn()).ToArray();
        _complexTypes = Types.Where(t => t.Kind.IsComplex()).ToDictionary(t => t.Name);
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));

        var typeWithoutFields = _complexTypes.Values.FirstOrDefault(t => t.Kind is not GraphQlTypeKind.Union && t.Fields is null);
        if (typeWithoutFields is not null)
            throw new InvalidOperationException($"no members defined for GraphQL type \"{typeWithoutFields.Name}\" ({typeWithoutFields.Kind})");

        ResolveDirectives();
        ResolveTypeUnionLookup();
        ResolveCSharpNames(Directives, _csharpDirectiveNames);
        ResolveCSharpNames(Types, _csharpTypeNames);
        ResolveFieldsToGenerate();
        ResolveNameCollisions();
        ResolveReverseMapping();
        ResolveCovarianceRequiredFields();
        Initialize();
    }

    protected virtual void Initialize()
    {
    }

    public virtual void BeforeGeneration()
    {
    }

    public virtual void BeforeBaseClassGeneration()
    {
    }

    public virtual void AfterBaseClassGeneration()
    {
    }

    public virtual void BeforeGraphQlTypeNameGeneration()
    {
    }

    public virtual void AfterGraphQlTypeNameGeneration()
    {
    }

    public virtual void BeforeEnumsGeneration()
    {
    }

    public virtual void BeforeEnumGeneration(ObjectGenerationContext context)
    {
    }

    public virtual void AfterEnumGeneration(ObjectGenerationContext context)
    {
    }

    public virtual void AfterEnumsGeneration()
    {
    }

    public virtual void BeforeDirectivesGeneration()
    {
    }

    public virtual void BeforeDirectiveGeneration(ObjectGenerationContext context)
    {
    }

    public virtual void AfterDirectiveGeneration(ObjectGenerationContext context)
    {
    }

    public virtual void AfterDirectivesGeneration()
    {
    }

    public virtual void BeforeQueryBuildersGeneration()
    {
    }

    public virtual void BeforeQueryBuilderGeneration(ObjectGenerationContext context)
    {
    }

    public virtual void AfterQueryBuilderGeneration(ObjectGenerationContext context)
    {
    }

    public virtual void AfterQueryBuildersGeneration()
    {
    }

    public virtual void BeforeInputClassesGeneration()
    {
    }

    public virtual void AfterInputClassesGeneration()
    {
    }

    public virtual void BeforeDataClassesGeneration()
    {
    }

    public virtual void BeforeDataClassGeneration(ObjectGenerationContext context)
    {
    }

    public virtual void OnDataClassConstructorGeneration(ObjectGenerationContext context)
    {
    }

    public virtual void AfterDataClassGeneration(ObjectGenerationContext context)
    {
    }

    public virtual void AfterDataClassesGeneration()
    {
    }

    public virtual void BeforeDataPropertyGeneration(PropertyGenerationContext context)
    {
    }

    public virtual void OnDataPropertyGeneration(PropertyGenerationContext context)
    {
        var typeKind = context.ObjectContext.GraphQlType.Kind;
        if (typeKind is not GraphQlTypeKind.Interface)
            Writer.Write("public ");

        Writer.Write(context.PropertyCSharpTypeName);
        Writer.Write(' ');
        Writer.Write(context.PropertyName);

        var generateBackingFields = Configuration.PropertyGeneration is PropertyGenerationOption.BackingField && typeKind is GraphQlTypeKind.Object;
        if (generateBackingFields)
        {
            var backingFieldName = Configuration.CSharpVersion.IsFieldKeywordSupported() ? "field" : context.PropertyBackingFieldName;
            Writer.Write(" { ");
            Writer.Write(Configuration.CSharpVersion.BuildGetter(backingFieldName));
            Writer.Write(' ');
            Writer.Write(context.SetterAccessibility.ToSetterAccessibilityPrefix());
            Writer.Write(Configuration.CSharpVersion.BuildSetter($"{backingFieldName} = value"));
            Writer.WriteLine(" }");
        }
        else
        {
            Writer.Write(" { get; ");
            Writer.Write(context.SetterAccessibility.ToSetterAccessibilityPrefix());
            Writer.WriteLine("set; }");
        }
    }

    public virtual void AfterDataPropertyGeneration(PropertyGenerationContext context)
    {
    }

    public virtual void AfterGeneration()
    {
    }

    protected internal List<GraphQlField> GetFieldsToGenerate(GraphQlType type) =>
        type.Fields?.Where(FilterIfDeprecated).Where(f => FilterIfAllFieldsDeprecated(f, [])).ToList();

    public bool FilterIfDeprecated(GraphQlEnumValue field) => !field.IsDeprecated || Configuration.IncludeDeprecatedFields;

    private bool FilterIfAllFieldsDeprecated(GraphQlField field, HashSet<string> visitedTypes)
    {
        var fieldType = GraphQlGenerator.UnwrapIfNotNullOrList(field.Type);
        if (!fieldType.Kind.IsComplex())
            return true;

        if (!visitedTypes.Add(fieldType.Name))
            return false;

        var graphQlType = _complexTypes[fieldType.Name];
        var nestedTypeFields =
            graphQlType.Kind is GraphQlTypeKind.Union
                ? graphQlType.PossibleTypes.Select(t => _complexTypes[t.Name]).SelectMany(t => t.Fields)
                : graphQlType.Fields;

        return nestedTypeFields.Where(FilterIfDeprecated).Any(f => FilterIfAllFieldsDeprecated(f, visitedTypes));
    }

    protected internal IEnumerable<GraphQlField> GetFragments(GraphQlType type)
    {
        if (type.Kind != GraphQlTypeKind.Union && type.Kind != GraphQlTypeKind.Interface)
            return [];

        var fragments = new Dictionary<string, GraphQlField>();
        foreach (var possibleType in type.PossibleTypes)
            if (_complexTypes.TryGetValue(possibleType.Name, out var consistOfType) && FieldsToGenerate[possibleType.Name].Any())
                fragments[possibleType.Name] =
                    new GraphQlField
                    {
                        Name = consistOfType.Name,
                        Description = consistOfType.Description,
                        Type =
                            new GraphQlFieldType
                            {
                                Name = consistOfType.Name,
                                Kind = consistOfType.Kind
                            }
                    };

        return fragments.Values;
    }

    protected internal ScalarFieldTypeDescription GetDataPropertyType(GraphQlTypeBase ownerType, IGraphQlMember member)
    {
        var fieldType = member.Type.UnwrapIfNonNull();
        var memberTypeContext =
            new ScalarFieldTypeProviderContext
            {
                Configuration = Configuration,
                ComponentType = ClientComponentType.DataClassProperty,
                OwnerType = ownerType,
                FieldType = member.Type,
                FieldName = member.Name
            };

        switch (fieldType.Kind)
        {
            case GraphQlTypeKind.Object:
            case GraphQlTypeKind.Interface:
            case GraphQlTypeKind.Union:
            case GraphQlTypeKind.InputObject:
                var fieldTypeName = GetCSharpClassName(fieldType.Name);
                var propertyType = GetFullyQualifiedNetTypeName(fieldTypeName, fieldType.Kind);
                return NullableNetTypeDescription(memberTypeContext, propertyType, true);

            case GraphQlTypeKind.Enum:
                return GetEnumNetType(memberTypeContext);

            case GraphQlTypeKind.List:
                var isCovarianceRequired = _typeFieldCovarianceRequired.Contains((ownerType.Name, member.Name));
                var itemType = GraphQlGenerator.UnwrapListItemType(fieldType, Configuration.EnableNullableReferences, isCovarianceRequired, out var netCollectionOpenType);
                var unwrappedItemType = itemType?.UnwrapIfNonNull() ?? throw GraphQlGenerator.ListItemTypeResolutionFailedException(ownerType.Name, fieldType.Name);
                var itemTypeName = GetCSharpClassName(unwrappedItemType.Name);
                var listItemTypeContext =
                    new ScalarFieldTypeProviderContext
                    {
                        Configuration = Configuration,
                        ComponentType = ClientComponentType.DataClassArrayItem,
                        OwnerType = ownerType,
                        FieldType = itemType,
                        FieldName = member.Name
                    };

                var itemDescription =
                    unwrappedItemType.Kind switch
                    {
                        GraphQlTypeKind.Enum => GetEnumNetType(listItemTypeContext),
                        GraphQlTypeKind.Scalar => ResolveScalarNetType(listItemTypeContext),
                        _ => NullableNetTypeDescription(listItemTypeContext, GetFullyQualifiedNetTypeName(itemTypeName, unwrappedItemType.Kind), true)
                    };

                var netCollectionType = String.Format(netCollectionOpenType, itemDescription.NetTypeName);
                return NullableNetTypeDescription(memberTypeContext, netCollectionType, true) with { FormatMask = itemDescription.FormatMask };

            case GraphQlTypeKind.Scalar:
                return ResolveScalarNetType(memberTypeContext);

            default:
                throw new InvalidOperationException($"unexpected GraphQL type kind: {fieldType.Kind}");
        }
    }

    internal string GetCSharpClassName(string graphQlName, bool applyNameCollisionMapping = true)
    {
        var csharpClassName = graphQlName;
        if (UseCustomClassNameIfDefined(ref csharpClassName))
            return csharpClassName;

        csharpClassName =
            applyNameCollisionMapping && _nameCollisionMapping.TryGetValue(graphQlName, out csharpClassName)
                ? csharpClassName
                : GetCSharpTypeName(graphQlName);

        return csharpClassName;
    }

    internal string GetCSharpDirectiveName(GraphQlDirective directive) => _csharpDirectiveNames[directive.Name];

    internal string GetCSharpTypeName(string graphQlName) =>
        _csharpTypeNames.TryGetValue(graphQlName, out var csharpTypeName) ? csharpTypeName : NamingHelper.ToCSharpIdentifier(graphQlName);

    private bool UseCustomClassNameIfDefined(ref string typeName)
    {
        if (!Configuration.CustomClassNameMapping.TryGetValue(typeName, out var customTypeName))
            return false;

        CSharpHelper.ValidateClassName(customTypeName);
        typeName = customTypeName;
        return true;
    }

    internal ScalarFieldTypeDescription ResolveScalarNetType(ScalarFieldTypeProviderContext context) =>
        context.FieldType.UnwrapIfNonNull().Name
            switch
            {
                GraphQlTypeBase.GraphQlTypeScalarInteger => GetIntegerNetType(context),
                GraphQlTypeBase.GraphQlTypeScalarString => GetStringNetType(context),
                GraphQlTypeBase.GraphQlTypeScalarFloat => GetFloatNetType(context),
                GraphQlTypeBase.GraphQlTypeScalarBoolean => GetBooleanNetType(context),
                GraphQlTypeBase.GraphQlTypeScalarId => GetIdNetType(context),
                _ => GetCustomScalarNetType(context)
            };

    internal string GetFullyQualifiedNetTypeName(string baseTypeName, GraphQlTypeKind kind) =>
        CSharpHelper.EnsureCSharpQuoting($"{(kind is GraphQlTypeKind.Interface or GraphQlTypeKind.Union ? "I" : null)}{Configuration.ClassPrefix}{baseTypeName}{Configuration.ClassSuffix}");

    internal string GetCSharpInterfaceName(string graphQlName) =>
        GetFullyQualifiedNetTypeName(GetCSharpClassName(graphQlName), GraphQlTypeKind.Interface);

    private ScalarFieldTypeDescription GetEnumNetType(ScalarFieldTypeProviderContext context) =>
        Configuration.ScalarFieldTypeMappingProvider?.GetCustomScalarFieldType(context) is { NetTypeName: not null } customType
            ? customType
            : NullableNetTypeDescription(context, GetFullyQualifiedNetTypeName(GetCSharpTypeName(context.FieldType.UnwrapIfNonNull().Name), GraphQlTypeKind.Enum));

    private ScalarFieldTypeDescription GetStringNetType(ScalarFieldTypeProviderContext context) =>
        Configuration.ScalarFieldTypeMappingProvider is null
            ? NullableNetTypeDescription(context, "string", true)
            : GetCustomScalarNetType(context);

    private ScalarFieldTypeDescription GetBooleanNetType(ScalarFieldTypeProviderContext context) =>
        Configuration.BooleanTypeMapping switch
        {
            BooleanTypeMapping.Boolean => NullableNetTypeDescription(context, "bool"),
            BooleanTypeMapping.Custom => ScalarFieldTypeProvider.GetCustomScalarFieldType(context),
            _ => throw new InvalidOperationException($"unexpected {nameof(BooleanTypeMapping)}: \"{Configuration.BooleanTypeMapping}\"")
        };

    private ScalarFieldTypeDescription GetFloatNetType(ScalarFieldTypeProviderContext context) =>
        Configuration.FloatTypeMapping switch
        {
            FloatTypeMapping.Decimal => NullableNetTypeDescription(context, "decimal"),
            FloatTypeMapping.Float => NullableNetTypeDescription(context, "float"),
            FloatTypeMapping.Double => NullableNetTypeDescription(context, "double"),
            FloatTypeMapping.Custom => ScalarFieldTypeProvider.GetCustomScalarFieldType(context),
            _ => throw new InvalidOperationException($"unexpected {nameof(FloatTypeMapping)}: \"{Configuration.FloatTypeMapping}\"")
        };

    private ScalarFieldTypeDescription GetIntegerNetType(ScalarFieldTypeProviderContext context) =>
        Configuration.IntegerTypeMapping switch
        {
            IntegerTypeMapping.Int32 => NullableNetTypeDescription(context, "int"),
            IntegerTypeMapping.Int16 => NullableNetTypeDescription(context, "short"),
            IntegerTypeMapping.Int64 => NullableNetTypeDescription(context, "long"),
            IntegerTypeMapping.Custom => ScalarFieldTypeProvider.GetCustomScalarFieldType(context),
            _ => throw new InvalidOperationException($"unexpected {nameof(IntegerTypeMapping)}: \"{Configuration.IntegerTypeMapping}\"")
        };

    private ScalarFieldTypeDescription GetIdNetType(ScalarFieldTypeProviderContext context) =>
        Configuration.IdTypeMapping switch
        {
            IdTypeMapping.String => NullableNetTypeDescription(context, "string", true),
            IdTypeMapping.Guid => NullableNetTypeDescription(context, "Guid"),
            IdTypeMapping.Object => NullableNetTypeDescription(context, "object", true),
            IdTypeMapping.Custom => ScalarFieldTypeProvider.GetCustomScalarFieldType(context),
            _ => throw new InvalidOperationException($"unexpected {nameof(IdTypeMapping)}: \"{Configuration.IdTypeMapping}\"")
        };

    private IScalarFieldTypeMappingProvider ScalarFieldTypeProvider =>
        Configuration.ScalarFieldTypeMappingProvider
        ?? throw new InvalidOperationException($"{nameof(GraphQlGeneratorConfiguration)}.{nameof(GraphQlGeneratorConfiguration.ScalarFieldTypeMappingProvider)} not set");

    private ScalarFieldTypeDescription GetCustomScalarNetType(ScalarFieldTypeProviderContext context)
    {
        var typeDescription = ScalarFieldTypeProvider.GetCustomScalarFieldType(context);

        if (String.IsNullOrWhiteSpace(typeDescription.NetTypeName))
            throw new InvalidOperationException($".NET type for \"{context.OwnerType.Name}.{context.FieldName}\" ({context.FieldType.UnwrapIfNonNull().Name}) cannot be resolved. Please check \"{ScalarFieldTypeProvider.GetType().FullName}\" implementation. ");

        return typeDescription with { NetTypeName = typeDescription.NetTypeName.Replace(" ", null).Replace("\t", null) };
    }

    internal static ScalarFieldTypeDescription NullableNetTypeDescription(ScalarFieldTypeProviderContext context, string netType, bool isReferenceType = false) =>
        new() { NetTypeName = GetNullableNetTypeName(context, netType, isReferenceType), IsReferenceType = isReferenceType };

    public static string GetNullableNetTypeName(ScalarFieldTypeProviderContext context, string netType, bool isReferenceType)
    {
        var alwaysNullable =
            context.Configuration.DataClassMemberNullability is DataClassMemberNullability.AlwaysNullable &&
            context.ComponentType is ClientComponentType.DataClassProperty;

        var isNotNull = !alwaysNullable && context.FieldType.Kind is GraphQlTypeKind.NonNull;
        var areNullableReferencesDisabled = !context.Configuration.EnableNullableReferences && isReferenceType;
        return isNotNull || areNullableReferencesDisabled ? netType : $"{netType}?";
    }

    private static void ResolveCSharpNames(IEnumerable<GraphQlTypeBase> types, Dictionary<string, string> csharpNames)
    {
        foreach (var sameNameTypes in types.GroupBy(t => NamingHelper.ToCSharpIdentifier(t.Name)))
        foreach (var type in sameNameTypes)
            csharpNames[type.Name] = sameNameTypes.Count() == 1 ? sameNameTypes.Key : type.Name;
    }

    private void ResolveFieldsToGenerate()
    {
        var allFields = _complexTypes.Values.Where(t => t.Kind is not GraphQlTypeKind.Union).SelectMany(ResolveFields).ToArray();
        var fieldsByType = allFields.ToLookup(f => f.OwnerType.Name);
        var rawNames = new HashSet<string>(allFields.Where(f => f.RequiresRawName && HasOtherNameInInterface(f)).Select(f => f.Field.Name));
        FieldsToGenerate = allFields.Select(f => rawNames.Contains(f.Field.Name) ? UseRawName(f) : f).ToLookup(f => f.OwnerType.Name);

        return;

        IEnumerable<FieldGenerationInfo> ResolveFields(GraphQlType type)
        {
            var fields = GetFieldsToGenerate(type).Select(f => new FieldGenerationInfo(f, type, NamingHelper.ToCSharpIdentifier(f.Name))).ToArray();
            var csharpNameLookup = fields.ToLookup(f => f.CSharpName);
            return fields.Select(f => csharpNameLookup[f.CSharpName].Count() == 1 ? f : UseRawName(f));
        }

        bool HasOtherNameInInterface(FieldGenerationInfo field) =>
            (field.OwnerType.Interfaces ?? []).SelectMany(i => fieldsByType[i.Name]).Any(f => f.Field.Name == field.Field.Name && !f.RequiresRawName);

        static FieldGenerationInfo UseRawName(FieldGenerationInfo field) => field with { CSharpName = field.Field.Name, RequiresRawName = true };
    }

    private void ResolveNameCollisions()
    {
        foreach (var graphQlType in Types)
        {
            var isInputObject = graphQlType.Kind is GraphQlTypeKind.InputObject;
            var propertyNamesToGenerate = new List<string>();
            if (isInputObject)
                propertyNamesToGenerate.AddRange(graphQlType.InputFields.Select(f => NamingHelper.ToCSharpIdentifier(f.Name)));
            else if (graphQlType.Kind is GraphQlTypeKind.Object or GraphQlTypeKind.Interface)
                propertyNamesToGenerate.AddRange(FieldsToGenerate[graphQlType.Name].Select(f => f.CSharpName));
            else
                continue;

            var candidateClassName = GetCSharpTypeName(graphQlType.Name);
            var finalClassName = candidateClassName;
            var collisionIteration = 1;

            do
            {
                var finalClassNameIncludingPrefixAndSuffix = GetFullyQualifiedNetTypeName(finalClassName, graphQlType.Kind);
                var hasNameCollision = propertyNamesToGenerate.Any(n => n == finalClassNameIncludingPrefixAndSuffix);
                if (candidateClassName != finalClassName)
                    hasNameCollision |= Types.Any(t => t.Kind is not GraphQlTypeKind.Scalar && GetCSharpTypeName(t.Name) == finalClassName);

                if (!hasNameCollision)
                    break;

                if (collisionIteration == 1)
                {
                    if (isInputObject && !candidateClassName.EndsWith("Input"))
                        finalClassName = $"{candidateClassName}Input";
                    else if (isInputObject)
                        finalClassName = $"{candidateClassName}InputObject";
                    else if (!candidateClassName.EndsWith("Data"))
                        finalClassName = $"{candidateClassName}Data";
                    else
                        finalClassName = $"{candidateClassName}Record";

                    collisionIteration++;
                }
                else
                    finalClassName = $"{candidateClassName}{collisionIteration++}";
            } while (true);

            if (finalClassName != candidateClassName)
                _nameCollisionMapping.Add(graphQlType.Name, finalClassName);
        }
    }

    private void ResolveReverseMapping()
    {
        foreach (var type in Types.OrderBy(t => t.Kind).ThenBy(t => t.Name, StringComparer.InvariantCulture))
            switch (type.Kind)
            {
                case GraphQlTypeKind.Enum:
                    AddMapping(GetFullyQualifiedNetTypeName(GetCSharpTypeName(type.Name), type.Kind), type.Name);
                    break;

                case GraphQlTypeKind.InputObject:
                    AddMapping(GetFullyQualifiedNetTypeName(GetCSharpClassName(type.Name), type.Kind), type.Name);
                    break;

                case GraphQlTypeKind.Object:
                    foreach (var field in type.Fields)
                        AddScalarMapping(type, field);

                    break;
            }

        return;

        void AddScalarMapping(GraphQlType type, GraphQlField field)
        {
            var fieldType = GraphQlGenerator.UnwrapIfNotNullOrList(field.Type);
            if (fieldType?.Kind is not GraphQlTypeKind.Scalar)
                return;

            var scalarFieldContext =
                new ScalarFieldTypeProviderContext
                {
                    Configuration = Configuration,
                    ComponentType = ClientComponentType.QueryBuilderParameter,
                    OwnerType = type,
                    FieldType = fieldType,
                    FieldName = field.Name
                };

            var netTypeName = ResolveScalarNetType(scalarFieldContext).NetTypeName.TrimEnd('?');
            if (!netTypeName.EndsWith("object") && !netTypeName.EndsWith("System.Object"))
                AddMapping(netTypeName, fieldType.Name);
        }

        void AddMapping(string netTypeName, string graphQlTypeName)
        {
            if (!_reverseMapping.ContainsKey(netTypeName))
                _reverseMapping.Add(netTypeName, graphQlTypeName);
        }
    }

    private void ResolveCovarianceRequiredFields()
    {
        foreach (var type in _complexTypes.Values.Where(t => t.Kind is GraphQlTypeKind.Object))
        foreach (var @interface in type.Interfaces ?? [])
        foreach (var interfaceField in _complexTypes[@interface.Name].Fields.Where(f => f.Type.UnwrapIfNonNull().Kind is GraphQlTypeKind.List))
            if (type.Fields.Any(f => f.Name == interfaceField.Name && !f.Type.Equals(interfaceField.Type)))
                _typeFieldCovarianceRequired.Add((@interface.Name, interfaceField.Name));
    }

    private void ResolveTypeUnionLookup()
    {
        var duplicateCheck = new HashSet<string>();
        _typeUnionMembership =
            _complexTypes.Values
                .Where(t => t.Kind is GraphQlTypeKind.Union)
                .SelectMany(
                    u =>
                    {
                        duplicateCheck.Clear();
                        return u.PossibleTypes
                            .Where(
                                pt =>
                                {
                                    if (duplicateCheck.Add(pt.Name))
                                        return true;

                                    Warn($"duplicate union \"{u.Name}\" possible type \"{pt.Name}\"");
                                    return false;
                                })
                            .Select(t => (UnionName: u.Name, PossibleTypeName: t.Name));
                    })
                .ToLookup(x => x.PossibleTypeName, x => x.UnionName);
    }

    private void ResolveDirectives()
    {
        foreach (var directive in Schema.Directives)
            if (_directives.ContainsKey(directive.Name))
                Warn($"duplicate \"{directive.Name}\" directive definition");
            else
                _directives[directive.Name] = directive;
    }

    protected void Warn(string message) => LogMessage?.Invoke($"WARNING: {message}");

    protected void Log(string message) => LogMessage?.Invoke(message);

    private static InvalidOperationException NotInitializedException([CallerMemberName] string propertyName = null) =>
        new($"\"{propertyName}\" not initialized; call \"{nameof(Initialize)}\" method first. ");
}

internal record struct FieldGenerationInfo(GraphQlField Field, GraphQlType OwnerType, string CSharpName, bool RequiresRawName = false, bool RequiresNew = false);

public record struct ObjectGenerationContext
{
    public GraphQlTypeBase GraphQlType { get; set; }
    public string CSharpTypeName { get; set; }
}

public record PropertyGenerationContext
{
    public ObjectGenerationContext ObjectContext { get; }
    public IGraphQlMember GraphQlMember { get; }
    public string PropertyName { get; }
    public string PropertyBackingFieldName { get; }
    public string PropertyCSharpTypeName { get; }

    public PropertyAccessibility SetterAccessibility { get; set; }

    internal PropertyGenerationContext(ObjectGenerationContext objectContext, IGraphQlMember graphQlMember, string csharpTypeName, string propertyName, string propertyBackingFieldName)
    {
        ObjectContext = objectContext;
        GraphQlMember = graphQlMember;
        PropertyCSharpTypeName = csharpTypeName;
        PropertyName = propertyName;
        PropertyBackingFieldName = propertyBackingFieldName;
    }
}

public enum PropertyAccessibility
{
    Public,
    Internal,
    Protected,
    ProtectedInternal,
    Private
}

public struct ScalarFieldTypeProviderContext
{
    public GraphQlGeneratorConfiguration Configuration { get; set; }
    public ClientComponentType ComponentType { get; set; }
    public GraphQlTypeBase OwnerType { get; set; }
    public GraphQlFieldType FieldType { get; set; }
    public string FieldName { get; set; }
}

public enum ClientComponentType
{
    QueryBuilderParameter,
    DataClassProperty,
    DataClassArrayItem
}

public struct ScalarFieldTypeDescription
{
    public string NetTypeName { get; set; }
    public bool IsReferenceType { get; set; }
    public string FormatMask { get; set; }

    public static ScalarFieldTypeDescription FromNetTypeName(string netTypeName) => new() { NetTypeName = netTypeName };
}