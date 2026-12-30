using ABS.Infrastructure.Numbering;

namespace ABS.UnitTests;

public sealed class PreviewCustomerNumberAllocatorTests
{
    [Theory]
    [InlineData(1L, "PREVIEW00000001")]
    [InlineData(42L, "PREVIEW00000042")]
    [InlineData(12345678L, "PREVIEW12345678")]
    [InlineData(99999999L, "PREVIEW99999999")]
    public void Format_ValidSequenceValue_ReturnsExpectedNumber(
        long value,
        string expected)
    {
        Assert.Equal(
            expected,
            PreviewCustomerNumberAllocator.Format(value));
    }

    [Theory]
    [InlineData(-1L)]
    [InlineData(0L)]
    [InlineData(100000000L)]
    [InlineData(long.MaxValue)]
    public void Format_OutOfRangeValue_Throws(long value)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => PreviewCustomerNumberAllocator.Format(value));
    }
}
