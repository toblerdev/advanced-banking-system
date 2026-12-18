using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.UnitTests.TestData;

namespace ABS.UnitTests;

public class BankAccountTests
{
    [Fact]
    public void Create_ValidInput_CreatesPendingAccount()
    {
        var product = BankAccountTestData.CreateProduct();

        var account = BankAccount.Create(
            BankAccountTestData.DefaultAccountNumber,
            product,
            BankAccountTestData.AccountCreatedAt);

        Assert.Equal(0L, account.AccountId);
        Assert.Equal("0000010001", account.AccountNumber);
        Assert.Equal(0.00m, account.Balance);
        Assert.Equal(
            AccountStatusConstants.PendingId,
            account.AccountStatusId);
        Assert.Same(AccountStatus.Pending, account.Status);
        Assert.Same(product, account.Product);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("1")]
    [InlineData("0000010001")]
    [InlineData("12345678901234567890")]
    public void Create_ValidAccountNumber_PreservesValue(
        string accountNumber)
    {
        var account = BankAccount.Create(
            accountNumber,
            BankAccountTestData.CreateProduct(),
            BankAccountTestData.AccountCreatedAt);

        Assert.Equal(accountNumber, account.AccountNumber);
    }

    [Theory]
    [InlineData(1L, 101L, "Checking")]
    [InlineData(2L, 102L, "Savings")]
    public void Create_ValidProduct_DerivesClassification(
        long accountTypeId,
        long accountProductId,
        string accountType)
    {
        var product = BankAccountTestData.CreateProduct(
            accountTypeId: accountTypeId);

        var account = BankAccount.Create(
            BankAccountTestData.DefaultAccountNumber,
            product,
            BankAccountTestData.AccountCreatedAt);

        Assert.Equal(
            accountProductId,
            account.AccountProductId);

        Assert.Equal(accountTypeId, account.AccountTypeId);
        Assert.Equal(accountType, account.AccountType);
        Assert.Equal("USD", account.CurrencyCode);
    }

    [Fact]
    public void Create_ValidTimestamp_InitializesAuditFields()
    {
        var timestamp =
            BankAccountTestData.AccountCreatedAt;

        var account = BankAccount.Create(
            BankAccountTestData.DefaultAccountNumber,
            BankAccountTestData.CreateProduct(),
            timestamp);

        Assert.Equal(timestamp, account.CreatedAt);
        Assert.Equal(timestamp, account.UpdatedAt);
        Assert.Equal(timestamp, account.StatusEffectiveFrom);
        Assert.Equal(timestamp, account.ProductEffectiveFrom);
    }

    [Fact]
    public void Create_NonUtcTimestamp_NormalizesToUtc()
    {
        var timestamp = new DateTimeOffset(
            2026, 2, 1, 8, 0, 0,
            TimeSpan.FromHours(8));

        var account = BankAccount.Create(
            BankAccountTestData.DefaultAccountNumber,
            BankAccountTestData.CreateProduct(),
            timestamp);

        Assert.Equal(
            timestamp.ToUniversalTime(),
            account.CreatedAt);

        Assert.Equal(TimeSpan.Zero, account.CreatedAt.Offset);
        Assert.Equal(TimeSpan.Zero, account.UpdatedAt.Offset);
        Assert.Equal(
            TimeSpan.Zero,
            account.StatusEffectiveFrom.Offset);
        Assert.Equal(
            TimeSpan.Zero,
            account.ProductEffectiveFrom.Offset);
    }

    [Fact]
    public void Create_ProductEffectiveAtTimestamp_Succeeds()
    {
        var timestamp =
            BankAccountTestData.AccountCreatedAt;

        var product = BankAccountTestData.CreateProduct(
            effectiveFrom: timestamp);

        var account = BankAccount.Create(
            BankAccountTestData.DefaultAccountNumber,
            product,
            timestamp);

        Assert.Same(product, account.Product);
    }

    [Theory]
    [InlineData(1L)]
    [InlineData(1001L)]
    [InlineData(2147483648L)]
    [InlineData(long.MaxValue)]
    public void Reconstitute_ValidIdentity_PreservesIdentity(
        long accountId)
    {
        var account = BankAccountTestData.RestoreAccount(
            accountId: accountId);

        Assert.Equal(accountId, account.AccountId);
    }

    [Fact]
    public void Reconstitute_ValidInput_RestoresAccount()
    {
        var account = BankAccountTestData.RestoreAccount();

        Assert.Equal(1001L, account.AccountId);
        Assert.Equal("0000010001", account.AccountNumber);
        Assert.Equal(101L, account.AccountProductId);
        Assert.Equal(1L, account.AccountTypeId);
        Assert.Equal("Checking", account.AccountType);
        Assert.Equal("USD", account.CurrencyCode);
        Assert.Equal(2500.00m, account.Balance);
        Assert.Equal(2L, account.AccountStatusId);
        Assert.Same(AccountStatus.Open, account.Status);
    }

    [Fact]
    public void Reconstitute_ZeroBalance_Succeeds()
    {
        var account = BankAccountTestData.RestoreAccount(
            balance: 0.00m);

        Assert.Equal(0.00m, account.Balance);
    }

    [Fact]
    public void Reconstitute_NonassignableProduct_Succeeds()
    {
        var product = BankAccountTestData.CreateProduct(
            isAssignable: false);

        var account = BankAccountTestData.RestoreAccount(
            product: product);

        Assert.Same(product, account.Product);
        Assert.False(account.Product.IsAssignable);
    }

    [Fact]
    public void Reconstitute_IndependentTimestamps_PreservesValues()
    {
        var createdAt =
            BankAccountTestData.AccountCreatedAt;

        var statusEffectiveFrom = createdAt.AddDays(1);
        var productEffectiveFrom = createdAt.AddDays(2);
        var updatedAt = createdAt.AddDays(3);

        var account = BankAccountTestData.RestoreAccount(
            createdAt: createdAt,
            statusEffectiveFrom: statusEffectiveFrom,
            productEffectiveFrom: productEffectiveFrom,
            updatedAt: updatedAt);

        Assert.Equal(createdAt, account.CreatedAt);
        Assert.Equal(updatedAt, account.UpdatedAt);
        Assert.Equal(
            statusEffectiveFrom,
            account.StatusEffectiveFrom);
        Assert.Equal(
            productEffectiveFrom,
            account.ProductEffectiveFrom);
    }

    [Fact]
    public void Reconstitute_NonUtcTimestamps_NormalizesToUtc()
    {
        var timestamp = new DateTimeOffset(
            2026, 2, 1, 8, 0, 0,
            TimeSpan.FromHours(8));

        var account = BankAccountTestData.RestoreAccount(
            createdAt: timestamp,
            updatedAt: timestamp.AddDays(3),
            statusEffectiveFrom: timestamp.AddDays(1),
            productEffectiveFrom: timestamp.AddDays(2));

        Assert.Equal(
            timestamp.ToUniversalTime(),
            account.CreatedAt);

        Assert.Equal(
            timestamp.AddDays(3).ToUniversalTime(),
            account.UpdatedAt);

        Assert.Equal(
            timestamp.AddDays(1).ToUniversalTime(),
            account.StatusEffectiveFrom);

        Assert.Equal(
            timestamp.AddDays(2).ToUniversalTime(),
            account.ProductEffectiveFrom);

        Assert.Equal(TimeSpan.Zero, account.CreatedAt.Offset);
        Assert.Equal(TimeSpan.Zero, account.UpdatedAt.Offset);
        Assert.Equal(
            TimeSpan.Zero,
            account.StatusEffectiveFrom.Offset);
        Assert.Equal(
            TimeSpan.Zero,
            account.ProductEffectiveFrom.Offset);
    }

    [Fact]
    public void Deposit_ValidAmount_IncreasesBalance()
    {
        var account = BankAccountTestData.RestoreAccount();

        account.Deposit(
            500.00m,
            account.UpdatedAt.AddMinutes(1),
            AccountRestrictionEvaluationTestData.CreateSnapshot(
                accountId: account.AccountId,
                effectiveAt: account.UpdatedAt.AddMinutes(1)));

        Assert.Equal(3000.00m, account.Balance);
    }

    [Fact]
    public void Deposit_ValidTimestamp_UpdatesAuditTimestamp()
    {
        var account = BankAccountTestData.RestoreAccount();

        var timestamp = account.UpdatedAt.AddMinutes(1);

        account.Deposit(
            100.00m,
            timestamp,
            AccountRestrictionEvaluationTestData.CreateSnapshot(
                accountId: account.AccountId,
                effectiveAt: timestamp));

        Assert.Equal(timestamp, account.UpdatedAt);
    }

    [Fact]
    public void Deposit_DoesNotChangeLifecycleTimestamps()
    {
        var account = BankAccountTestData.RestoreAccount();

        var createdAt = account.CreatedAt;
        var statusEffectiveFrom = account.StatusEffectiveFrom;
        var productEffectiveFrom = account.ProductEffectiveFrom;

        account.Deposit(
            100.00m,
            account.UpdatedAt.AddMinutes(1),
            AccountRestrictionEvaluationTestData.CreateSnapshot(
                accountId: account.AccountId,
                effectiveAt: account.UpdatedAt.AddMinutes(1)));

        Assert.Equal(createdAt, account.CreatedAt);
        Assert.Equal(
            statusEffectiveFrom,
            account.StatusEffectiveFrom);
        Assert.Equal(
            productEffectiveFrom,
            account.ProductEffectiveFrom);
    }

    [Fact]
    public void Deposit_NonUtcTimestamp_NormalizesToUtc()
    {
        var account = BankAccountTestData.RestoreAccount();

        var timestamp = account.UpdatedAt
            .AddMinutes(1)
            .ToOffset(TimeSpan.FromHours(8));

        account.Deposit(
            100.00m,
            timestamp,
            AccountRestrictionEvaluationTestData.CreateSnapshot(
                accountId: account.AccountId,
                effectiveAt: timestamp));

        Assert.Equal(
            timestamp.ToUniversalTime(),
            account.UpdatedAt);

        Assert.Equal(
            TimeSpan.Zero,
            account.UpdatedAt.Offset);
    }

    [Fact]
    public void Deposit_SameTimestamp_Succeeds()
    {
        var account = BankAccountTestData.RestoreAccount();

        var timestamp = account.UpdatedAt;

        account.Deposit(
            100.00m,
            timestamp,
            AccountRestrictionEvaluationTestData.CreateSnapshot(
                accountId: account.AccountId,
                effectiveAt: timestamp));

        Assert.Equal(2600.00m, account.Balance);
        Assert.Equal(timestamp, account.UpdatedAt);
    }

    [Fact]
    public void Deposit_MultipleDeposits_AccumulatesBalance()
    {
        var account = BankAccountTestData.RestoreAccount();

        account.Deposit(
            100.00m,
            account.UpdatedAt.AddMinutes(1),
            AccountRestrictionEvaluationTestData.CreateSnapshot(
                accountId: account.AccountId,
                effectiveAt: account.UpdatedAt.AddMinutes(1)));

        account.Deposit(
            200.00m,
            account.UpdatedAt.AddMinutes(1),
            AccountRestrictionEvaluationTestData.CreateSnapshot(
                accountId: account.AccountId,
                effectiveAt: account.UpdatedAt.AddMinutes(1)));

        Assert.Equal(2800.00m, account.Balance);
    }
}


public sealed class BankAccountMonetaryTests
{
    [Theory]
    [InlineData(ABS.Domain.Constants.AccountTypeConstants.CheckingId)]
    [InlineData(ABS.Domain.Constants.AccountTypeConstants.SavingsId)]
    public void Create_InheritsProductCurrency(long accountTypeId)
    {
        var product =
            BankAccountTestData.CreateProduct(
                accountTypeId: accountTypeId);

        var account =
            ABS.Domain.Entities.BankAccount.Create(
                BankAccountTestData.DefaultAccountNumber,
                product,
                BankAccountTestData.AccountCreatedAt);

        Assert.Same(product.Currency, account.Currency);
        Assert.Equal(product.CurrencyId, account.CurrencyId);
        Assert.Equal("USD", account.CurrencyCode);
        Assert.Equal(2, account.Currency.MinorUnitDigits);
    }

    [Fact]
    public void Create_InitializesCurrencyAwareZero()
    {
        var product = BankAccountTestData.CreateProduct();

        var account =
            ABS.Domain.Entities.BankAccount.Create(
                BankAccountTestData.DefaultAccountNumber,
                product,
                BankAccountTestData.AccountCreatedAt);

        Assert.Equal(
            ABS.Domain.ValueObjects.Money.Zero(product.Currency),
            account.CurrentBalance);

        Assert.Same(
            account.Currency,
            account.CurrentBalance.Currency);

        Assert.Equal(0m, account.Balance);
    }

    public static TheoryData<decimal> ValidBalances =>
        new()
        {
            0m,
            0.01m,
            0.10m,
            100.25m,
            100.2500m,
            2500.99m,
            999_999_999_999_999.99m
        };

    [Theory]
    [MemberData(nameof(ValidBalances))]
    public void Reconstitute_RestoresExactMonetaryBalance(
        decimal balance)
    {
        var account =
            BankAccountTestData.RestoreAccount(
                balance: balance);

        Assert.Equal(balance, account.Balance);
        Assert.Equal(balance, account.CurrentBalance.Amount);

        Assert.Same(
            account.Currency,
            account.CurrentBalance.Currency);

        Assert.Same(
            account.Product.Currency,
            account.Currency);
    }

    public static TheoryData<decimal, decimal, decimal>
        DepositCases =>
        new()
        {
            { 0m, 0.01m, 0.01m },
            { 0.10m, 0.20m, 0.30m },
            { 100m, 0.01m, 100.01m },
            { 100m, 100.2500m, 200.25m },
            { 2500m, 125.75m, 2625.75m },
            { 2500.99m, 0.01m, 2501m },
            {
                999_999_999_999_999.98m,
                0.01m,
                999_999_999_999_999.99m
            },
            {
                0m,
                999_999_999_999_999.99m,
                999_999_999_999_999.99m
            }
        };

    [Theory]
    [MemberData(nameof(DepositCases))]
    public void Deposit_UsesExactMonetaryArithmetic(
        decimal initialBalance,
        decimal depositAmount,
        decimal expectedBalance)
    {
        var account =
            BankAccountTestData.RestoreAccount(
                balance: initialBalance);

        var originalBalance = account.CurrentBalance;
        var originalCurrency = account.Currency;
        var timestamp = account.UpdatedAt.AddMinutes(1);

        account.Deposit(
            depositAmount,
            timestamp,
            AccountRestrictionEvaluationTestData.CreateSnapshot(
                accountId: account.AccountId,
                effectiveAt: timestamp));

        Assert.Equal(expectedBalance, account.Balance);

        Assert.Equal(
            expectedBalance,
            account.CurrentBalance.Amount);

        Assert.NotSame(
            originalBalance,
            account.CurrentBalance);

        Assert.Equal(
            initialBalance,
            originalBalance.Amount);

        Assert.Same(originalCurrency, account.Currency);

        Assert.Same(
            originalCurrency,
            account.CurrentBalance.Currency);

        Assert.Equal(timestamp, account.UpdatedAt);
    }

    [Fact]
    public void Deposit_RepeatedCentDepositsRemainExact()
    {
        var account =
            BankAccountTestData.RestoreAccount(balance: 0m);

        for (int index = 0; index < 100; index++)
        {
            var timestamp = account.UpdatedAt.AddSeconds(1);

            account.Deposit(
                0.01m,
                timestamp,
                AccountRestrictionEvaluationTestData.CreateSnapshot(
                    accountId: account.AccountId,
                    effectiveAt: timestamp));
        }

        Assert.Equal(1m, account.Balance);
        Assert.Equal(1m, account.CurrentBalance.Amount);
    }

    [Fact]
    public void Deposit_DoesNotModifyAnotherAccount()
    {
        var first =
            BankAccountTestData.RestoreAccount(balance: 100m);

        var second =
            BankAccountTestData.RestoreAccount(balance: 100m);

        var secondBalance = second.CurrentBalance;
        var secondUpdatedAt = second.UpdatedAt;
        var timestamp = first.UpdatedAt.AddMinutes(1);

        first.Deposit(
            25.50m,
            timestamp,
            AccountRestrictionEvaluationTestData.CreateSnapshot(
                accountId: first.AccountId,
                effectiveAt: timestamp));

        Assert.Equal(125.50m, first.Balance);
        Assert.Equal(100m, second.Balance);
        Assert.Same(secondBalance, second.CurrentBalance);
        Assert.Equal(secondUpdatedAt, second.UpdatedAt);
    }

    [Theory]
    [InlineData("Currency")]
    [InlineData("CurrencyId")]
    [InlineData("CurrencyCode")]
    [InlineData("Balance")]
    public void MonetaryProperties_AreReadOnly(
        string propertyName)
    {
        var property =
            typeof(ABS.Domain.Entities.BankAccount)
                .GetProperty(propertyName);

        Assert.NotNull(property);
        Assert.False(property.CanWrite);
    }

    [Fact]
    public void CurrentBalance_HasPrivateSetter()
    {
        var property =
            typeof(ABS.Domain.Entities.BankAccount)
                .GetProperty("CurrentBalance");

        Assert.NotNull(property);

        Assert.Equal(
            typeof(ABS.Domain.ValueObjects.Money),
            property.PropertyType);

        Assert.NotNull(property.SetMethod);
        Assert.True(property.SetMethod.IsPrivate);
    }

    [Fact]
    public void Currency_UsesApprovedReferenceType()
    {
        var property =
            typeof(ABS.Domain.Entities.BankAccount)
                .GetProperty("Currency");

        Assert.NotNull(property);

        Assert.Equal(
            typeof(ABS.Domain.Entities.Currency),
            property.PropertyType);
    }

    [Fact]
    public void CurrencyId_UsesLongIdentity()
    {
        var property =
            typeof(ABS.Domain.Entities.BankAccount)
                .GetProperty("CurrencyId");

        Assert.NotNull(property);
        Assert.Equal(typeof(long), property.PropertyType);
    }

    [Fact]
    public void Balance_RemainsDecimalProjection()
    {
        var property =
            typeof(ABS.Domain.Entities.BankAccount)
                .GetProperty("Balance");

        Assert.NotNull(property);
        Assert.Equal(typeof(decimal), property.PropertyType);
        Assert.False(property.CanWrite);
    }

    [Fact]
    public void Account_HasNoIndependentDecimalBalanceStorage()
    {
        var fields =
            typeof(ABS.Domain.Entities.BankAccount)
                .GetFields(
                    System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.Public |
                    System.Reflection.BindingFlags.NonPublic);

        Assert.DoesNotContain(
            fields,
            field => field.FieldType == typeof(decimal));

        Assert.Single(
            fields,
            field => field.FieldType ==
                typeof(ABS.Domain.ValueObjects.Money));
    }

    [Fact]
    public void Account_CurrencyBackingFieldIsImmutable()
    {
        var fields =
            typeof(ABS.Domain.Entities.BankAccount)
                .GetFields(
                    System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.NonPublic);

        var currencyField = Assert.Single(
            fields,
            field => field.FieldType ==
                typeof(ABS.Domain.Entities.Currency));

        Assert.True(currencyField.IsInitOnly);
    }
}
