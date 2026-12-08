
using ABS.Domain.Validation;
using Xunit;

namespace ABS.UnitTests;

public class StringValidatorTests
{
    private const string ParameterName = "testValue";

    // Required string validation

    [Fact]
    public void ValidateRequired_WithValidValue_ReturnsValue()
    {
        string result = StringValidator.ValidateRequired(
            "John", 100, ParameterName);

        Assert.Equal("John", result);
    }

    [Fact]
    public void ValidateRequired_TrimsWhitespace()
    {
        string result = StringValidator.ValidateRequired(
            "  John Smith  ", 100, ParameterName);

        Assert.Equal("John Smith", result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\r\n")]
    public void ValidateRequired_WithMissingValue_Throws(
        string? value)
    {
        var exception = Assert.Throws<ArgumentException>(
            () => StringValidator.ValidateRequired(
                value, 100, ParameterName));

        Assert.Equal(ParameterName, exception.ParamName);
    }

    // Optional string validation

    [Fact]
    public void ValidateOptional_WithValidValue_ReturnsValue()
    {
        string? result = StringValidator.ValidateOptional(
            "Michael", 100, ParameterName);

        Assert.Equal("Michael", result);
    }

    [Fact]
    public void ValidateOptional_TrimsWhitespace()
    {
        string? result = StringValidator.ValidateOptional(
            "  Michael  ", 100, ParameterName);

        Assert.Equal("Michael", result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\r\n")]
    public void ValidateOptional_WithMissingValue_ReturnsNull(
        string? value)
    {
        string? result = StringValidator.ValidateOptional(
            value, 100, ParameterName);

        Assert.Null(result);
    }

    // Maximum-length boundaries

    [Theory]
    [InlineData("A", 1)]
    [InlineData("ABCDE", 5)]
    [InlineData("  ABCDE  ", 5)]
    public void ValidateRequired_AcceptsValidLength(
        string value,
        int maxLength)
    {
        string result = StringValidator.ValidateRequired(
            value, maxLength, ParameterName);

        Assert.Equal(value.Trim(), result);
    }

    [Fact]
    public void ValidateOptional_AcceptsMaximumLength()
    {
        string? result = StringValidator.ValidateOptional(
            "ABCDE", 5, ParameterName);

        Assert.Equal("ABCDE", result);
    }

    [Fact]
    public void ValidateRequired_RejectsOversizedValue()
    {
        var exception = Assert.Throws<ArgumentException>(
            () => StringValidator.ValidateRequired(
                "ABCDEF", 5, ParameterName));

        Assert.Equal(ParameterName, exception.ParamName);
    }

    [Fact]
    public void ValidateOptional_RejectsOversizedValue()
    {
        var exception = Assert.Throws<ArgumentException>(
            () => StringValidator.ValidateOptional(
                "ABCDEF", 5, ParameterName));

        Assert.Equal(ParameterName, exception.ParamName);
    }

    // Unicode character handling

    [Theory]
    [InlineData("José", 4)]
    [InlineData("陳美玲", 3)]
    [InlineData("𠮷", 1)]
    [InlineData("A𠮷B", 3)]
    [InlineData("𠮷𠮷𠮷", 3)]
    public void ValidateRequired_CountsUnicodeScalarValues(
        string value,
        int maxLength)
    {
        string result = StringValidator.ValidateRequired(
            value, maxLength, ParameterName);

        Assert.Equal(value, result);
    }

    [Fact]
    public void ValidateOptional_AcceptsSupplementaryCharacter()
    {
        string? result = StringValidator.ValidateOptional(
            "𠮷", 1, ParameterName);

        Assert.Equal("𠮷", result);
    }

    [Fact]
    public void ValidateRequired_RejectsExcessUnicodeCharacters()
    {
        var exception = Assert.Throws<ArgumentException>(
            () => StringValidator.ValidateRequired(
                "𠮷𠮷", 1, ParameterName));

        Assert.Equal(ParameterName, exception.ParamName);
    }

    [Fact]
    public void ValidateRequired_PreservesUnicodeComposition()
    {
        string value = "e\u0301";

        string result = StringValidator.ValidateRequired(
            value, 2, ParameterName);

        Assert.Equal(value, result);
        Assert.Equal(2, result.Length);
    }

    // Malformed Unicode rejection

    [Theory]
    [InlineData(0xD800)]
    [InlineData(0xDBFF)]
    [InlineData(0xDC00)]
    public void ValidateRequired_RejectsUnpairedSurrogate(
        int codeUnit)
    {
        string value = new((char)codeUnit, 1);

        var exception = Assert.Throws<ArgumentException>(
            () => StringValidator.ValidateRequired(
                value, 100, ParameterName));

        Assert.Equal(ParameterName, exception.ParamName);
    }

    [Theory]
    [InlineData(0xD800)]
    [InlineData(0xDBFF)]
    [InlineData(0xDC00)]
    public void ValidateOptional_RejectsUnpairedSurrogate(
        int codeUnit)
    {
        string value = new((char)codeUnit, 1);

        var exception = Assert.Throws<ArgumentException>(
            () => StringValidator.ValidateOptional(
                value, 100, ParameterName));

        Assert.Equal(ParameterName, exception.ParamName);
    }

    // Embedded null character rejection

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ValidateRequired_RejectsNullCharacter(
        bool embedded)
    {
        string value = embedded
            ? "John\0Smith"
            : "\0";

        var exception = Assert.Throws<ArgumentException>(
            () => StringValidator.ValidateRequired(
                value, 100, ParameterName));

        Assert.Equal(ParameterName, exception.ParamName);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ValidateOptional_RejectsNullCharacter(
        bool embedded)
    {
        string value = embedded
            ? "John\0Smith"
            : "\0";

        var exception = Assert.Throws<ArgumentException>(
            () => StringValidator.ValidateOptional(
                value, 100, ParameterName));

        Assert.Equal(ParameterName, exception.ParamName);
    }

    // Invalid validation configuration

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ValidateRequired_RejectsInvalidMaximumLength(
        int maxLength)
    {
        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => StringValidator.ValidateRequired(
                    "John", maxLength, ParameterName));

        Assert.Equal("maxLength", exception.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ValidateOptional_RejectsInvalidMaximumLength(
        int maxLength)
    {
        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => StringValidator.ValidateOptional(
                    null, maxLength, ParameterName));

        Assert.Equal("maxLength", exception.ParamName);
    }
}
