using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Domain.Enums;
using ABS.Domain.ValueObjects;
using Xunit;

namespace ABS.UnitTests;

public class CustomerLifecycleChangeContextTests
{
    [Theory]
    [InlineData(1L)]
    [InlineData(long.MaxValue)]
    public void Constructor_AcceptsPositiveActorIdentity(
        long actorId)
    {
        var context =
            CustomerLifecycleTestData.CreateContext(
                actorId: actorId);

        Assert.Equal(actorId, context.ActorId);
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    [InlineData(long.MinValue)]
    public void Constructor_RejectsInvalidActorIdentity(
        long actorId)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => CustomerLifecycleTestData.CreateContext(
                actorId: actorId));

        Assert.Equal("actorId", exception.ParamName);
    }

    [Theory]
    [InlineData("  Synthetic Case  ", "Synthetic Case")]
    [InlineData("\u3000Review Completed\u00A0", "Review Completed")]
    [InlineData("  \u5BE9\u67E5 Completed \U0001F642  ",
        "\u5BE9\u67E5 Completed \U0001F642")]
    public void Constructor_NormalizesReasonWithoutChangingContent(
        string input,
        string expected)
    {
        var context =
            CustomerLifecycleTestData.CreateContext(
                changeReason: input);

        Assert.Equal(expected, context.ChangeReason);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("     ")]
    [InlineData("\u3000\u00A0")]
    public void Constructor_RejectsMissingChangeReason(
        string? changeReason)
    {
        var exception = Assert.Throws<ArgumentException>(
            () => CustomerLifecycleTestData.CreateContext(
                changeReason: changeReason!));

        Assert.Equal("changeReason", exception.ParamName);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Constructor_AcceptsMaximumUnicodeScalarLength(
        bool supplementaryCharacters)
    {
        string character =
            supplementaryCharacters
                ? char.ConvertFromUtf32(0x1F642)
                : "X";

        string reason = string.Concat(
            Enumerable.Repeat(
                character,
                CustomerConstants.ChangeReasonMaxLength));

        var context =
            CustomerLifecycleTestData.CreateContext(
                changeReason: "  " + reason + "  ");

        Assert.Equal(reason, context.ChangeReason);

        Assert.Equal(
            supplementaryCharacters ? 510 : 255,
            context.ChangeReason.Length);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Constructor_RejectsExcessiveUnicodeScalarLength(
        bool supplementaryCharacters)
    {
        string character =
            supplementaryCharacters
                ? char.ConvertFromUtf32(0x1F642)
                : "X";

        string reason = string.Concat(
            Enumerable.Repeat(
                character,
                CustomerConstants.ChangeReasonMaxLength + 1));

        var exception = Assert.Throws<ArgumentException>(
            () => CustomerLifecycleTestData.CreateContext(
                changeReason: reason));

        Assert.Equal("changeReason", exception.ParamName);
    }

    [Theory]
    [InlineData(0x0000)]
    [InlineData(0x0009)]
    [InlineData(0x000A)]
    [InlineData(0x000D)]
    [InlineData(0x001F)]
    [InlineData(0x007F)]
    [InlineData(0x0085)]
    [InlineData(0x009F)]
    [InlineData(0x2028)]
    [InlineData(0x2029)]
    public void Constructor_RejectsControlAndSeparatorCharacters(
        int codePoint)
    {
        char invalidCharacter = (char)codePoint;

        string[] reasons =
        [
            invalidCharacter + "SYNTHETIC",
            "SYNTHETIC" + invalidCharacter + "TEXT",
            "SYNTHETIC" + invalidCharacter
        ];

        foreach (string reason in reasons)
        {
            var exception = Assert.Throws<ArgumentException>(
                () => CustomerLifecycleTestData.CreateContext(
                    changeReason: reason));

            Assert.Equal(
                "changeReason",
                exception.ParamName);

            Assert.DoesNotContain(
                "SYNTHETIC",
                exception.Message);
        }
    }

    [Theory]
    [InlineData(0xD800)]
    [InlineData(0xDC00)]
    public void Constructor_RejectsMalformedUnicode(
        int surrogateCodeUnit)
    {
        string reason =
            "SYNTHETIC" + (char)surrogateCodeUnit;

        var exception = Assert.Throws<ArgumentException>(
            () => CustomerLifecycleTestData.CreateContext(
                changeReason: reason));

        Assert.Equal(
            "changeReason",
            exception.ParamName);

        Assert.DoesNotContain(
            "SYNTHETIC",
            exception.Message);
    }

    [Theory]
    [InlineData(-5)]
    [InlineData(0)]
    [InlineData(8)]
    public void Constructor_NormalizesEffectiveTimestampToUtc(
        int offsetHours)
    {
        DateTimeOffset effectiveAt =
            CustomerLifecycleTestData.EffectiveAt.ToOffset(
                TimeSpan.FromHours(offsetHours));

        var context =
            CustomerLifecycleTestData.CreateContext(
                effectiveAt: effectiveAt);

        Assert.Equal(
            CustomerLifecycleTestData.EffectiveAt,
            context.EffectiveAt);

        Assert.Equal(
            TimeSpan.Zero,
            context.EffectiveAt.Offset);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(8)]
    public void Constructor_RejectsMinimumEffectiveTimestamp(
        int offsetHours)
    {
        DateTimeOffset effectiveAt =
            DateTimeOffset.MinValue.ToOffset(
                TimeSpan.FromHours(offsetHours));

        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => CustomerLifecycleTestData.CreateContext(
                effectiveAt: effectiveAt));

        Assert.Equal("effectiveAt", exception.ParamName);
    }

    [Theory]
    [InlineData(nameof(Customer.Activate))]
    [InlineData(nameof(Customer.Deactivate))]
    [InlineData(nameof(Customer.Reactivate))]
    [InlineData(nameof(Customer.MarkDeceased))]
    public void LifecycleOperation_RejectsMissingChangeContext(
        string operation)
    {
        Customer customer =
            CreateCustomerForOperation(operation);

        var before =
            CustomerLifecycleTestData.CaptureState(customer);

        var exception = Assert.Throws<ArgumentNullException>(
            () => ExecuteOperation(
                customer,
                operation,
                null!));

        Assert.Equal(
            "changeContext",
            exception.ParamName);

        Assert.Equal(
            before,
            CustomerLifecycleTestData.CaptureState(customer));
    }

    [Theory]
    [InlineData(nameof(Customer.Activate))]
    [InlineData(nameof(Customer.Deactivate))]
    [InlineData(nameof(Customer.Reactivate))]
    [InlineData(nameof(Customer.MarkDeceased))]
    public void LifecycleOperation_PreservesNormalizedAuditContext(
        string operation)
    {
        Customer customer =
            CreateCustomerForOperation(operation);

        DateTimeOffset localEffectiveAt =
            CustomerLifecycleTestData.EffectiveAt.ToOffset(
                TimeSpan.FromHours(8));

        var context =
            CustomerLifecycleTestData.CreateContext(
                effectiveAt: localEffectiveAt,
                actorId: long.MaxValue,
                changeReason: "  Synthetic \u5BE9\u67E5  ");

        CustomerLifecycleTransition transition =
            ExecuteOperation(
                customer,
                operation,
                context);

        Assert.Equal(
            long.MaxValue,
            transition.ActorId);

        Assert.Equal(
            "Synthetic \u5BE9\u67E5",
            transition.ChangeReason);

        Assert.Equal(
            CustomerLifecycleTestData.EffectiveAt,
            transition.EffectiveAt);

        Assert.Equal(
            TimeSpan.Zero,
            transition.EffectiveAt.Offset);

        Assert.Equal(
            transition.EffectiveAt,
            customer.StatusEffectiveFrom);

        Assert.Equal(
            transition.EffectiveAt,
            customer.UpdatedAt);
    }

    private static Customer CreateCustomerForOperation(
        string operation)
    {
        long customerStatusId = operation switch
        {
            nameof(Customer.Activate) =>
                CustomerStatusConstants.PendingId,

            nameof(Customer.Deactivate) =>
                CustomerStatusConstants.ActiveId,

            nameof(Customer.Reactivate) =>
                CustomerStatusConstants.InactiveId,

            nameof(Customer.MarkDeceased) =>
                CustomerStatusConstants.ActiveId,

            _ => throw new ArgumentOutOfRangeException(
                nameof(operation))
        };

        return CustomerLifecycleTestData.CreateCustomer(
            customerStatusId: customerStatusId);
    }

    private static CustomerLifecycleTransition ExecuteOperation(
        Customer customer,
        string operation,
        CustomerLifecycleChangeContext context)
    {
        return operation switch
        {
            nameof(Customer.Activate) =>
                customer.Activate(
                    CustomerLifecycleTestData.CreateReviewEvidence(),
                    context),

            nameof(Customer.Deactivate) =>
                customer.Deactivate(
                    Array.Empty<CustomerLifecycleRelationship>(),
                    context),

            nameof(Customer.Reactivate) =>
                customer.Reactivate(
                    CustomerLifecycleTestData.CreateReviewEvidence(
                        purpose: CustomerLifecycleReviewPurpose
                            .ReactivationApproved),
                    context),

            nameof(Customer.MarkDeceased) =>
                customer.MarkDeceased(
                    CustomerLifecycleTestData.CreateDeathConfirmation(),
                    context),

            _ => throw new ArgumentOutOfRangeException(
                nameof(operation))
        };
    }
}
