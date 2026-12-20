namespace SmartClipboard.Core.Tests;

public sealed class HotkeyValidatorTests
{
    [Theory]
    [InlineData(HotkeyModifiers.Win | HotkeyModifiers.Alt, "V")]
    [InlineData(HotkeyModifiers.Win | HotkeyModifiers.Alt, "C")]
    [InlineData(HotkeyModifiers.Control | HotkeyModifiers.Alt, "k")] // normalized
    [InlineData(HotkeyModifiers.Control | HotkeyModifiers.Shift, "F12")]
    [InlineData(HotkeyModifiers.Win, "1")]
    public void ValidBindings_AreAccepted(HotkeyModifiers modifiers, string key)
    {
        var valid = HotkeyValidator.TryValidate(new HotkeyBinding(modifiers, key), out var error);

        Assert.True(valid);
        Assert.Null(error);
    }

    [Fact]
    public void BindingWithoutModifier_IsRejected()
    {
        var valid = HotkeyValidator.TryValidate(new HotkeyBinding(HotkeyModifiers.None, "V"), out var error);

        Assert.False(valid);
        Assert.Contains("modifier", error);
    }

    [Fact]
    public void BindingWithoutKey_IsRejected()
    {
        var valid = HotkeyValidator.TryValidate(new HotkeyBinding(HotkeyModifiers.Control | HotkeyModifiers.Alt, ""), out var error);

        Assert.False(valid);
        Assert.Contains("key", error);
    }

    [Theory]
    [InlineData("§")]
    [InlineData("V V")]
    [InlineData("F25")]
    public void UnsupportedKey_IsRejected(string key)
    {
        var valid = HotkeyValidator.TryValidate(new HotkeyBinding(HotkeyModifiers.Control, key), out var error);

        Assert.False(valid);
        Assert.NotNull(error);
    }

    [Fact]
    public void PairWithIdenticalBindings_IsRejected()
    {
        var binding = new HotkeyBinding(HotkeyModifiers.Win | HotkeyModifiers.Alt, "V");

        var valid = HotkeyValidator.TryValidatePair(binding, binding, out var error);

        Assert.False(valid);
        Assert.Contains("distinct", error);
    }

    [Fact]
    public void PairWithDistinctValidBindings_IsAccepted()
    {
        var valid = HotkeyValidator.TryValidatePair(
            new HotkeyBinding(HotkeyModifiers.Win | HotkeyModifiers.Alt, "V"),
            new HotkeyBinding(HotkeyModifiers.Win | HotkeyModifiers.Alt, "C"),
            out var error);

        Assert.True(valid);
        Assert.Null(error);
    }
}

public sealed class HotkeyBindingTests
{
    [Theory]
    [InlineData("Win+Alt+V", HotkeyModifiers.Win | HotkeyModifiers.Alt, "V")]
    [InlineData("win+alt+c", HotkeyModifiers.Win | HotkeyModifiers.Alt, "C")]
    [InlineData("ctrl+shift+f12", HotkeyModifiers.Control | HotkeyModifiers.Shift, "F12")]
    [InlineData("Alt+Win+V", HotkeyModifiers.Win | HotkeyModifiers.Alt, "V")] // order-independent
    [InlineData("Windows+1", HotkeyModifiers.Win, "1")]
    public void TryParse_AcceptsValidStrings(string value, HotkeyModifiers modifiers, string key)
    {
        Assert.True(HotkeyBinding.TryParse(value, out var binding));
        Assert.Equal(modifiers, binding!.Modifiers);
        Assert.Equal(key, binding.Key);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Win+Alt+")]
    [InlineData("Win+Alt+V+X")] // two key tokens
    public void TryParse_RejectsInvalidStrings(string value)
    {
        Assert.False(HotkeyBinding.TryParse(value, out _));
    }

    [Fact]
    public void ToString_FormatsInDisplayOrder()
    {
        Assert.Equal("Win+Alt+V", new HotkeyBinding(HotkeyModifiers.Win | HotkeyModifiers.Alt, "V").ToString());
        Assert.Equal("Ctrl+Alt+Shift+F1", new HotkeyBinding(HotkeyModifiers.Control | HotkeyModifiers.Alt | HotkeyModifiers.Shift, "F1").ToString());
    }

    [Fact]
    public void ParseFormatRoundTrips()
    {
        var original = new HotkeyBinding(HotkeyModifiers.Win | HotkeyModifiers.Alt, "V");

        Assert.Equal(original, HotkeyBinding.TryParse(original.ToString(), out var reparsed) ? reparsed : null);
    }
}
