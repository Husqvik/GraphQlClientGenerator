namespace GraphQlClientGenerator;

public static class Extensions
{
    public static GraphQlFieldType UnwrapIfNonNull(this GraphQlFieldType graphQlType) =>
        graphQlType.Kind == GraphQlTypeKind.NonNull ? graphQlType.OfType : graphQlType;

    internal static string ToGraphQlTypeName(this GraphQlFieldType graphQlType) =>
        graphQlType.Kind switch
        {
            GraphQlTypeKind.NonNull => $"{graphQlType.OfType.ToGraphQlTypeName()}!",
            GraphQlTypeKind.List => $"[{graphQlType.OfType.ToGraphQlTypeName()}]",
            _ => graphQlType.Name
        };

    internal static bool IsComplex(this GraphQlTypeKind graphQlTypeKind) =>
        graphQlTypeKind is GraphQlTypeKind.Object or GraphQlTypeKind.Interface or GraphQlTypeKind.Union;

    internal static bool IsRequired(this GraphQlArgument argument) => argument.Type.Kind is GraphQlTypeKind.NonNull && argument.DefaultValue is null;

    internal static bool IsBuiltIn(this GraphQlType graphQlType) => graphQlType.Name is not null && graphQlType.Name.StartsWith("__");

    internal static string ToSetterAccessibilityPrefix(this PropertyAccessibility accessibility) =>
        accessibility switch
        {
            PropertyAccessibility.Public => null,
            PropertyAccessibility.Protected => "protected ",
            PropertyAccessibility.Internal => "internal ",
            PropertyAccessibility.ProtectedInternal => "protected internal ",
            PropertyAccessibility.Private => "private ",
            _ => throw new NotSupportedException()
        };

    internal static string EscapeXmlElementText(this string text) =>
        text?.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
}