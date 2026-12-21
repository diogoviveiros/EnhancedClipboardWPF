using SmartClipboard.Core.Templates;
using SmartClipboard.Core.Variables;

namespace SmartClipboard.Core.Tests;

public sealed class VariableValidatorTests
{
    private static readonly VariableDefinition Required = new() { Name = "SR Number", IsRequired = true };
    private static readonly VariableDefinition Optional = new() { Name = "CC Note" };

    [Fact]
    public void AllFieldsFilled_IsValid()
    {
        var inputs = new Dictionary<string, string?>
        {
            ["SR Number"] = "SR-9912",
            ["CC Note"] = "fyi",
        };

        var result = VariableValidator.Validate([Required, Optional], inputs);

        Assert.True(result.IsValid);
        Assert.Empty(result.MissingRequiredVariables);
    }

    [Fact]
    public void BlankOptional_IsValid()
    {
        var inputs = new Dictionary<string, string?>
        {
            ["SR Number"] = "SR-9912",
            ["CC Note"] = "",
        };

        var result = VariableValidator.Validate([Required, Optional], inputs);

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void BlankRequired_FailsAndIdentifiesVariable(string? value)
    {
        var inputs = new Dictionary<string, string?> { ["SR Number"] = value };

        var result = VariableValidator.Validate([Required, Optional], inputs);

        Assert.False(result.IsValid);
        Assert.Equal(new[] { "SR Number" }, result.MissingRequiredVariables);
    }

    [Fact]
    public void MissingRequiredEntry_FailsValidation()
    {
        var result = VariableValidator.Validate([Required], new Dictionary<string, string?>());

        Assert.False(result.IsValid);
        Assert.Equal(new[] { "SR Number" }, result.MissingRequiredVariables);
    }

    [Fact]
    public void LookupIsCaseInsensitive()
    {
        var inputs = new Dictionary<string, string?> { ["sr number"] = "SR-9912" };

        var result = VariableValidator.Validate([Required], inputs);

        Assert.True(result.IsValid);
    }
}
