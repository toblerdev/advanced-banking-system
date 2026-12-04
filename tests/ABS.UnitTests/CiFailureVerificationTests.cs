using Xunit;

namespace ABS.UnitTests;

public class CiFailureVerificationTests
{
    [Fact]
    public void TemporaryTest_VerifyCiFailureDetection()
    {
        Assert.Equal(1, 2);
    }
}
