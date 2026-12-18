using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Domain.ValueObjects;
using Xunit;

namespace ABS.UnitTests;

public class AccountLifecycleOpeningTests
{
    [Theory]
    [InlineData(AccountTypeConstants.CheckingId)]
    [InlineData(AccountTypeConstants.SavingsId)]
    public void OpenAccount_AcceptsSupportedAccountTypes(
        long accountTypeId)
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                product:
                    ProductConfigurationTestData.CreateProduct(
                        accountTypeId: accountTypeId));

        AccountLifecycleTransition transition = Open(account);

        Assert.Equal(
            AccountStatusConstants.OpenId,
            account.AccountStatusId);

        Assert.Equal(
            AccountStatusConstants.OpenId,
            transition.NewAccountStatusId);

        Assert.Equal(accountTypeId, account.AccountTypeId);

        Assert.Empty(
            transition.RelationshipArchivalInstructions);
    }

    [Theory]
    [InlineData(9999, 25000, false)]
    [InlineData(10000, 24999, false)]
    [InlineData(10000, 25000, true)]
    [InlineData(10001, 25001, true)]
    [InlineData(0, 25000, false)]
    [InlineData(10000, 0, false)]
    [InlineData(-1, 25000, false)]
    [InlineData(10000, -1, false)]
    [InlineData(25000, 10000, false)]
    public void OpenAccount_EnforcesIndependentFundingThresholds(
        int qualifyingFundingCents,
        int resultingBalanceCents,
        bool expectedSuccess)
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                product:
                    ProductConfigurationTestData.CreateProduct(
                        minimumOpeningDeposit: 100.00m,
                        minimumBalance: 250.00m));

        AccountOpeningFundingEvidence funding =
            AccountLifecycleTestData.CreateFunding(
                qualifyingOpeningFunding:
                    qualifyingFundingCents / 100m,
                resultingLedgerBalance:
                    resultingBalanceCents / 100m);

        if (!expectedSuccess)
        {
            AssertRejected<InvalidOperationException>(
                account,
                () => Open(account, funding: funding));

            return;
        }

        Open(account, funding: funding);

        Assert.Equal(
            AccountStatusConstants.OpenId,
            account.AccountStatusId);

        Assert.Equal(0.00m, account.Balance);
    }

    [Theory]
    [InlineData(0, 0, true)]
    [InlineData(-1, 0, false)]
    [InlineData(0, -1, false)]
    public void OpenAccount_RespectsExplicitZeroRequirements(
        int fundingCents,
        int balanceCents,
        bool expectedSuccess)
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount();

        AccountOpeningFundingEvidence funding =
            AccountLifecycleTestData.CreateFunding(
                qualifyingOpeningFunding: fundingCents / 100m,
                resultingLedgerBalance: balanceCents / 100m);

        if (expectedSuccess)
        {
            Open(account, funding: funding);

            Assert.Equal(
                AccountStatusConstants.OpenId,
                account.AccountStatusId);

            Assert.Equal(0.00m, account.Balance);
        }
        else
        {
            AssertRejected<InvalidOperationException>(
                account,
                () => Open(account, funding: funding));
        }
    }

    [Fact]
    public void OpenAccount_DoesNotModifyExistingLedgerBalance()
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                balance: 20.00m,
                product:
                    ProductConfigurationTestData.CreateProduct(
                        minimumOpeningDeposit: 100.00m,
                        minimumBalance: 120.00m));

        Open(
            account,
            funding:
                AccountLifecycleTestData.CreateFunding(
                    qualifyingOpeningFunding: 100.00m,
                    resultingLedgerBalance: 120.00m));

        Assert.Equal(20.00m, account.Balance);

        Assert.Equal(
            AccountStatusConstants.OpenId,
            account.AccountStatusId);
    }

    [Fact]
    public void OpenAccount_RejectsUnassignedAccountIdentity()
    {
        BankAccount account = BankAccount.Create(
            "00001001",
            ProductConfigurationTestData.CreateProduct(),
            AccountLifecycleTestData.Timestamp);

        AssertRejected<InvalidOperationException>(
            account,
            () => Open(account));
    }

    [Fact]
    public void OpenAccount_RejectsNonassignableProduct()
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                product:
                    ProductConfigurationTestData.CreateProduct(
                        isAssignable: false));

        AssertRejected<InvalidOperationException>(
            account,
            () => Open(account));
    }

    [Fact]
    public void OpenAccount_RejectsFutureProductDefinition()
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                product:
                    ProductConfigurationTestData.CreateProduct(
                        effectiveFrom:
                            AccountLifecycleTestData.EffectiveAt
                                .AddTicks(1)));

        AssertRejected<ArgumentException>(
            account,
            () => Open(account));
    }

    [Fact]
    public void OpenAccount_RejectsFutureBankConfiguration()
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount();

        BankConfiguration configuration =
            ProductConfigurationTestData.CreateBankConfiguration(
                effectiveFrom:
                    AccountLifecycleTestData.EffectiveAt.AddTicks(1));

        AssertRejected<ArgumentException>(
            account,
            () => Open(account, configuration: configuration));
    }

    [Theory]
    [InlineData(CustomerStatusConstants.PendingId)]
    [InlineData(CustomerStatusConstants.InactiveId)]
    [InlineData(CustomerStatusConstants.DeceasedId)]
    public void OpenAccount_RejectsNonactiveCustomer(
        long customerStatusId)
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount();

        Customer customer =
            CustomerAccountTestData.CreateCustomer(
                customerId: AccountLifecycleTestData.CustomerId,
                customerStatusId: customerStatusId,
                timestamp: AccountLifecycleTestData.Timestamp);

        AssertRejected<InvalidOperationException>(
            account,
            () => Open(account, customers: [customer]));
    }

    [Fact]
    public void OpenAccount_RejectsFutureCustomerActivation()
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount();

        DateTimeOffset futureActivation =
            AccountLifecycleTestData.EffectiveAt.AddTicks(1);

        Customer customer =
            Customer.ReconstituteIndividual(
                customerId: AccountLifecycleTestData.CustomerId,
                customerNumber: "CUST-4201",
                customerTypeId:
                    CustomerTypeConstants.IndividualId,
                customerStatusId:
                    CustomerStatusConstants.ActiveId,
                firstName: "Test",
                middleName: null,
                lastName: "Customer",
                dateOfBirth: new DateOnly(1985, 1, 1),
                currentDate: new DateOnly(2027, 2, 5),
                statusEffectiveFrom: futureActivation,
                createdAt: AccountLifecycleTestData.Timestamp,
                updatedAt: futureActivation);

        AssertRejected<InvalidOperationException>(
            account,
            () => Open(account, customers: [customer]));
    }

    [Fact]
    public void OpenAccount_RejectsProductDisallowingIndividuals()
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                product:
                    ProductConfigurationTestData.CreateProduct(
                        allowIndividualCustomers: false));

        AssertRejected<InvalidOperationException>(
            account,
            () => Open(account));
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("wrong")]
    [InlineData("duplicate")]
    [InlineData("null")]
    [InlineData("unassigned")]
    public void OpenAccount_RejectsInvalidCustomerDefinitions(
        string scenario)
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount();

        Customer customer =
            AccountLifecycleTestData.CreateCustomer();

        Customer[] customers = scenario switch
        {
            "missing" => [],

            "wrong" =>
                [AccountLifecycleTestData.CreateCustomer(
                    customerId:
                        AccountLifecycleTestData.CustomerId + 1)],

            "duplicate" => [customer, customer],

            "null" => [null!],

            "unassigned" =>
                [Customer.CreateIndividual(
                    customerNumber: "CUST-UNASSIGNED",
                    firstName: "Test",
                    middleName: null,
                    lastName: "Customer",
                    dateOfBirth: new DateOnly(1985, 1, 1),
                    currentDate: new DateOnly(2026, 1, 1),
                    timestamp: AccountLifecycleTestData.Timestamp)],

            _ => throw new ArgumentOutOfRangeException(
                nameof(scenario))
        };

        AssertRejected<ArgumentException>(
            account,
            () => Open(account, customers: customers));
    }

    [Fact]
    public void OpenAccount_RejectsRelationshipBeforeCustomerCreation()
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount();

        Customer customer =
            CustomerAccountTestData.CreateCustomer(
                timestamp:
                    AccountLifecycleTestData.Timestamp.AddDays(1));

        AssertRejected<ArgumentException>(
            account,
            () => Open(account, customers: [customer]));
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("wrong")]
    [InlineData("duplicate")]
    [InlineData("null")]
    public void OpenAccount_RejectsInvalidRelationshipRoleDefinitions(
        string scenario)
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount();

        RelationshipRole role =
            AccountLifecycleTestData.CreateRole();

        RelationshipRole[] roles = scenario switch
        {
            "missing" => [],

            "wrong" =>
                [CustomerAccountTestData.CreateRole(
                    relationshipRoleId:
                        AccountLifecycleTestData.RelationshipRoleId + 1,
                    timestamp: AccountLifecycleTestData.Timestamp)],

            "duplicate" => [role, role],

            "null" => [null!],

            _ => throw new ArgumentOutOfRangeException(
                nameof(scenario))
        };

        AssertRejected<ArgumentException>(
            account,
            () => Open(account, roles: roles));
    }

    [Fact]
    public void OpenAccount_RejectsRetiredRelationshipRole()
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount();

        RelationshipRole role =
            CustomerAccountTestData.CreateRole(
                isAssignable: false,
                timestamp: AccountLifecycleTestData.Timestamp);

        AssertRejected<InvalidOperationException>(
            account,
            () => Open(account, roles: [role]));
    }

    [Fact]
    public void OpenAccount_RejectsBorrowerRelationshipRole()
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount();

        RelationshipRole role =
            CustomerAccountTestData.CreateRole(
                isPrimaryOwner: false,
                isPrimaryBorrower: true,
                timestamp: AccountLifecycleTestData.Timestamp);

        AssertRejected<InvalidOperationException>(
            account,
            () => Open(account, roles: [role]));
    }

    [Fact]
    public void OpenAccount_RejectsFutureRelationshipRole()
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount();

        RelationshipRole role =
            CustomerAccountTestData.CreateRole(
                timestamp:
                    AccountLifecycleTestData.EffectiveAt.AddTicks(1));

        AssertRejected<ArgumentException>(
            account,
            () => Open(account, roles: [role]));
    }

    [Theory]
    [InlineData(0, 0, null, 3, false)]
    [InlineData(0, 1, null, 3, false)]
    [InlineData(2, 0, null, 3, false)]
    [InlineData(1, 0, 0, 3, true)]
    [InlineData(1, 1, 0, 3, false)]
    [InlineData(1, 2, null, 2, true)]
    [InlineData(1, 3, null, 2, false)]
    [InlineData(1, 3, 3, 0, true)]
    [InlineData(1, 2, 1, 3, false)]
    [InlineData(1, 0, null, 0, true)]
    public void OpenAccount_EnforcesEffectiveOwnershipLimits(
        int primaryOwnerCount,
        int jointOwnerCount,
        int? productLimit,
        int bankLimit,
        bool expectedSuccess)
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                product:
                    ProductConfigurationTestData.CreateProduct(
                        maxJointOwners: productLimit));

        BankConfiguration configuration =
            ProductConfigurationTestData.CreateBankConfiguration(
                defaultMaxJointOwners: bankLimit);

        RelationshipRole primaryRole =
            AccountLifecycleTestData.CreateRole();

        RelationshipRole jointRole =
            CustomerAccountTestData.CreateRole(
                relationshipRoleId:
                    AccountLifecycleTestData.RelationshipRoleId + 1,
                isPrimaryOwner: false,
                isJointOwner: true,
                timestamp: AccountLifecycleTestData.Timestamp);

        int relationshipCount =
            primaryOwnerCount + jointOwnerCount;

        Customer[] customers =
            Enumerable.Range(0, relationshipCount)
                .Select(index =>
                    AccountLifecycleTestData.CreateCustomer(
                        customerId:
                            AccountLifecycleTestData.CustomerId + index))
                .ToArray();

        CustomerAccount[] relationships =
            customers.Select((customer, index) =>
                AccountLifecycleTestData.CreateRelationship(
                    customerId: customer.CustomerId,
                    relationshipRoleId:
                        index < primaryOwnerCount
                            ? primaryRole.RelationshipRoleId
                            : jointRole.RelationshipRoleId))
                .ToArray();

        AccountLifecycleRelationshipSnapshot snapshot =
            AccountLifecycleTestData.CreateSnapshot(
                relationships: relationships);

        RelationshipRole[] roles = [primaryRole, jointRole];

        if (!expectedSuccess)
        {
            AssertRejected<InvalidOperationException>(
                account,
                () => Open(
                    account,
                    snapshot,
                    customers,
                    roles,
                    configuration));

            return;
        }

        Open(
            account,
            snapshot,
            customers,
            roles,
            configuration);

        Assert.Equal(
            AccountStatusConstants.OpenId,
            account.AccountStatusId);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(false, false)]
    public void OpenAccount_RejectsUnconfirmedRelationshipSnapshot(
        bool isComplete,
        bool isVerified)
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount();

        AccountLifecycleRelationshipSnapshot snapshot =
            AccountLifecycleTestData.CreateSnapshot(
                isComplete: isComplete,
                isVerified: isVerified);

        AssertRejected<InvalidOperationException>(
            account,
            () => Open(account, snapshot: snapshot));
    }

    [Fact]
    public void OpenAccount_RejectsSnapshotForAnotherAccount()
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount();

        long otherAccountId =
            AccountLifecycleTestData.AccountId + 1;

        AccountLifecycleRelationshipSnapshot snapshot =
            AccountLifecycleTestData.CreateSnapshot(
                relationships:
                    [AccountLifecycleTestData.CreateRelationship(
                        accountId: otherAccountId)],
                accountId: otherAccountId);

        AssertRejected<ArgumentException>(
            account,
            () => Open(account, snapshot: snapshot));
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(false, false)]
    public void OpenAccount_RejectsUnconfirmedFunding(
        bool isComplete,
        bool isVerified)
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount();

        AccountOpeningFundingEvidence funding =
            AccountLifecycleTestData.CreateFunding(
                isComplete: isComplete,
                isVerified: isVerified);

        AssertRejected<InvalidOperationException>(
            account,
            () => Open(account, funding: funding));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OpenAccount_RejectsFundingOutsidePendingPeriod(
        bool futureEvidence)
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount();

        DateTimeOffset verifiedAt = futureEvidence
            ? AccountLifecycleTestData.EffectiveAt.AddTicks(1)
            : AccountLifecycleTestData.Timestamp.AddTicks(-1);

        AccountOpeningFundingEvidence funding =
            AccountLifecycleTestData.CreateFunding(
                verifiedAt: verifiedAt);

        AssertRejected<ArgumentOutOfRangeException>(
            account,
            () => Open(account, funding: funding));
    }

    [Fact]
    public void OpenAccount_AcceptsFundingAtPendingPeriodStart()
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount();

        Open(
            account,
            funding:
                AccountLifecycleTestData.CreateFunding(
                    verifiedAt: account.StatusEffectiveFrom));

        Assert.Equal(
            AccountStatusConstants.OpenId,
            account.AccountStatusId);
    }

    [Fact]
    public void OpenAccount_RejectsFundingForAnotherAccount()
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount();

        AccountOpeningFundingEvidence funding =
            AccountLifecycleTestData.CreateFunding(
                accountId: account.AccountId + 1);

        AssertRejected<ArgumentException>(
            account,
            () => Open(account, funding: funding));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OpenAccount_RejectsRelationshipOutsideLifecycle(
        bool futureRelationship)
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount();

        DateTimeOffset relationshipEffectiveFrom =
            futureRelationship
                ? AccountLifecycleTestData.EffectiveAt.AddTicks(1)
                : account.CreatedAt.AddTicks(-1);

        AccountLifecycleRelationshipSnapshot snapshot =
            AccountLifecycleTestData.CreateSnapshot(
                relationships:
                    [AccountLifecycleTestData.CreateRelationship(
                        effectiveFrom: relationshipEffectiveFrom)]);

        AssertRejected<ArgumentException>(
            account,
            () => Open(account, snapshot: snapshot));
    }

    [Fact]
    public void OpenAccount_AcceptsRelationshipEffectiveAtOpening()
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount();

        AccountLifecycleRelationshipSnapshot snapshot =
            AccountLifecycleTestData.CreateSnapshot(
                relationships:
                    [AccountLifecycleTestData.CreateRelationship(
                        effectiveFrom:
                            AccountLifecycleTestData.EffectiveAt)]);

        Open(account, snapshot: snapshot);

        Assert.Equal(
            AccountStatusConstants.OpenId,
            account.AccountStatusId);
    }

    [Fact]
    public void OpenAccount_RejectsMissingFundingEvidence()
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount();

        AssertRejected<ArgumentNullException>(
            account,
            () => account.OpenAccount(
                AccountLifecycleTestData.CreateSnapshot(),
                [AccountLifecycleTestData.CreateCustomer()],
                [AccountLifecycleTestData.CreateRole()],
                ProductConfigurationTestData.CreateBankConfiguration(),
                null!,
                AccountLifecycleTestData.CreateContext()));
    }


    [Theory]
    [InlineData("EUR")]
    [InlineData("JPY")]
    [InlineData("KWD")]
    public void OpenAccount_RejectsIncompatibleFundingCurrency(
        string currencyCode)
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount();

        Currency currency = Currency.Resolve(
            currencyCode,
            AccountLifecycleTestData.Timestamp);

        Money zero = Money.Zero(currency);

        var funding = AccountOpeningFundingEvidence.Create(
            account.AccountId,
            AccountLifecycleTestData.EffectiveAt,
            zero,
            zero,
            true,
            true);

        var before =
            AccountLifecycleTestData.CaptureState(account);

        Money originalBalance = account.CurrentBalance;

        var exception = Assert.Throws<InvalidOperationException>(
            () => Open(account, funding: funding));

        Assert.Equal(
            "Opening funding evidence currency does not match the account currency.",
            exception.Message);

        Assert.Equal(
            before,
            AccountLifecycleTestData.CaptureState(account));

        Assert.Same(originalBalance, account.CurrentBalance);
    }

    [Theory]
    [InlineData("0.00")]
    [InlineData("100.25")]
    [InlineData("999999999999999.99")]
    public void OpenAccount_AcceptsEquivalentUsdDefinitions(
        string input)
    {
        decimal amount = decimal.Parse(
            input,
            System.Globalization.CultureInfo.InvariantCulture);

        BankAccount account =
            AccountLifecycleTestData.CreateAccount();

        Currency currency = Currency.CreateUsd(
            AccountLifecycleTestData.EffectiveAt);

        Money fundingAmount = Money.Create(amount, currency);

        var funding = AccountOpeningFundingEvidence.Create(
            account.AccountId,
            AccountLifecycleTestData.EffectiveAt,
            fundingAmount,
            fundingAmount,
            true,
            true);

        Money originalBalance = account.CurrentBalance;

        Assert.NotSame(account.Currency, currency);

        Assert.True(
            account.Currency.HasSameDefinition(currency));

        Open(account, funding: funding);

        Assert.Equal(
            AccountStatusConstants.OpenId,
            account.AccountStatusId);

        Assert.Same(originalBalance, account.CurrentBalance);
        Assert.Equal(0m, account.Balance);
    }

    [Theory]
    [InlineData("EUR")]
    [InlineData("JPY")]
    [InlineData("KWD")]
    public void OpenAccount_CanRecoverAfterCurrencyRejection(
        string currencyCode)
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount();

        Money invalidZero = Money.Zero(
            Currency.Resolve(
                currencyCode,
                AccountLifecycleTestData.Timestamp));

        var invalidFunding = AccountOpeningFundingEvidence.Create(
            account.AccountId,
            AccountLifecycleTestData.EffectiveAt,
            invalidZero,
            invalidZero,
            true,
            true);

        Money originalBalance = account.CurrentBalance;

        AssertRejected<InvalidOperationException>(
            account,
            () => Open(account, funding: invalidFunding));

        Assert.Same(originalBalance, account.CurrentBalance);

        Open(account);

        Assert.Equal(
            AccountStatusConstants.OpenId,
            account.AccountStatusId);

        Assert.Same(originalBalance, account.CurrentBalance);
    }

    [Theory]
    [InlineData("0.00", "0.00", true)]
    [InlineData("-0.01", "0.00", false)]
    [InlineData("0.00", "-0.01", false)]
    [InlineData("0.01", "0.01", true)]
    public void OpenAccount_EnforcesMonetaryMinimumBoundaries(
        string fundingInput,
        string balanceInput,
        bool eligible)
    {
        var culture =
            System.Globalization.CultureInfo.InvariantCulture;

        BankAccount account =
            AccountLifecycleTestData.CreateAccount();

        var funding = AccountOpeningFundingEvidence.Create(
            account.AccountId,
            AccountLifecycleTestData.EffectiveAt,
            Money.Create(
                decimal.Parse(fundingInput, culture),
                account.Currency),
            Money.Create(
                decimal.Parse(balanceInput, culture),
                account.Currency),
            true,
            true);

        Money originalBalance = account.CurrentBalance;

        if (eligible)
        {
            Open(account, funding: funding);

            Assert.Equal(
                AccountStatusConstants.OpenId,
                account.AccountStatusId);
        }
        else
        {
            AssertRejected<InvalidOperationException>(
                account,
                () => Open(account, funding: funding));
        }

        Assert.Same(originalBalance, account.CurrentBalance);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(false, false)]
    public void OpenAccount_ValidatesEvidenceBeforeCurrency(
        bool complete,
        bool verified)
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount();

        Money zero = Money.Zero(
            Currency.Resolve(
                "EUR",
                AccountLifecycleTestData.Timestamp));

        var funding = AccountOpeningFundingEvidence.Create(
            account.AccountId,
            AccountLifecycleTestData.EffectiveAt,
            zero,
            zero,
            complete,
            verified);

        var before =
            AccountLifecycleTestData.CaptureState(account);

        Money originalBalance = account.CurrentBalance;

        var exception = Assert.Throws<InvalidOperationException>(
            () => Open(account, funding: funding));

        Assert.Equal(
            "Complete and verified opening funding evidence is required.",
            exception.Message);

        Assert.Equal(
            before,
            AccountLifecycleTestData.CaptureState(account));

        Assert.Same(originalBalance, account.CurrentBalance);
    }

    private static AccountLifecycleTransition Open(
        BankAccount account,
        AccountLifecycleRelationshipSnapshot? snapshot = null,
        IReadOnlyCollection<Customer>? customers = null,
        IReadOnlyCollection<RelationshipRole>? roles = null,
        BankConfiguration? configuration = null,
        AccountOpeningFundingEvidence? funding = null,
        AccountLifecycleChangeContext? context = null)
    {
        return account.OpenAccount(
            snapshot ??
                AccountLifecycleTestData.CreateSnapshot(),
            customers ??
                [AccountLifecycleTestData.CreateCustomer()],
            roles ??
                [AccountLifecycleTestData.CreateRole()],
            configuration ??
                ProductConfigurationTestData.CreateBankConfiguration(),
            funding ??
                AccountLifecycleTestData.CreateFunding(),
            context ??
                AccountLifecycleTestData.CreateContext());
    }

    private static void AssertRejected<TException>(
        BankAccount account,
        Action operation)
        where TException : Exception
    {
        var before =
            AccountLifecycleTestData.CaptureState(account);

        Assert.Throws<TException>(operation);

        Assert.Equal(
            before,
            AccountLifecycleTestData.CaptureState(account));
    }
}
