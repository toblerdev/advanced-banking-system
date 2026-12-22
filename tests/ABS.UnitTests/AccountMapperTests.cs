using ABS.Domain.Constants;
using ABS.Infrastructure.Persistence.Mappers;
using ABS.Infrastructure.Persistence.Models.Account;
using ABS.Infrastructure.Persistence.Models.Configuration;
using Xunit;

namespace ABS.UnitTests;

public sealed class AccountMapperTests
{
    private static readonly DateTimeOffset Timestamp =
        new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);

    private static CurrencyRecord CreateCurrency()
    {
        return new CurrencyRecord
        {
            CurrencyId = CurrencyConstants.UsdId,
            CurrencyCode = CurrencyConstants.UsdCode,
            CurrencyNumericCode = CurrencyConstants.UsdNumericCode,
            CurrencyName = CurrencyConstants.UsdName,
            MinorUnitDigits = 2,
            IsSupported = true,
            IsActive = true,
            CreatedAt = Timestamp,
            UpdatedAt = Timestamp
        };
    }

    private static AccountProductRecord CreateProduct()
    {
        return new AccountProductRecord
        {
            AccountProductId = 101,
            AccountTypeId = AccountTypeConstants.CheckingId,
            ProductCode = "CHECKING_STD",
            Description = "Standard Checking",
            CurrencyId = CurrencyConstants.UsdId,
            Currency = CreateCurrency(),
            MinimumOpeningDeposit = 25.00m,
            MinimumBalance = 0.00m,
            AllowOverdraft = false,
            AllowIndividualCustomers = true,
            AllowOrganizationCustomers = false,
            IsAssignable = true,
            EffectiveFrom = Timestamp,
            CreatedAt = Timestamp,
            UpdatedAt = Timestamp
        };
    }

    private static AccountRecord CreateAccount()
    {
        return new AccountRecord
        {
            AccountId = 1001,
            AccountNumber = "000000001001",
            AccountProductId = 101,
            AccountStatusId = AccountStatusConstants.PendingId,
            CurrencyId = CurrencyConstants.UsdId,
            Product = CreateProduct(),
            CurrentBalance = 100.25m,
            StatusEffectiveFrom = Timestamp,
            ProductEffectiveFrom = Timestamp,
            CreatedAt = Timestamp,
            UpdatedAt = Timestamp
        };
    }

    [Fact]
    public void ToDomain_PreservesAccountIdentityAndLeadingZeros()
    {
        var account = AccountMapper.ToDomain(CreateAccount());

        Assert.Equal(1001, account.AccountId);
        Assert.Equal("000000001001", account.AccountNumber);
        Assert.Equal(101, account.AccountProductId);
        Assert.Equal(CurrencyConstants.UsdId, account.CurrencyId);
        Assert.Equal(100.25m, account.Balance);
    }

    [Theory]
    [InlineData(AccountStatusConstants.PendingId)]
    [InlineData(AccountStatusConstants.OpenId)]
    [InlineData(AccountStatusConstants.DormantId)]
    [InlineData(AccountStatusConstants.ClosedId)]
    [InlineData(AccountStatusConstants.CancelledId)]
    public void ToDomain_ResolvesSupportedAccountStatuses(long statusId)
    {
        var record = CreateAccount();
        record.AccountStatusId = statusId;

        var account = AccountMapper.ToDomain(record);

        Assert.Equal(statusId, account.AccountStatusId);
    }

    [Fact]
    public void ToDomain_RejectsMissingProduct()
    {
        var record = CreateAccount();
        record.Product = null;

        Assert.Throws<InvalidOperationException>(
            () => AccountMapper.ToDomain(record));
    }

    [Fact]
    public void ToDomain_RejectsProductIdentityMismatch()
    {
        var record = CreateAccount();
        record.AccountProductId = 999;

        Assert.Throws<InvalidOperationException>(
            () => AccountMapper.ToDomain(record));
    }

    [Fact]
    public void ToDomain_RejectsCurrencyIdentityMismatch()
    {
        var record = CreateAccount();
        record.CurrencyId = CurrencyConstants.EurId;

        Assert.Throws<InvalidOperationException>(
            () => AccountMapper.ToDomain(record));
    }

    [Fact]
    public void ToDomain_RejectsMissingProductCurrency()
    {
        var record = CreateAccount();
        record.Product!.Currency = null;

        Assert.Throws<InvalidOperationException>(
            () => AccountMapper.ToDomain(record));
    }

    [Fact]
    public void ToDomain_RejectsUnsupportedStatus()
    {
        var record = CreateAccount();
        record.AccountStatusId = 999;

        Assert.Throws<InvalidOperationException>(
            () => AccountMapper.ToDomain(record));
    }

    [Fact]
    public void ToDomain_RejectsNegativeBalance()
    {
        var record = CreateAccount();
        record.CurrentBalance = -1.00m;

        Assert.Throws<ArgumentOutOfRangeException>(
            () => AccountMapper.ToDomain(record));
    }

    [Fact]
    public void ToDomain_RejectsInvalidMonetaryPrecision()
    {
        var record = CreateAccount();
        record.CurrentBalance = 100.251m;

        Assert.Throws<ArgumentException>(
            () => AccountMapper.ToDomain(record));
    }

    [Fact]
    public void ToDomain_RejectsInvalidLifecycleTimestampOrder()
    {
        var record = CreateAccount();
        record.UpdatedAt = Timestamp.AddMinutes(-1);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => AccountMapper.ToDomain(record));
    }

    [Fact]
    public void ToRecord_PreservesValuesWithoutCreatingNavigation()
    {
        var domain = AccountMapper.ToDomain(CreateAccount());

        var record = AccountMapper.ToRecord(domain);

        Assert.Equal(domain.AccountId, record.AccountId);
        Assert.Equal(domain.AccountNumber, record.AccountNumber);
        Assert.Equal(domain.AccountProductId, record.AccountProductId);
        Assert.Equal(domain.AccountStatusId, record.AccountStatusId);
        Assert.Equal(domain.CurrencyId, record.CurrencyId);
        Assert.Equal(domain.Balance, record.CurrentBalance);
        Assert.Equal(domain.StatusEffectiveFrom, record.StatusEffectiveFrom);
        Assert.Equal(domain.ProductEffectiveFrom, record.ProductEffectiveFrom);
        Assert.Equal(domain.CreatedAt, record.CreatedAt);
        Assert.Equal(domain.UpdatedAt, record.UpdatedAt);
        Assert.Null(record.Product);
    }
}
