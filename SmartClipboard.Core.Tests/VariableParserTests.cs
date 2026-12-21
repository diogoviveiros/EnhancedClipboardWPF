using SmartClipboard.Core.Templates;
using SmartClipboard.Core.Variables;

namespace SmartClipboard.Core.Tests;

public sealed class VariableParserTests
{
    [Fact]
    public void DuplicateVariable_CollapsesToOneEntryLinkedToBothOccurrences()
    {
        var template = new TemplateRecord
        {
            PlainTextBody = "Hi {{$Customer Name}}, closing for {{$Customer Name}}",
        };

        var result = VariableParser.ExtractVariables(template);

        var variable = Assert.Single(result.Variables);
        Assert.Equal("Customer Name", variable.Name);
        Assert.True(result.RequiresUserInput);
    }

    [Fact]
    public void CaseInsensitiveDuplicates_CollapsePreservingFirstAppearanceName()
    {
        var template = new TemplateRecord
        {
            PlainTextBody = "{{$name}} and {{$Name}} and {{$NAME}}",
        };

        var result = VariableParser.ExtractVariables(template);

        var variable = Assert.Single(result.Variables);
        Assert.Equal("name", variable.Name);
    }

    [Fact]
    public void Variables_PreserveFirstAppearanceOrderAcrossBodies()
    {
        var template = new TemplateRecord
        {
            HtmlBody = "<p>{{$Beta}} {{$Alpha}} {{$Beta}}</p>",
            PlainTextBody = "{{$Gamma}} {{$Alpha}}",
        };

        var result = VariableParser.ExtractVariables(template);

        Assert.Equal(new[] { "Beta", "Alpha", "Gamma" }, result.Variables.Select(v => v.Name));
    }

    [Fact]
    public void MacroOnlyTemplate_RequiresNoPromptButListsMacros()
    {
        var template = new TemplateRecord
        {
            PlainTextBody = "Logged at {{@date}} {{@time}}: {{@clipboard}}",
        };

        var result = VariableParser.ExtractVariables(template);

        Assert.Empty(result.Variables);
        Assert.False(result.RequiresUserInput);
        Assert.Equal(new[] { "date", "time", "clipboard" }, result.Macros.Select(m => m.Macro));
    }

    [Fact]
    public void DisabledEnableVariables_BypassesAllParsing()
    {
        var template = new TemplateRecord
        {
            EnableVariables = false,
            PlainTextBody = "Hi {{$Customer}} on {{@date}}",
            HtmlBody = "<p>Hi {{$Customer}} on {{@date}}</p>",
        };

        var result = VariableParser.ExtractVariables(template);

        Assert.Empty(result.Variables);
        Assert.Empty(result.Macros);
        Assert.False(result.RequiresUserInput);
    }

    [Fact]
    public void StoredMetadata_IsKeptAndNewTokensGetSingleLineDefaults()
    {
        var stored = new VariableDefinition
        {
            Name = "Priority",
            Label = "Issue priority",
            DefaultValue = "Normal",
            FieldType = VariableFieldType.Dropdown,
            Choices = { "Low", "Normal", "High" },
            IsRequired = true,
        };
        var template = new TemplateRecord
        {
            PlainTextBody = "{{$Priority}} for {{$Customer Name}}",
            Variables = { stored },
        };

        var result = VariableParser.ExtractVariables(template);

        Assert.Equal(new[] { "Priority", "Customer Name" }, result.Variables.Select(v => v.Name));
        Assert.Same(stored, result.Variables[0]);
        Assert.Equal("Issue priority", result.Variables[0].Label);
        Assert.Equal("Normal", result.Variables[0].DefaultValue);
        Assert.Equal(VariableFieldType.Dropdown, result.Variables[0].FieldType);
        Assert.Equal(new[] { "Low", "Normal", "High" }, result.Variables[0].Choices);
        Assert.True(result.Variables[0].IsRequired);

        Assert.Equal(VariableFieldType.SingleLine, result.Variables[1].FieldType);
        Assert.Equal("Customer Name", result.Variables[1].Label);
        Assert.False(result.Variables[1].IsRequired);
    }

    [Fact]
    public void StaleDefinitions_AreOmittedFromPrompts()
    {
        var template = new TemplateRecord
        {
            PlainTextBody = "{{$Current}}",
            Variables =
            {
                new VariableDefinition { Name = "Removed Long Ago" },
                new VariableDefinition { Name = "Current" },
            },
        };

        var result = VariableParser.ExtractVariables(template);

        Assert.Equal(new[] { "Current" }, result.Variables.Select(v => v.Name));
    }

    [Fact]
    public void EmptyLabel_FallsBackToVariableName()
    {
        var template = new TemplateRecord
        {
            PlainTextBody = "{{$Ticket}}",
            Variables = { new VariableDefinition { Name = "Ticket", Label = "" } },
        };

        var result = VariableParser.ExtractVariables(template);

        Assert.Equal("Ticket", Assert.Single(result.Variables).Label);
    }

    [Fact]
    public void EscapedTokens_AreNotExtractedAsVariables()
    {
        var template = new TemplateRecord
        {
            PlainTextBody = @"docs use \{{$placeholder}} literally",
        };

        var result = VariableParser.ExtractVariables(template);

        Assert.Empty(result.Variables);
        Assert.False(result.RequiresUserInput);
    }
}
