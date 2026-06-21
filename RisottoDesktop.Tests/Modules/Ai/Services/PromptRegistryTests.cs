using System;
using System.Collections.Generic;
using FluentAssertions;
using RisottoDesktop.Modules.Ai.Services;
using Xunit;

namespace RisottoDesktop.Tests.Modules.Ai.Services;

public class PromptRegistryTests
{
    [Fact]
    public void Render_Substitutes_Tokens()
    {
        var sut = new PromptRegistry();
        sut.Register("greet", "Hello {name}, welcome to {place}.");

        sut.Render("greet", new Dictionary<string, string> { ["name"] = "Sam", ["place"] = "Risotto" })
            .Should().Be("Hello Sam, welcome to Risotto.");
    }

    [Fact]
    public void Render_Leaves_Unknown_Tokens_Intact()
    {
        var sut = new PromptRegistry();
        sut.Register("t", "{known} and {unknown}");

        sut.Render("t", new Dictionary<string, string> { ["known"] = "X" })
            .Should().Be("X and {unknown}");
    }

    [Fact]
    public void Register_Overrides_Existing()
    {
        var sut = new PromptRegistry();
        sut.Register("summarize", "custom {text}");

        sut.Render("summarize", new Dictionary<string, string> { ["text"] = "hi" }).Should().Be("custom hi");
    }

    [Fact]
    public void Has_Reports_SeededTemplates()
    {
        var sut = new PromptRegistry();
        sut.Has("summarize").Should().BeTrue();
        sut.Has("extractJson").Should().BeTrue();
        sut.Has("nope").Should().BeFalse();
    }

    [Fact]
    public void Render_Missing_Throws()
    {
        var sut = new PromptRegistry();
        Action act = () => sut.Render("missing");
        act.Should().Throw<KeyNotFoundException>();
    }
}
