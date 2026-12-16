using System.Globalization;
using ABS.Domain.Validation;
using Xunit;

namespace ABS.UnitTests;

public class IdentifierValidatorTests
{
    private const int MaxLength = 20;

    private const string ParameterName = "identifier";

    [Theory]
    [InlineData("a", "A")]
    [InlineData("Ab-001", "AB-001")]
    [InlineData("  ab-001  ", "AB-001")]
    [InlineData("0000123", "0000123")]
    [InlineData("a_b-c9", "A_B-C9")]
    [InlineData(" -_ ", "-_")]
    [InlineData("abcdefghijklmnopqrst", "ABCDEFGHIJKLMNOPQRST")]
    [InlineData(" \t ab-001 \r\n", "AB-001")]
    public void NormalizeRequired_WithValidInput_ReturnsCanonicalValue(
        string value,
        string expected)
    {
        string result = IdentifierValidator.NormalizeRequired(
            value,
            MaxLength,
            ParameterName);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("A")]
    [InlineData("0")]
    [InlineData("0012-AB_9")]
    [InlineData("ABCDEFGHIJKLMNOPQRST")]
    [InlineData("-")]
    [InlineData("_")]
    public void ValidateCanonicalRequired_WithValidInput_PreservesValue(
        string value)
    {
        string result =
            IdentifierValidator.ValidateCanonicalRequired(
                value,
                MaxLength,
                ParameterName);

        Assert.Equal(value, result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t\r\n")]
    public void RequiredValidation_WithMissingValue_Throws(
        string? value)
    {
        var normalizationException =
            Assert.Throws<ArgumentException>(
                () => IdentifierValidator.NormalizeRequired(
                    value,
                    MaxLength,
                    ParameterName));

        var canonicalException =
            Assert.Throws<ArgumentException>(
                () => IdentifierValidator.ValidateCanonicalRequired(
                    value,
                    MaxLength,
                    ParameterName));

        Assert.Equal(
            ParameterName,
            normalizationException.ParamName);

        Assert.Equal(
            ParameterName,
            canonicalException.ParamName);
    }

    [Theory]
    [InlineData("AB 123")]
    [InlineData("AB.123")]
    [InlineData("AB/123")]
    [InlineData("AB+123")]
    [InlineData("AB\t123")]
    [InlineData("AB\n123")]
    [InlineData("AB:123")]
    [InlineData("\u00C4B-123")]
    [InlineData("\uFF21B-123")]
    [InlineData("\u0661\u0662\u0663")]
    [InlineData("A\u212A-01")]
    [InlineData("\u0131B-01")]
    [InlineData("\U00020BB7")]
    public void RequiredValidation_WithInvalidCharacters_Throws(
        string value)
    {
        var normalizationException =
            Assert.Throws<ArgumentException>(
                () => IdentifierValidator.NormalizeRequired(
                    value,
                    MaxLength,
                    ParameterName));

        var canonicalException =
            Assert.Throws<ArgumentException>(
                () => IdentifierValidator.ValidateCanonicalRequired(
                    value,
                    MaxLength,
                    ParameterName));

        Assert.Equal(
            ParameterName,
            normalizationException.ParamName);

        Assert.Equal(
            ParameterName,
            canonicalException.ParamName);
    }

    [Theory]
    [InlineData("ab-001")]
    [InlineData("Ab-001")]
    [InlineData(" AB-001")]
    [InlineData("AB-001 ")]
    [InlineData("AB-001\n")]
    [InlineData("\u00A0AB-001")]
    public void ValidateCanonicalRequired_WithNoncanonicalValue_Throws(
        string value)
    {
        var exception = Assert.Throws<ArgumentException>(
            () => IdentifierValidator.ValidateCanonicalRequired(
                value,
                MaxLength,
                ParameterName));

        Assert.Equal(ParameterName, exception.ParamName);
    }

    [Theory]
    [InlineData(0x0000)]
    [InlineData(0xD800)]
    [InlineData(0xDC00)]
    public void RequiredValidation_WithInvalidCodeUnit_Throws(
        int codeUnit)
    {
        string value = "AB" + (char)codeUnit + "123";

        var normalizationException =
            Assert.Throws<ArgumentException>(
                () => IdentifierValidator.NormalizeRequired(
                    value,
                    MaxLength,
                    ParameterName));

        var canonicalException =
            Assert.Throws<ArgumentException>(
                () => IdentifierValidator.ValidateCanonicalRequired(
                    value,
                    MaxLength,
                    ParameterName));

        Assert.Equal(
            ParameterName,
            normalizationException.ParamName);

        Assert.Equal(
            ParameterName,
            canonicalException.ParamName);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(20)]
    [InlineData(30)]
    public void RequiredValidation_EnforcesConfiguredMaximumLength(
        int maxLength)
    {
        string lowercase = new('a', maxLength);
        string uppercase = new('A', maxLength);
        string oversized = new('A', maxLength + 1);

        Assert.Equal(
            uppercase,
            IdentifierValidator.NormalizeRequired(
                lowercase,
                maxLength,
                ParameterName));

        Assert.Equal(
            uppercase,
            IdentifierValidator.ValidateCanonicalRequired(
                uppercase,
                maxLength,
                ParameterName));

        var normalizationException =
            Assert.Throws<ArgumentException>(
                () => IdentifierValidator.NormalizeRequired(
                    oversized,
                    maxLength,
                    ParameterName));

        var canonicalException =
            Assert.Throws<ArgumentException>(
                () => IdentifierValidator.ValidateCanonicalRequired(
                    oversized,
                    maxLength,
                    ParameterName));

        Assert.Equal(
            ParameterName,
            normalizationException.ParamName);

        Assert.Equal(
            ParameterName,
            canonicalException.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void RequiredValidation_WithInvalidMaximumLength_Throws(
        int maxLength)
    {
        var normalizationException =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => IdentifierValidator.NormalizeRequired(
                    "ABC",
                    maxLength,
                    ParameterName));

        var canonicalException =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => IdentifierValidator.ValidateCanonicalRequired(
                    "ABC",
                    maxLength,
                    ParameterName));

        Assert.Equal(
            "maxLength",
            normalizationException.ParamName);

        Assert.Equal(
            "maxLength",
            canonicalException.ParamName);
    }

    [Fact]
    public void NormalizeRequired_IsCultureIndependent()
    {
        CultureInfo originalCulture =
            CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture =
                CultureInfo.GetCultureInfo("tr-TR");

            string result =
                IdentifierValidator.NormalizeRequired(
                    "i-001",
                    MaxLength,
                    ParameterName);

            Assert.Equal("I-001", result);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    [Fact]
    public void RequiredValidation_AcceptsEntireApprovedAsciiAlphabet()
    {
        const string input =
            "abcdefghijklmnopqrstuvwxyz0123456789-_";

        const string expected =
            "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-_";

        Assert.Equal(
            expected,
            IdentifierValidator.NormalizeRequired(
                input,
                38,
                ParameterName));

        Assert.Equal(
            expected,
            IdentifierValidator.ValidateCanonicalRequired(
                expected,
                38,
                ParameterName));
    }

    [Fact]
    public void RequiredValidation_DoesNotExposeInvalidIdentifier()
    {
        const string invalidIdentifier = "SYNTHETIC/ID";

        var normalizationException =
            Assert.Throws<ArgumentException>(
                () => IdentifierValidator.NormalizeRequired(
                    invalidIdentifier,
                    MaxLength,
                    ParameterName));

        var canonicalException =
            Assert.Throws<ArgumentException>(
                () => IdentifierValidator.ValidateCanonicalRequired(
                    invalidIdentifier,
                    MaxLength,
                    ParameterName));

        Assert.DoesNotContain(
            invalidIdentifier,
            normalizationException.Message);

        Assert.DoesNotContain(
            invalidIdentifier,
            canonicalException.Message);
    }
}
