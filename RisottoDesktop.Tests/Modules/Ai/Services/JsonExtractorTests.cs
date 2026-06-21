using FluentAssertions;
using RisottoDesktop.Modules.Ai.Services;
using Xunit;

namespace RisottoDesktop.Tests.Modules.Ai.Services;

public class JsonExtractorTests
{
    [Fact]
    public void Extracts_Object_From_Prose()
    {
        var text = "Sure, here you go: {\"a\":1,\"b\":2} hope that helps!";
        JsonExtractor.ExtractFirstJsonValue(text).Should().Be("{\"a\":1,\"b\":2}");
    }

    [Fact]
    public void Extracts_Object_From_Markdown_Fence()
    {
        var text = "```json\n{\n  \"name\": \"x\"\n}\n```";
        JsonExtractor.ExtractFirstJsonValue(text).Should().Be("{\n  \"name\": \"x\"\n}");
    }

    [Fact]
    public void Ignores_Braces_Inside_Strings()
    {
        var text = "{\"text\":\"a } b { c\"}";
        JsonExtractor.ExtractFirstJsonValue(text).Should().Be(text);
    }

    [Fact]
    public void Handles_Escaped_Quotes()
    {
        var text = "prefix {\"q\":\"he said \\\"hi\\\"\"} suffix";
        JsonExtractor.ExtractFirstJsonValue(text).Should().Be("{\"q\":\"he said \\\"hi\\\"\"}");
    }

    [Fact]
    public void Extracts_Array()
    {
        JsonExtractor.ExtractFirstJsonValue("result: [1, 2, [3]] done").Should().Be("[1, 2, [3]]");
    }

    [Fact]
    public void Returns_Null_When_No_Json()
    {
        JsonExtractor.ExtractFirstJsonValue("no json here").Should().BeNull();
    }

    [Fact]
    public void Returns_Null_When_Unbalanced()
    {
        JsonExtractor.ExtractFirstJsonValue("{\"a\": 1").Should().BeNull();
    }
}
