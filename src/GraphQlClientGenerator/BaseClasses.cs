public struct GraphQlFieldMetadata
{
    public string Name { get; set; }
    public string DefaultAlias { get; set; }
    public bool IsComplex { get; set; }
    public bool IsDeprecated { get; set; }
    public bool RequiresParameters { get; set; }
    public global::System.Type QueryBuilderType { get; set; }
}

public enum Formatting
{
    None,
    Indented
}

public class GraphQlObjectTypeAttribute : global::System.Attribute
{
    internal static readonly IReadOnlyDictionary<string, global::System.Type> InterfaceTypeMapping =
        typeof(GraphQlObjectTypeAttribute).Assembly.GetTypes()
            .Select(t => new { Type = t, Attribute = t.GetCustomAttribute<GraphQlObjectTypeAttribute>(false) })
            .Where(x => x.Attribute != null && x.Type.Namespace == typeof(GraphQlObjectTypeAttribute).Namespace)
            .ToDictionary(x => x.Attribute.TypeName, x => x.Type);

    public string TypeName { get; }

    public GraphQlObjectTypeAttribute(string typeName) => TypeName = typeName;
}

#if !GRAPHQL_GENERATOR_DISABLE_NEWTONSOFT_JSON
public class QueryBuilderParameterConverter<T> : global::Newtonsoft.Json.JsonConverter
{
    public override object ReadJson(global::Newtonsoft.Json.JsonReader reader, global::System.Type objectType, object existingValue, global::Newtonsoft.Json.JsonSerializer serializer)
    {
        decimal decimalValue;
        if ((typeof(T) == typeof(decimal) || typeof(T) == typeof(decimal?)) && GraphQlQueryHelper.TryConvertToDecimal(reader.Value, out decimalValue))
            return (QueryBuilderParameter<T>)(T)(object)decimalValue;

        switch (reader.TokenType)
        {
            case global::Newtonsoft.Json.JsonToken.Null:
                return null;

            default:
                return (QueryBuilderParameter<T>)(T)serializer.Deserialize(reader, typeof(T));
        }
    }

    public override void WriteJson(global::Newtonsoft.Json.JsonWriter writer, object value, global::Newtonsoft.Json.JsonSerializer serializer)
    {
        if (value == null)
            writer.WriteNull();
        else
            serializer.Serialize(writer, ((QueryBuilderParameter<T>)value).Value, typeof(T));
    }

    public override bool CanConvert(global::System.Type objectType) => objectType.IsSubclassOf(typeof(QueryBuilderParameter));
}

public class GraphQlInterfaceJsonConverter : global::Newtonsoft.Json.JsonConverter
{
    private const string FieldNameType = "__typename";

    public override bool CanConvert(global::System.Type objectType) => objectType.IsInterface || objectType.IsArray;

    public override object ReadJson(global::Newtonsoft.Json.JsonReader reader, global::System.Type objectType, object existingValue, global::Newtonsoft.Json.JsonSerializer serializer)
    {
        while (reader.TokenType == global::Newtonsoft.Json.JsonToken.Comment)
            reader.Read();

        switch (reader.TokenType)
        {
            case global::Newtonsoft.Json.JsonToken.Null:
                return null;

            case global::Newtonsoft.Json.JsonToken.StartObject:
                var jObject = global::Newtonsoft.Json.Linq.JObject.Load(reader);
                if (!jObject.TryGetValue(FieldNameType, out var token) || token.Type != global::Newtonsoft.Json.Linq.JTokenType.String)
                    throw CreateJsonReaderException(reader, $"\"{GetType().FullName}\" requires JSON object to contain \"{FieldNameType}\" field with type name");

                var typeName = (string)token;
                if (!GraphQlObjectTypeAttribute.InterfaceTypeMapping.TryGetValue(typeName, out var type))
                    throw CreateJsonReaderException(reader, $"type \"{typeName}\" not found");

                using (reader = CloneReader(jObject, reader))
                    return serializer.Deserialize(reader, type);

            case global::Newtonsoft.Json.JsonToken.StartArray:
                var elementType = GetElementType(objectType);
                if (elementType == null)
                    throw CreateJsonReaderException(reader, $"array element type could not be resolved for type \"{objectType.FullName}\"");

                return ReadArray(reader, objectType, elementType, serializer);

            default:
                throw CreateJsonReaderException(reader, $"unrecognized token: {reader.TokenType}");
        }
    }

    public override void WriteJson(global::Newtonsoft.Json.JsonWriter writer, object value, global::Newtonsoft.Json.JsonSerializer serializer) => serializer.Serialize(writer, value);

    private static global::Newtonsoft.Json.JsonReader CloneReader(global::Newtonsoft.Json.Linq.JToken jToken, global::Newtonsoft.Json.JsonReader reader)
    {
        var jObjectReader = new DecimalPreservingJTokenReader(jToken);
        jObjectReader.Culture = reader.Culture;
        jObjectReader.CloseInput = reader.CloseInput;
        jObjectReader.SupportMultipleContent = reader.SupportMultipleContent;
        jObjectReader.DateTimeZoneHandling = reader.DateTimeZoneHandling;
        jObjectReader.FloatParseHandling = reader.FloatParseHandling;
        jObjectReader.DateFormatString = reader.DateFormatString;
        jObjectReader.DateParseHandling = reader.DateParseHandling;
        return jObjectReader;
    }

    private static global::Newtonsoft.Json.JsonReaderException CreateJsonReaderException(global::Newtonsoft.Json.JsonReader reader, string message)
    {
        if (reader is global::Newtonsoft.Json.IJsonLineInfo lineInfo && lineInfo.HasLineInfo())
            return new global::Newtonsoft.Json.JsonReaderException(message, reader.Path, lineInfo.LineNumber, lineInfo.LinePosition, null);

        return new global::Newtonsoft.Json.JsonReaderException(message);
    }

    private static global::System.Type GetElementType(global::System.Type arrayOrGenericContainer) =>
        arrayOrGenericContainer.IsArray ? arrayOrGenericContainer.GetElementType() : arrayOrGenericContainer.GenericTypeArguments.FirstOrDefault();

    private IList ReadArray(global::Newtonsoft.Json.JsonReader reader, global::System.Type targetType, global::System.Type elementType, global::Newtonsoft.Json.JsonSerializer serializer)
    {
        var list = CreateCompatibleList(targetType, elementType);
        while (reader.Read() && reader.TokenType != global::Newtonsoft.Json.JsonToken.EndArray)
            list.Add(ReadJson(reader, elementType, null, serializer));

        if (!targetType.IsArray)
            return list;

        var array = Array.CreateInstance(elementType, list.Count);
        list.CopyTo(array, 0);
        return array;
    }

    private static IList CreateCompatibleList(global::System.Type targetContainerType, global::System.Type elementType) =>
        (IList)Activator.CreateInstance(targetContainerType.IsArray || targetContainerType.IsAbstract ? typeof(List<>).MakeGenericType(elementType) : targetContainerType);

    private class DecimalPreservingJTokenReader : global::Newtonsoft.Json.Linq.JTokenReader
    {
        public DecimalPreservingJTokenReader(global::Newtonsoft.Json.Linq.JToken token) : base(token)
        {
        }

        public override decimal? ReadAsDecimal()
        {
            var value = base.ReadAsDecimal();
            var jValue = CurrentToken as global::Newtonsoft.Json.Linq.JValue;
            decimal decimalValue;
            if (value == null || jValue == null || !GraphQlQueryHelper.TryConvertToDecimal(jValue.Value, out decimalValue))
                return value;

            SetToken(global::Newtonsoft.Json.JsonToken.Float, decimalValue, false);
            return decimalValue;
        }
    }
}
#endif

#if !GRAPHQL_GENERATOR_DISABLE_SYSTEM_TEXT_JSON
public class QueryBuilderParameterSystemTextJsonConverter<T> : global::System.Text.Json.Serialization.JsonConverter<QueryBuilderParameter<T>>
{
    public override QueryBuilderParameter<T> Read(ref global::System.Text.Json.Utf8JsonReader reader, global::System.Type typeToConvert, global::System.Text.Json.JsonSerializerOptions options) =>
        (QueryBuilderParameter<T>)global::System.Text.Json.JsonSerializer.Deserialize<T>(ref reader, options);

    public override void Write(global::System.Text.Json.Utf8JsonWriter writer, QueryBuilderParameter<T> value, global::System.Text.Json.JsonSerializerOptions options) =>
        global::System.Text.Json.JsonSerializer.Serialize(writer, value.Value, options);
}

public class GraphQlInterfaceSystemTextJsonConverter : global::System.Text.Json.Serialization.JsonConverterFactory
{
    private const string FieldNameType = "__typename";

    public override bool CanConvert(global::System.Type objectType) => objectType.IsInterface;

    public override global::System.Text.Json.Serialization.JsonConverter CreateConverter(global::System.Type typeToConvert, global::System.Text.Json.JsonSerializerOptions options) =>
        (global::System.Text.Json.Serialization.JsonConverter)Activator.CreateInstance(typeof(GraphQlInterfaceConverter<>).MakeGenericType(typeToConvert));

    private class GraphQlInterfaceConverter<T> : global::System.Text.Json.Serialization.JsonConverter<T> where T : class
    {
        public override T Read(ref global::System.Text.Json.Utf8JsonReader reader, global::System.Type typeToConvert, global::System.Text.Json.JsonSerializerOptions options)
        {
            using (var jsonDocument = global::System.Text.Json.JsonDocument.ParseValue(ref reader))
            {
                if (jsonDocument.RootElement.ValueKind != global::System.Text.Json.JsonValueKind.Object)
                    throw new global::System.Text.Json.JsonException($"unrecognized JSON value kind: {jsonDocument.RootElement.ValueKind}");

                if (!jsonDocument.RootElement.TryGetProperty(FieldNameType, out var typeNameElement) || typeNameElement.ValueKind != global::System.Text.Json.JsonValueKind.String)
                    throw new global::System.Text.Json.JsonException($"\"{typeof(GraphQlInterfaceSystemTextJsonConverter).FullName}\" requires JSON object to contain \"{FieldNameType}\" field with type name");

                var typeName = typeNameElement.GetString();
                if (!GraphQlObjectTypeAttribute.InterfaceTypeMapping.TryGetValue(typeName, out var type))
                    throw new global::System.Text.Json.JsonException($"type \"{typeName}\" not found");

                return (T)global::System.Text.Json.JsonSerializer.Deserialize(jsonDocument.RootElement, type, options);
            }
        }

        public override void Write(global::System.Text.Json.Utf8JsonWriter writer, T value, global::System.Text.Json.JsonSerializerOptions options) =>
            global::System.Text.Json.JsonSerializer.Serialize(writer, value, value.GetType(), options);
    }
}

public class StringEnumSystemTextJsonConverter : global::System.Text.Json.Serialization.JsonConverterFactory
{
    public override bool CanConvert(global::System.Type objectType) => objectType.IsEnum;

    public override global::System.Text.Json.Serialization.JsonConverter CreateConverter(global::System.Type typeToConvert, global::System.Text.Json.JsonSerializerOptions options) =>
        (global::System.Text.Json.Serialization.JsonConverter)Activator.CreateInstance(typeof(StringEnumConverter<>).MakeGenericType(typeToConvert));

    private class StringEnumConverter<T> : global::System.Text.Json.Serialization.JsonConverter<T> where T : struct, Enum
    {
        private static readonly Dictionary<string, T> DeserializationMapping = new Dictionary<string, T>();
        private static readonly Dictionary<T, string> SerializationMapping = new Dictionary<T, string>();

        static StringEnumConverter()
        {
            foreach (var field in typeof(T).GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                var value = (T)field.GetValue(null);
                var enumMemberAttribute = (EnumMemberAttribute)field.GetCustomAttribute(typeof(EnumMemberAttribute));
                var serializedValue = enumMemberAttribute?.Value ?? field.Name;
                DeserializationMapping[serializedValue] = value;
                SerializationMapping[value] = serializedValue;
            }
        }

        public override T Read(ref global::System.Text.Json.Utf8JsonReader reader, global::System.Type typeToConvert, global::System.Text.Json.JsonSerializerOptions options)
        {
            if (reader.TokenType != global::System.Text.Json.JsonTokenType.String)
                throw new global::System.Text.Json.JsonException($"unexpected token type: {reader.TokenType}; expected enum string value");

            var stringValue = reader.GetString();
            if (DeserializationMapping.TryGetValue(stringValue, out var value))
                return value;

            foreach (var kvp in DeserializationMapping)
                if (String.Equals(kvp.Key, stringValue, StringComparison.OrdinalIgnoreCase))
                    return kvp.Value;

            throw new global::System.Text.Json.JsonException($"value \"{stringValue}\" not defined in enum \"{typeof(T).FullName}\"");
        }

        public override void Write(global::System.Text.Json.Utf8JsonWriter writer, T value, global::System.Text.Json.JsonSerializerOptions options) =>
            writer.WriteStringValue(SerializationMapping.TryGetValue(value, out var serializedValue) ? serializedValue : value.ToString());
    }
}
#endif

internal static class GraphQlQueryHelper
{
    private static readonly Regex RegexGraphQlIdentifier = new Regex(@"^[_A-Za-z][_0-9A-Za-z]*$", RegexOptions.Compiled);
    private static readonly Regex RegexEscapeGraphQlString = new Regex(@"[\\\""/\b\f\n\r\t]", RegexOptions.Compiled);
    private static readonly global::System.Type HalfType = global::System.Type.GetType("System.Half");

    public static string GetIndentation(int level, byte indentationSize)
    {
        return new String(' ', level * indentationSize);
    }

    public static string EscapeGraphQlStringValue(string value)
    {
        return RegexEscapeGraphQlString.Replace(value, m => $@"\{GetEscapeSequence(m.Value)}");
    }

    private static string GetEscapeSequence(string input)
    {
        switch (input)
        {
            case "\\":
                return "\\";
            case "\"":
                return "\"";
            case "/":
                return "/";
            case "\b":
                return "b";
            case "\f":
                return "f";
            case "\n":
                return "n";
            case "\r":
                return "r";
            case "\t":
                return "t";
            default:
                throw new InvalidOperationException($"invalid character: {input}");
        }
    }

    public static string BuildArgumentValue(object value, string formatMask, GraphQlBuilderOptions options, int level)
    {
        if (value is QueryBuilderParameter parameter)
            return BuildParameter(parameter, formatMask, options, level);

        var serializer = options.ArgumentBuilder ?? DefaultGraphQlArgumentBuilder.Instance;
        if (serializer.TryBuild(new GraphQlArgumentBuilderContext { Value = value, FormatMask = formatMask, Options = options, Level = level }, out var serializedValue))
            return serializedValue;

        if (value is null)
            return "null";

        var enumerable = value as IEnumerable;
        if (!String.IsNullOrEmpty(formatMask) && enumerable == null)
            return
                value is IFormattable formattable
                    ? $"\"{EscapeGraphQlStringValue(formattable.ToString(formatMask, CultureInfo.InvariantCulture))}\""
                    : throw new ArgumentException($"Value must implement {nameof(IFormattable)} interface to use a format mask. ", nameof(value));

        if (value is Enum @enum)
            return ConvertEnumToString(@enum);

        if (value is bool @bool)
            return @bool ? "true" : "false";

        if (value is DateTime dateTime)
            return $"\"{dateTime.ToString("O")}\"";

        if (value is DateTimeOffset dateTimeOffset)
            return $"\"{dateTimeOffset.ToString("O")}\"";

        if (value is IGraphQlInputObject inputObject)
            return BuildInputObject(inputObject, options, level + 2);

        if (value is Guid)
            return $"\"{value}\"";

        if (value is String @string)
            return $"\"{EscapeGraphQlStringValue(@string)}\"";

        if (enumerable != null)
            return BuildEnumerableArgument(enumerable, formatMask, options, level, '[', ']');

        if (value is sbyte || value is byte || value is short || value is ushort || value is int || value is uint || value is long || value is ulong || value is float || value is double || value is decimal || value.GetType() == HalfType)
            return Convert.ToString(value, CultureInfo.InvariantCulture);

        var argumentValue = EscapeGraphQlStringValue(Convert.ToString(value, CultureInfo.InvariantCulture));
        return $"\"{argumentValue}\"";
    }

    internal static string BuildParameter(QueryBuilderParameter parameter, string formatMask, GraphQlBuilderOptions options, int level)
    {
        if (parameter.Name == null)
            return BuildArgumentValue(parameter.Value, formatMask, options, level);

        return $"${parameter.Name}";
    }

    internal static IEnumerable<QueryBuilderArgumentInfo> GetVariableArguments(object value, string formatMask)
    {
        if (value is QueryBuilderParameter parameter)
            return
                parameter.Name == null
                    ? GetVariableArguments(parameter.Value, formatMask)
                    : new[] { new QueryBuilderArgumentInfo { ArgumentValue = parameter, FormatMask = formatMask } };

        if (value is IGraphQlInputObject inputObject)
            return inputObject.GetPropertyValues().SelectMany(p => GetVariableArguments(p.Value, p.FormatMask));

        return
            value is IEnumerable enumerable && !(value is string)
                ? enumerable.Cast<object>().SelectMany(v => GetVariableArguments(v, formatMask))
                : Enumerable.Empty<QueryBuilderArgumentInfo>();
    }

    public static string BuildEnumerableArgument(IEnumerable enumerable, string formatMask, GraphQlBuilderOptions options, int level, char openingSymbol, char closingSymbol)
    {
        var builder = new StringBuilder();
        builder.Append(openingSymbol);
        var delimiter = String.Empty;
        foreach (var item in enumerable)
        {
            builder.Append(delimiter);

            if (options.Formatting == Formatting.Indented)
            {
                builder.AppendLine();
                builder.Append(GetIndentation(level + 1, options.IndentationSize));
            }

            builder.Append(BuildArgumentValue(item, formatMask, options, level));
            delimiter = ",";
        }

        builder.Append(closingSymbol);
        return builder.ToString();
    }

    public static string BuildInputObject(IGraphQlInputObject inputObject, GraphQlBuilderOptions options, int level)
    {
        var builder = new StringBuilder();
        builder.Append("{");

        var isIndentedFormatting = options.Formatting == Formatting.Indented;
        string valueSeparator;
        if (isIndentedFormatting)
        {
            builder.AppendLine();
            valueSeparator = ": ";
        }
        else
            valueSeparator = ":";

        var separator = String.Empty;
        foreach (var propertyValue in inputObject.GetPropertyValues())
        {
            builder.Append(isIndentedFormatting ? GetIndentation(level, options.IndentationSize) : separator);
            builder.Append(propertyValue.Name);
            builder.Append(valueSeparator);
            builder.Append(BuildArgumentValue(propertyValue.Value, propertyValue.FormatMask, options, level));

            separator = ",";

            if (isIndentedFormatting)
                builder.AppendLine();
        }

        if (isIndentedFormatting)
            builder.Append(GetIndentation(level - 1, options.IndentationSize));

        builder.Append("}");

        return builder.ToString();
    }

    public static string BuildDirective(GraphQlDirective directive, GraphQlBuilderOptions options, int level)
    {
        if (directive == null)
            return String.Empty;

        var isIndentedFormatting = options.Formatting == Formatting.Indented;
        var indentationSpace = isIndentedFormatting ? " " : String.Empty;
        var builder = new StringBuilder();
        builder.Append(indentationSpace);
        builder.Append("@");
        builder.Append(directive.Name);

        if (!directive.Arguments.Any())
            return builder.ToString();

        builder.Append("(");

        string separator = null;
        foreach (var argument in directive.Arguments)
        {
            builder.Append(separator);
            builder.Append(argument.ArgumentName);
            builder.Append(":");
            builder.Append(indentationSpace);
            builder.Append(BuildParameter(argument.ArgumentValue, argument.FormatMask, options, level));

            separator = isIndentedFormatting ? ", " : ",";
        }

        builder.Append(")");
        return builder.ToString();
    }

    public static void ValidateGraphQlIdentifier(string name, string identifier)
    {
        if (identifier != null && !RegexGraphQlIdentifier.IsMatch(identifier))
            throw new ArgumentException("value must match " + RegexGraphQlIdentifier, name);
    }

    public static bool TryConvertToDecimal(object value, out decimal result)
    {
        result = 0;
        return (value is double || value is float) && Decimal.TryParse(((IFormattable)value).ToString("R", CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture, out result);
    }

    private static string ConvertEnumToString(Enum @enum)
    {
        var enumMember = @enum.GetType().GetField(@enum.ToString());
        if (enumMember == null)
            throw new InvalidOperationException("enum member resolution failed");

        var enumMemberAttribute = (EnumMemberAttribute)enumMember.GetCustomAttribute(typeof(EnumMemberAttribute));

        return enumMemberAttribute == null
            ? @enum.ToString()
            : enumMemberAttribute.Value;
    }
}

public interface IGraphQlArgumentBuilder
{
    bool TryBuild(GraphQlArgumentBuilderContext context, out string graphQlString);
}

public class GraphQlArgumentBuilderContext
{
    public object Value { get; set; }
    public string FormatMask { get; set; }
    public GraphQlBuilderOptions Options { get; set; }
    public int Level { get; set; }
}

public class DefaultGraphQlArgumentBuilder : IGraphQlArgumentBuilder
{
    private static readonly Regex RegexWhiteSpace = new Regex(@"\s", RegexOptions.Compiled);

    public static readonly DefaultGraphQlArgumentBuilder Instance = new DefaultGraphQlArgumentBuilder();

    public bool TryBuild(GraphQlArgumentBuilderContext context, out string graphQlString)
    {
        var dictionary = GetDictionary(context.Value);
        if (dictionary != null)
        {
            var entries = dictionary.Keys.Cast<object>().Select(key => new DictionaryEntry(key, dictionary[key]));
            graphQlString = GraphQlQueryHelper.BuildEnumerableArgument(entries, null, context.Options, context.Level + 1, '{', '}');
            return true;
        }

        if (context.Value is DictionaryEntry dictionaryEntry)
        {
            graphQlString = BuildJsonPropertyArgument(dictionaryEntry.Key.ToString(), dictionaryEntry.Value, context);
            return true;
        }

#if !GRAPHQL_GENERATOR_DISABLE_NEWTONSOFT_JSON
        if (context.Value is global::Newtonsoft.Json.Linq.JValue jValue)
        {
            switch (jValue.Type)
            {
                case global::Newtonsoft.Json.Linq.JTokenType.Null:
                    graphQlString = "null";
                    return true;

                case global::Newtonsoft.Json.Linq.JTokenType.Integer:
                case global::Newtonsoft.Json.Linq.JTokenType.Float:
                case global::Newtonsoft.Json.Linq.JTokenType.Boolean:
                    graphQlString = GraphQlQueryHelper.BuildArgumentValue(jValue.Value, null, context.Options, context.Level);
                    return true;

                case global::Newtonsoft.Json.Linq.JTokenType.String:
                    graphQlString = $"\"{GraphQlQueryHelper.EscapeGraphQlStringValue((string)jValue.Value)}\"";
                    return true;

                default:
                    graphQlString = jValue.ToString(global::Newtonsoft.Json.Formatting.None);
                    return true;
            }
        }

        if (context.Value is global::Newtonsoft.Json.Linq.JProperty jProperty)
        {
            graphQlString = BuildJsonPropertyArgument(jProperty.Name, jProperty.Value, context);
            return true;
        }

        if (context.Value is global::Newtonsoft.Json.Linq.JObject jObject)
        {
            graphQlString = GraphQlQueryHelper.BuildEnumerableArgument(jObject, null, context.Options, context.Level + 1, '{', '}');
            return true;
        }
#endif

#if !GRAPHQL_GENERATOR_DISABLE_SYSTEM_TEXT_JSON
        if (context.Value is global::System.Text.Json.JsonDocument jsonDocument)
        {
            graphQlString = GraphQlQueryHelper.BuildArgumentValue(jsonDocument.RootElement, null, context.Options, context.Level);
            return true;
        }

        if (context.Value is global::System.Text.Json.Nodes.JsonNode jsonNode)
        {
            graphQlString = GraphQlQueryHelper.BuildArgumentValue(global::System.Text.Json.JsonSerializer.SerializeToElement(jsonNode), null, context.Options, context.Level);
            return true;
        }

        if (context.Value is global::System.Text.Json.JsonElement jsonElement)
        {
            switch (jsonElement.ValueKind)
            {
                case global::System.Text.Json.JsonValueKind.Null:
                case global::System.Text.Json.JsonValueKind.Undefined:
                    graphQlString = "null";
                    return true;

                case global::System.Text.Json.JsonValueKind.Number:
                    graphQlString = jsonElement.GetRawText();
                    return true;

                case global::System.Text.Json.JsonValueKind.True:
                    graphQlString = "true";
                    return true;

                case global::System.Text.Json.JsonValueKind.False:
                    graphQlString = "false";
                    return true;

                case global::System.Text.Json.JsonValueKind.String:
                    graphQlString = $"\"{GraphQlQueryHelper.EscapeGraphQlStringValue(jsonElement.GetString())}\"";
                    return true;

                case global::System.Text.Json.JsonValueKind.Object:
                    graphQlString = GraphQlQueryHelper.BuildEnumerableArgument(jsonElement.EnumerateObject(), null, context.Options, context.Level + 1, '{', '}');
                    return true;

                case global::System.Text.Json.JsonValueKind.Array:
                    graphQlString = GraphQlQueryHelper.BuildEnumerableArgument(jsonElement.EnumerateArray(), null, context.Options, context.Level, '[', ']');
                    return true;
            }
        }

        if (context.Value is global::System.Text.Json.JsonProperty jsonProperty)
        {
            graphQlString = BuildJsonPropertyArgument(jsonProperty.Name, jsonProperty.Value, context);
            return true;
        }
#endif

        graphQlString = null;
        return false;
    }

    private static IDictionary GetDictionary(object value)
    {
        if (value is IDictionary dictionary)
            return dictionary;

        if (value is IDictionary<string, object> expandoObject)
            return new Dictionary<string, object>(expandoObject);

        if (value == null || value is IEnumerable || !value.GetType().Name.Contains("AnonymousType"))
            return null;

        return value.GetType().GetProperties().ToDictionary(p => p.Name, p => p.GetValue(value));
    }

    private static string BuildJsonPropertyArgument(string propertyName, object propertyValue, GraphQlArgumentBuilderContext context)
    {
        if (RegexWhiteSpace.IsMatch(propertyName))
            throw new ArgumentException($"JSON object keys used as GraphQL arguments must not contain whitespace; key: {propertyName}");

        return $"{propertyName}:{(context.Options.Formatting == Formatting.Indented ? " " : null)}{GraphQlQueryHelper.BuildArgumentValue(propertyValue, null, context.Options, context.Level)}";
    }
}

internal struct InputPropertyInfo
{
    public string Name { get; set; }
    public object Value { get; set; }
    public string FormatMask { get; set; }
}

internal interface IGraphQlInputObject
{
    IEnumerable<InputPropertyInfo> GetPropertyValues();
}

public interface IGraphQlQueryBuilder
{
    void Clear();
    void IncludeAllFields();
    string Build(Formatting formatting = Formatting.None, byte indentationSize = 2);
}

public struct QueryBuilderArgumentInfo
{
    public string ArgumentName { get; set; }
    public QueryBuilderParameter ArgumentValue { get; set; }
    public string FormatMask { get; set; }
}

public abstract class QueryBuilderParameter
{
    private string _name;

    internal string GraphQlTypeName { get; }
    internal bool IsRequired { get; set; }
    internal object Value { get; set; }
    internal string FormatMask { get; set; }

    public string Name
    {
        get => _name;
        set
        {
            GraphQlQueryHelper.ValidateGraphQlIdentifier(nameof(Name), value);
            _name = value;
        }
    }

    protected QueryBuilderParameter(string name, string graphQlTypeName, object value)
    {
        Name = name?.Trim();
        GraphQlTypeName = graphQlTypeName?.Replace(" ", null).Replace("\t", null).Replace("\n", null).Replace("\r", null);
        Value = value;
    }

    protected QueryBuilderParameter(object value) => Value = value;
}

public class QueryBuilderParameter<T> : QueryBuilderParameter
{
    public new T Value
    {
        get => base.Value == null ? default : (T)base.Value;
        set => base.Value = value;
    }

    protected QueryBuilderParameter(string name, string graphQlTypeName, T value) : base(name, graphQlTypeName, value)
    {
        EnsureGraphQlTypeName(graphQlTypeName);
    }

    protected QueryBuilderParameter(string name, string graphQlTypeName) : base(name, graphQlTypeName, null)
    {
        EnsureGraphQlTypeName(graphQlTypeName);
    }

    private QueryBuilderParameter(T value) : base(value)
    {
    }

    public void ResetValue() => base.Value = null;

    public static implicit operator QueryBuilderParameter<T>(T value) => new QueryBuilderParameter<T>(value);

    public static implicit operator T(QueryBuilderParameter<T> parameter) => parameter == null ? default : parameter.Value;

    private static void EnsureGraphQlTypeName(string graphQlTypeName)
    {
        if (String.IsNullOrWhiteSpace(graphQlTypeName))
            throw new ArgumentException("value required", nameof(graphQlTypeName));
    }
}

public class GraphQlQueryParameter<T> : QueryBuilderParameter<T>
{
    public new string FormatMask
    {
        get => base.FormatMask;
        set => base.FormatMask =
            IsFormattable(typeof(T))
                ? value
                : throw new InvalidOperationException($"Value must be of {nameof(IFormattable)} type. ");
    }

    public GraphQlQueryParameter(string name, string graphQlTypeName = null)
        : base(name, graphQlTypeName ?? GetGraphQlTypeName(typeof(T)))
    {
        IsRequired = graphQlTypeName == null && !IsNullable(typeof(T));
    }

    public GraphQlQueryParameter(string name, string graphQlTypeName, T defaultValue)
        : base(name, graphQlTypeName, defaultValue)
    {
    }

    public GraphQlQueryParameter(string name, T defaultValue, bool isNullable = true)
        : base(name, GetGraphQlTypeName(typeof(T), isNullable), defaultValue)
    {
    }

    private static bool IsFormattable(global::System.Type valueType)
    {
        if (valueType.IsArray)
            return IsFormattable(valueType.GetElementType());

        if (valueType.IsGenericType)
            return IsFormattable(valueType.GetGenericArguments()[0]);

        return typeof(IFormattable).IsAssignableFrom(valueType);
    }

    private static bool IsNullable(global::System.Type valueType) =>
        !valueType.IsValueType || Nullable.GetUnderlyingType(valueType) != null;

    private static string GetGraphQlTypeName(global::System.Type valueType, bool isNullable)
    {
        var graphQlTypeName = GetGraphQlTypeName(valueType);
        if (!isNullable && graphQlTypeName != null)
            graphQlTypeName += "!";

        return graphQlTypeName;
    }

    private static string GetGraphQlTypeName(global::System.Type valueType)
    {
        valueType = Nullable.GetUnderlyingType(valueType) ?? valueType;

        if (valueType.IsArray)
        {
            var arrayItemType = GetGraphQlTypeName(valueType.GetElementType(), IsNullable(valueType.GetElementType()));
            return arrayItemType == null ? null : "[" + arrayItemType + "]";
        }

        if (typeof(IEnumerable).IsAssignableFrom(valueType))
        {
            var genericArguments = valueType.GetGenericArguments();
            if (genericArguments.Length == 1)
            {
                var listItemType = GetGraphQlTypeName(genericArguments[0], IsNullable(genericArguments[0]));
                return listItemType == null ? null : "[" + listItemType + "]";
            }
        }

        if (GraphQlTypes.ReverseMapping.TryGetValue(valueType, out var graphQlTypeName))
            return graphQlTypeName;

        if (valueType == typeof(string))
            return "String";

        return GetValueTypeGraphQlTypeName(valueType);
    }

    private static string GetValueTypeGraphQlTypeName(global::System.Type valueType)
    {
        if (valueType == typeof(bool))
            return "Boolean";

        if (valueType == typeof(float) || valueType == typeof(double) || valueType == typeof(decimal))
            return "Float";

        if (valueType == typeof(Guid))
            return "ID";

        if (valueType == typeof(sbyte) || valueType == typeof(byte) || valueType == typeof(short) || valueType == typeof(ushort) || valueType == typeof(int) || valueType == typeof(uint) ||
            valueType == typeof(long) || valueType == typeof(ulong))
            return "Int";

        return null;
    }
}

public abstract class GraphQlDirective
{
    private readonly Dictionary<string, QueryBuilderArgumentInfo> _arguments = new Dictionary<string, QueryBuilderArgumentInfo>();

    internal IEnumerable<QueryBuilderArgumentInfo> Arguments => _arguments.Values;

    public string Name { get; }

    protected GraphQlDirective(string name)
    {
        GraphQlQueryHelper.ValidateGraphQlIdentifier(nameof(name), name);
        Name = name;
    }

    protected void AddArgument(string name, QueryBuilderParameter value, string formatMask = null)
    {
        if (value != null)
            _arguments[name] = new QueryBuilderArgumentInfo { ArgumentName = name, ArgumentValue = value, FormatMask = formatMask };
    }
}

public class GraphQlBuilderOptions
{
    public Formatting Formatting { get; set; }
    public byte IndentationSize { get; set; } = 2;
    public IGraphQlArgumentBuilder ArgumentBuilder { get; set; }
}

public abstract partial class GraphQlQueryBuilder : IGraphQlQueryBuilder
{
    private readonly Dictionary<string, GraphQlFieldCriteria> _fieldCriteria = new Dictionary<string, GraphQlFieldCriteria>();

    private readonly string _operationType;
    private readonly string _operationName;
    private Dictionary<string, GraphQlFragmentCriteria> _fragments;
    private List<QueryBuilderArgumentInfo> _queryParameters;

    protected abstract string TypeName { get; }

    public abstract IReadOnlyList<GraphQlFieldMetadata> AllFields { get; }

    protected GraphQlQueryBuilder(string operationType, string operationName)
    {
        GraphQlQueryHelper.ValidateGraphQlIdentifier(nameof(operationName), operationName);
        _operationType = operationType;
        _operationName = operationName;
    }

    public virtual void Clear()
    {
        var isTypeNameIncluded = _fieldCriteria.ContainsKey("__typename");

        _fieldCriteria.Clear();
        _fragments?.Clear();
        _queryParameters?.Clear();

        if (isTypeNameIncluded)
            IncludeScalarField("__typename", null, null, null);
    }

    void IGraphQlQueryBuilder.IncludeAllFields()
    {
        IncludeAllFields();
    }

    public string Build(Formatting formatting = Formatting.None, byte indentationSize = 2)
    {
        return Build(new GraphQlBuilderOptions { Formatting = formatting, IndentationSize = indentationSize });
    }

    public string Build(GraphQlBuilderOptions options)
    {
        return Build(options, 1);
    }

    protected void IncludeAllFields()
    {
        IncludeFields(AllFields.Where(f => !f.RequiresParameters));
    }

    protected virtual string Build(GraphQlBuilderOptions options, int level)
    {
        var isIndentedFormatting = options.Formatting == Formatting.Indented;
        var separator = String.Empty;
        var indentationSpace = isIndentedFormatting ? " " : String.Empty;
        var builder = new StringBuilder();

        BuildOperationSignature(builder, options, indentationSpace, level);

        if (builder.Length > 0 || level > 1)
            builder.Append(indentationSpace);

        builder.Append("{");

        if (isIndentedFormatting)
            builder.AppendLine();

        separator = String.Empty;

        foreach (var criteria in GetFieldCriteria())
        {
            var fieldCriteria = criteria.Build(options, level);
            if (isIndentedFormatting)
                builder.AppendLine(fieldCriteria);
            else if (!String.IsNullOrEmpty(fieldCriteria))
            {
                builder.Append(separator);
                builder.Append(fieldCriteria);
            }

            separator = ",";
        }

        if (isIndentedFormatting)
            builder.Append(GraphQlQueryHelper.GetIndentation(level - 1, options.IndentationSize));

        builder.Append("}");

        return builder.ToString();
    }

    private void BuildOperationSignature(StringBuilder builder, GraphQlBuilderOptions options, string indentationSpace, int level)
    {
        if (String.IsNullOrEmpty(_operationType))
            return;

        builder.Append(_operationType);

        if (!String.IsNullOrEmpty(_operationName))
        {
            builder.Append(" ");
            builder.Append(_operationName);
        }

        if (_queryParameters?.Count > 0)
        {
            builder.Append(indentationSpace);
            builder.Append("(");

            var separator = String.Empty;
            var isIndentedFormatting = options.Formatting == Formatting.Indented;

            foreach (var queryParameterInfo in _queryParameters)
            {
                if (isIndentedFormatting)
                {
                    builder.AppendLine(separator);
                    builder.Append(GraphQlQueryHelper.GetIndentation(level, options.IndentationSize));
                }
                else
                    builder.Append(separator);

                builder.Append("$");
                builder.Append(queryParameterInfo.ArgumentValue.Name);
                builder.Append(":");
                builder.Append(indentationSpace);

                builder.Append(queryParameterInfo.ArgumentValue.GraphQlTypeName);

                if (!queryParameterInfo.ArgumentValue.GraphQlTypeName.EndsWith("!") && queryParameterInfo.ArgumentValue.Value != null)
                {
                    builder.Append(indentationSpace);
                    builder.Append("=");
                    builder.Append(indentationSpace);
                    builder.Append(GraphQlQueryHelper.BuildArgumentValue(queryParameterInfo.ArgumentValue.Value, GetFormatMask(queryParameterInfo.ArgumentValue), options, 0));
                }
                else if (queryParameterInfo.ArgumentValue.IsRequired)
                    builder.Append("!");

                if (!isIndentedFormatting)
                    separator = ",";
            }

            builder.Append(")");
        }
    }

    protected void IncludeScalarField(string fieldName, string alias, IList<QueryBuilderArgumentInfo> args, GraphQlDirective[] directives)
    {
        _fieldCriteria[alias ?? fieldName] = new GraphQlScalarFieldCriteria(fieldName, alias, args, directives);
    }

    protected void IncludeObjectField(string fieldName, string alias, GraphQlQueryBuilder objectFieldQueryBuilder, IList<QueryBuilderArgumentInfo> args, GraphQlDirective[] directives)
    {
        _fieldCriteria[alias ?? fieldName] = new GraphQlObjectFieldCriteria(fieldName, alias, objectFieldQueryBuilder, args, directives);
    }

    protected void IncludeFragment(GraphQlQueryBuilder objectFieldQueryBuilder, GraphQlDirective[] directives)
    {
        _fragments = _fragments ?? new Dictionary<string, GraphQlFragmentCriteria>();
        _fragments[objectFieldQueryBuilder.TypeName] = new GraphQlFragmentCriteria(objectFieldQueryBuilder, directives);
    }

    protected void ExcludeField(string fieldName, string alias = null)
    {
        if (fieldName == null)
            throw new ArgumentNullException(nameof(fieldName));

        _fieldCriteria.Remove(alias ?? fieldName);
    }

    protected void IncludeFields(IEnumerable<GraphQlFieldMetadata> fields)
    {
        IncludeFields(fields, 0, new Dictionary<global::System.Type, int>());
    }

    private void IncludeFields(IEnumerable<GraphQlFieldMetadata> fields, int level, Dictionary<global::System.Type, int> parentTypeLevel)
    {
        global::System.Type builderType = null;

        foreach (var field in fields)
        {
            if (field.QueryBuilderType == null)
                IncludeScalarField(field.Name, field.DefaultAlias, null, null);
            else
            {
                int parentLevel;
                if (_operationType != null && GetType() == field.QueryBuilderType ||
                    parentTypeLevel.TryGetValue(field.QueryBuilderType, out parentLevel) && parentLevel < level)
                    continue;

                if (builderType == null)
                {
                    builderType = GetType();
                    parentLevel = parentTypeLevel.TryGetValue(builderType, out parentLevel) ? parentLevel : level;
                    parentTypeLevel[builderType] = Math.Min(level, parentLevel);
                }

                var queryBuilder = InitializeChildQueryBuilder(field.QueryBuilderType, level, parentTypeLevel);

                foreach (var includeFragmentMethod in field.QueryBuilderType.GetMethods().Where(IsIncludeFragmentMethod))
                {
                    var includeFragmentParameterInfo = includeFragmentMethod.GetParameters();
                    var includeFragmentQueryBuilderType = includeFragmentParameterInfo[0].ParameterType;
                    if (includeFragmentQueryBuilderType == builderType || parentTypeLevel.TryGetValue(includeFragmentQueryBuilderType, out parentLevel) && parentLevel < level)
                        continue;

                    var includeFragmentParameters = new object[includeFragmentParameterInfo.Length];
                    includeFragmentParameters[0] = InitializeChildQueryBuilder(includeFragmentQueryBuilderType, level, parentTypeLevel);
                    includeFragmentMethod.Invoke(queryBuilder, includeFragmentParameters);
                }

                if (queryBuilder._fieldCriteria.Count > 0 || queryBuilder._fragments != null)
                    IncludeObjectField(field.Name, field.DefaultAlias, queryBuilder, null, null);
            }
        }
    }

    private static GraphQlQueryBuilder InitializeChildQueryBuilder(global::System.Type queryBuilderType, int level, Dictionary<global::System.Type, int> parentTypeLevel)
    {
        var queryBuilder = (GraphQlQueryBuilder)Activator.CreateInstance(queryBuilderType);
        queryBuilder.IncludeFields(
            queryBuilder.AllFields.Where(f => !f.RequiresParameters),
            level + 1,
            parentTypeLevel);

        return queryBuilder;
    }

    private static bool IsIncludeFragmentMethod(MethodInfo methodInfo)
    {
        if (!methodInfo.Name.StartsWith("With") || !methodInfo.Name.EndsWith("Fragment"))
            return false;

        var parameters = methodInfo.GetParameters();
        return parameters.Count(p => !p.IsOptional) == 1 && parameters[0].ParameterType.IsSubclassOf(typeof(GraphQlQueryBuilder));
    }

    protected void AddParameter<T>(GraphQlQueryParameter<T> parameter)
    {
        if (_queryParameters == null)
            _queryParameters = new List<QueryBuilderArgumentInfo>();

        _queryParameters.Add(new QueryBuilderArgumentInfo { ArgumentValue = parameter });
    }

    private string GetFormatMask(QueryBuilderParameter parameter) =>
        parameter.FormatMask ?? GetVariableArguments().FirstOrDefault(a => a.ArgumentValue.Name == parameter.Name && a.FormatMask != null).FormatMask;

    private IEnumerable<QueryBuilderArgumentInfo> GetVariableArguments() =>
        GetFieldCriteria().SelectMany(c => c.GetVariableArguments());

    private IEnumerable<GraphQlFieldCriteria> GetFieldCriteria() =>
        _fieldCriteria.Values.Concat(_fragments?.Values ?? Enumerable.Empty<GraphQlFieldCriteria>());

    private abstract class GraphQlFieldCriteria
    {
        private readonly IList<QueryBuilderArgumentInfo> _args;
        private readonly GraphQlDirective[] _directives;

        protected readonly string FieldName;
        protected readonly string Alias;

        protected static string GetIndentation(Formatting formatting, int level, byte indentationSize) =>
            formatting == Formatting.Indented ? GraphQlQueryHelper.GetIndentation(level, indentationSize) : null;

        protected GraphQlFieldCriteria(string fieldName, string alias, IList<QueryBuilderArgumentInfo> args, GraphQlDirective[] directives)
        {
            GraphQlQueryHelper.ValidateGraphQlIdentifier(nameof(alias), alias);
            FieldName = fieldName;
            Alias = alias;
            _args = args;
            _directives = directives;
        }

        public abstract string Build(GraphQlBuilderOptions options, int level);

        public virtual IEnumerable<QueryBuilderArgumentInfo> GetVariableArguments() =>
            (_args ?? Enumerable.Empty<QueryBuilderArgumentInfo>())
            .Concat(_directives?.Where(d => d != null).SelectMany(d => d.Arguments) ?? Enumerable.Empty<QueryBuilderArgumentInfo>())
            .SelectMany(a => GraphQlQueryHelper.GetVariableArguments(a.ArgumentValue, a.FormatMask));

        protected string BuildArgumentClause(GraphQlBuilderOptions options, int level)
        {
            var separator = options.Formatting == Formatting.Indented ? " " : null;
            var argumentCount = _args?.Count ?? 0;
            if (argumentCount == 0)
                return String.Empty;

            var arguments =
                _args.Select(
                    a => $"{a.ArgumentName}:{separator}{GraphQlQueryHelper.BuildParameter(a.ArgumentValue, a.FormatMask, options, level)}");

            return $"({String.Join($",{separator}", arguments)})";
        }

        protected string BuildDirectiveClause(GraphQlBuilderOptions options, int level) =>
            _directives == null ? null : String.Concat(_directives.Select(d => d == null ? null : GraphQlQueryHelper.BuildDirective(d, options, level)));

        protected static string BuildAliasPrefix(string alias, Formatting formatting)
        {
            var separator = formatting == Formatting.Indented ? " " : String.Empty;
            return String.IsNullOrWhiteSpace(alias) ? null : $"{alias}:{separator}";
        }
    }

    private class GraphQlScalarFieldCriteria : GraphQlFieldCriteria
    {
        public GraphQlScalarFieldCriteria(string fieldName, string alias, IList<QueryBuilderArgumentInfo> args, GraphQlDirective[] directives)
            : base(fieldName, alias, args, directives)
        {
        }

        public override string Build(GraphQlBuilderOptions options, int level) =>
            GetIndentation(options.Formatting, level, options.IndentationSize) +
            BuildAliasPrefix(Alias, options.Formatting) +
            FieldName +
            BuildArgumentClause(options, level) +
            BuildDirectiveClause(options, level);
    }

    private class GraphQlObjectFieldCriteria : GraphQlFieldCriteria
    {
        private readonly GraphQlQueryBuilder _objectQueryBuilder;

        public GraphQlObjectFieldCriteria(string fieldName, string alias, GraphQlQueryBuilder objectQueryBuilder, IList<QueryBuilderArgumentInfo> args, GraphQlDirective[] directives)
            : base(fieldName, alias, args, directives)
        {
            _objectQueryBuilder = objectQueryBuilder;
        }

        public override IEnumerable<QueryBuilderArgumentInfo> GetVariableArguments() =>
            base.GetVariableArguments().Concat(_objectQueryBuilder.GetVariableArguments());

        public override string Build(GraphQlBuilderOptions options, int level) =>
            _objectQueryBuilder._fieldCriteria.Count > 0 || _objectQueryBuilder._fragments?.Count > 0
                ? GetIndentation(options.Formatting, level, options.IndentationSize) + BuildAliasPrefix(Alias, options.Formatting) + FieldName +
                  BuildArgumentClause(options, level) + BuildDirectiveClause(options, level) + _objectQueryBuilder.Build(options, level + 1)
                : null;
    }

    private class GraphQlFragmentCriteria : GraphQlFieldCriteria
    {
        private readonly GraphQlQueryBuilder _objectQueryBuilder;

        public GraphQlFragmentCriteria(GraphQlQueryBuilder objectQueryBuilder, GraphQlDirective[] directives) : base(objectQueryBuilder.TypeName, null, null, directives)
        {
            _objectQueryBuilder = objectQueryBuilder;
        }

        public override IEnumerable<QueryBuilderArgumentInfo> GetVariableArguments() =>
            base.GetVariableArguments().Concat(_objectQueryBuilder.GetVariableArguments());

        public override string Build(GraphQlBuilderOptions options, int level) =>
            _objectQueryBuilder._fieldCriteria.Count == 0
                ? null
                : GetIndentation(options.Formatting, level, options.IndentationSize) + "..." + (options.Formatting == Formatting.Indented ? " " : null) + "on " +
                  FieldName + BuildArgumentClause(options, level) + BuildDirectiveClause(options, level) + _objectQueryBuilder.Build(options, level + 1);
    }
}

public abstract partial class GraphQlQueryBuilder<TQueryBuilder> : GraphQlQueryBuilder where TQueryBuilder : GraphQlQueryBuilder<TQueryBuilder>
{
    protected GraphQlQueryBuilder(string operationType = null, string operationName = null) : base(operationType, operationName)
    {
    }

    /// <summary>
    /// Includes all fields that don't require parameters into the query.
    /// </summary>
    public TQueryBuilder WithAllFields()
    {
        IncludeAllFields();
        return (TQueryBuilder)this;
    }

    /// <summary>
    /// Includes all scalar fields that don't require parameters into the query.
    /// </summary>
    public TQueryBuilder WithAllScalarFields()
    {
        IncludeFields(AllFields.Where(f => !f.IsComplex && !f.RequiresParameters));
        return (TQueryBuilder)this;
    }

    public TQueryBuilder ExceptField(string fieldName, string alias = null)
    {
        ExcludeField(fieldName, alias);
        return (TQueryBuilder)this;
    }

    /// <summary>
    /// Includes "__typename" field; included automatically for interface and union types.
    /// </summary>
    public TQueryBuilder WithTypeName(string alias = null, params GraphQlDirective[] directives)
    {
        IncludeScalarField("__typename", alias, null, directives);
        return (TQueryBuilder)this;
    }

    protected TQueryBuilder WithScalarField(string fieldName, string alias, GraphQlDirective[] directives, IList<QueryBuilderArgumentInfo> args = null)
    {
        IncludeScalarField(fieldName, alias, args, directives);
        return (TQueryBuilder)this;
    }

    protected TQueryBuilder WithObjectField(string fieldName, string alias, GraphQlQueryBuilder queryBuilder, GraphQlDirective[] directives, IList<QueryBuilderArgumentInfo> args = null)
    {
        IncludeObjectField(fieldName, alias, queryBuilder, args, directives);
        return (TQueryBuilder)this;
    }

    protected TQueryBuilder WithFragment(GraphQlQueryBuilder queryBuilder, GraphQlDirective[] directives)
    {
        IncludeFragment(queryBuilder, directives);
        return (TQueryBuilder)this;
    }

    protected TQueryBuilder WithParameterInternal<T>(GraphQlQueryParameter<T> parameter)
    {
        AddParameter(parameter);
        return (TQueryBuilder)this;
    }
}

public abstract class GraphQlResponse<TDataContract>
{
    #if !GRAPHQL_GENERATOR_DISABLE_SYSTEM_TEXT_JSON
    [global::System.Text.Json.Serialization.JsonPropertyName("data")]
    #endif
    public TDataContract Data { get; set; }

    #if !GRAPHQL_GENERATOR_DISABLE_SYSTEM_TEXT_JSON
    [global::System.Text.Json.Serialization.JsonPropertyName("errors")]
    #endif
    public ICollection<GraphQlQueryError> Errors { get; set; }
}

public class GraphQlQueryError
{
    #if !GRAPHQL_GENERATOR_DISABLE_SYSTEM_TEXT_JSON
    [global::System.Text.Json.Serialization.JsonPropertyName("message")]
    #endif
    public string Message { get; set; }

    #if !GRAPHQL_GENERATOR_DISABLE_SYSTEM_TEXT_JSON
    [global::System.Text.Json.Serialization.JsonPropertyName("locations")]
    #endif
    public ICollection<GraphQlErrorLocation> Locations { get; set; }
}

public class GraphQlErrorLocation
{
    #if !GRAPHQL_GENERATOR_DISABLE_SYSTEM_TEXT_JSON
    [global::System.Text.Json.Serialization.JsonPropertyName("line")]
    #endif
    public int Line { get; set; }

    #if !GRAPHQL_GENERATOR_DISABLE_SYSTEM_TEXT_JSON
    [global::System.Text.Json.Serialization.JsonPropertyName("column")]
    #endif
    public int Column { get; set; }
}