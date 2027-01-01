namespace GraphQlClientGenerator.Test;

public class NamingHelperTest
{
    [CulturedTheory(["en-US", "tr-TR"])]
    [InlineData("WARD_VS_VITAL_SIGNS", "WardVsVitalSigns")]
    [InlineData("Who am I?", "WhoAmI")]
    [InlineData("Hello|Who|Am|I?", "HelloWhoAmI")]
    [InlineData("Lorem ipsum dolor...", "LoremIpsumDolor")]
    [InlineData("CoolSP", "CoolSp")]
    [InlineData("AB9CD", "Ab9Cd")]
    [InlineData("CCCTrigger", "CccTrigger")]
    [InlineData("CIRC", "Circ")]
    [InlineData("ID_SOME", "IdSome")]
    [InlineData("ID_SomeOther", "IdSomeOther")]
    [InlineData("ID_SOMEOther", "IdSomeOther")]
    [InlineData("CCC_SOME_2Phases", "CccSome2Phases")]
    [InlineData("AlreadyGoodPascalCase", "AlreadyGoodPascalCase")]
    [InlineData("999 999 99 9 ", "_999999999")]
    [InlineData(" 1 2 3 ", "_123")]
    [InlineData("1 AB cd EFDDD 8", "_1AbCdEfddd8")]
    [InlineData("INVALID VALUE AND _2THINGS", "InvalidValueAnd2Things")]
    [InlineData("_", "_")]
    [InlineData(" _ _ ? ", "__")]
    [InlineData(" _ _ ? x ", "X")]
    [InlineData(NamingHelper.MetadataFieldTypeName, "TypeName")]
    public void ToCSharpIdentifier(string text, string expectedText) => NamingHelper.ToCSharpIdentifier(text).ShouldBe(expectedText);

    [Fact]
    public void LowerFirst() => NamingHelper.LowerFirst("PropertyName").ShouldBe("propertyName");

    [CulturedTheory(["en-US", "tr-TR"])]
    [InlineData("APPLICATION_OCTET_STREAM", "ApplicationOctetStream")]
    [InlineData("_2048X2048", "_2048X2048")]
    [InlineData("_UNKNOWN", "Unknown")]
    [InlineData("camelCase_Value", "camelCase_Value")]
    [InlineData("_", "_")]
    public void ToCSharpEnumName(string text, string expectedText) => NamingHelper.ToCSharpEnumName(text).ShouldBe(expectedText);
}