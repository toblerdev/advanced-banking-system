using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Domain.ValueObjects;
using Xunit;

namespace ABS.UnitTests;

public class AccountLifecycleTerminationTests
{
    [Theory]
    [InlineData(AccountStatusConstants.OpenId)]
    [InlineData(AccountStatusConstants.DormantId)]
    [InlineData(AccountStatusConstants.PendingId)]
    public void Terminate_ArchivesAllRelationshipsInDeterministicOrder(
        long startingStatusId)
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: GetStartingStatus(startingStatusId));

        RelationshipRole primaryRole =
            AccountLifecycleTestData.CreateRole();

        RelationshipRole retiredJointRole =
            CustomerAccountTestData.CreateRole(
                relationshipRoleId: 3102L,
                isPrimaryOwner: false,
                isJointOwner: true,
                isAssignable: false,
                timestamp: AccountLifecycleTestData.Timestamp);

        RelationshipRole nonOwnerRole =
            CustomerAccountTestData.CreateRole(
                relationshipRoleId: 3103L,
                isPrimaryOwner: false,
                timestamp: AccountLifecycleTestData.Timestamp);

        CustomerAccount[] relationships =
        [
            AccountLifecycleTestData.CreateRelationship(
                customerId: 4203L,
                relationshipRoleId:
                    nonOwnerRole.RelationshipRoleId),

            AccountLifecycleTestData.CreateRelationship(
                customerId: 4201L,
                relationshipRoleId:
                    primaryRole.RelationshipRoleId),

            AccountLifecycleTestData.CreateRelationship(
                customerId: 4202L,
                relationshipRoleId:
                    retiredJointRole.RelationshipRoleId)
        ];

        AccountLifecycleRelationshipSnapshot snapshot =
            AccountLifecycleTestData.CreateSnapshot(
                relationships: relationships);

        var before =
            AccountLifecycleTestData.CaptureState(account);

        AccountLifecycleTransition transition =
            Terminate(account, snapshot: snapshot);

        long expectedStatusId =
            startingStatusId == AccountStatusConstants.PendingId
                ? AccountStatusConstants.CancelledId
                : AccountStatusConstants.ClosedId;

        Assert.Equal(
            expectedStatusId,
            account.AccountStatusId);

        Assert.Equal(
            startingStatusId,
            transition.PreviousAccountStatusId);

        Assert.Equal(
            expectedStatusId,
            transition.NewAccountStatusId);

        Assert.Equal(
            new long[] { 4201L, 4202L, 4203L },
            transition.RelationshipArchivalInstructions
                .Select(item => item.CustomerId)
                .ToArray());

        foreach (AccountRelationshipArchivalInstruction instruction
            in transition.RelationshipArchivalInstructions)
        {
            CustomerAccount original =
                relationships.Single(item =>
                    item.CustomerId == instruction.CustomerId);

            Assert.Equal(
                original.AccountId,
                instruction.AccountId);

            Assert.Equal(
                original.RelationshipRoleId,
                instruction.RelationshipRoleId);

            Assert.Equal(
                original.EffectiveFrom,
                instruction.EffectiveFrom);

            Assert.Equal(
                transition.EffectiveAt,
                instruction.EffectiveTo);
        }

        Assert.Equal(
            new long[] { 4203L, 4201L, 4202L },
            relationships
                .Select(item => item.CustomerId)
                .ToArray());

        Assert.Equal(3, snapshot.Relationships.Count);

        Assert.Equal(before.AccountId, account.AccountId);

        Assert.Equal(before.AccountNumber, account.AccountNumber);

        Assert.Same(before.Product, account.Product);

        Assert.Equal(before.Balance, account.Balance);

        Assert.Equal(before.CreatedAt, account.CreatedAt);

        Assert.Equal(
            before.ProductEffectiveFrom,
            account.ProductEffectiveFrom);

        Assert.Equal(
            transition.EffectiveAt,
            account.StatusEffectiveFrom);

        Assert.Equal(
            transition.EffectiveAt,
            account.UpdatedAt);
    }

    [Theory]
    [InlineData(AccountStatusConstants.PendingId)]
    [InlineData(AccountStatusConstants.OpenId)]
    [InlineData(AccountStatusConstants.DormantId)]
    public void Terminate_AcceptsConfirmedEmptyRelationshipSnapshot(
        long startingStatusId)
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: GetStartingStatus(startingStatusId));

        AccountLifecycleTransition transition =
            Terminate(
                account,
                snapshot:
                    AccountLifecycleTestData.CreateSnapshot(
                        relationships: []));

        Assert.Equal(
            startingStatusId == AccountStatusConstants.PendingId
                ? AccountStatusConstants.CancelledId
                : AccountStatusConstants.ClosedId,
            account.AccountStatusId);

        Assert.Empty(
            transition.RelationshipArchivalInstructions);
    }

    [Theory]
    [InlineData(AccountStatusConstants.PendingId)]
    [InlineData(AccountStatusConstants.OpenId)]
    [InlineData(AccountStatusConstants.DormantId)]
    public void Terminate_DoesNotReapplyProductOpeningEligibility(
        long startingStatusId)
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: GetStartingStatus(startingStatusId),
                product:
                    ProductConfigurationTestData.CreateProduct(
                        minimumOpeningDeposit: 100.00m,
                        minimumBalance: 500.00m,
                        allowIndividualCustomers: false,
                        isAssignable: false));

        AccountLifecycleTransition transition =
            Terminate(account);

        Assert.Equal(
            startingStatusId == AccountStatusConstants.PendingId
                ? AccountStatusConstants.CancelledId
                : AccountStatusConstants.ClosedId,
            transition.NewAccountStatusId);

        Assert.Equal(0.00m, account.Balance);
    }

    [Theory]
    [InlineData(false, 1)]
    [InlineData(true, 1)]
    [InlineData(false, 100)]
    [InlineData(true, 100)]
    [InlineData(false, 50000)]
    [InlineData(true, 50000)]
    public void Terminate_RejectsEveryNonzeroLedgerBalance(
        bool cancel,
        int balanceCents)
    {
        decimal balance = balanceCents / 100m;

        BankAccount account =
            CreateTerminalCandidate(
                cancel,
                balance: balance);

        AccountClosureFinancialClearance financial =
            AccountLifecycleTestData.CreateFinancialClearance(
                ledgerBalance: balance);

        AssertRejected<InvalidOperationException>(
            account,
            () => Terminate(account, financial: financial));
    }

    [Theory]
    [InlineData(false, -1)]
    [InlineData(true, -1)]
    [InlineData(false, 1)]
    [InlineData(true, 1)]
    [InlineData(false, 50000)]
    [InlineData(true, 50000)]
    public void Terminate_RejectsInconsistentVerifiedLedgerBalance(
        bool cancel,
        int verifiedBalanceCents)
    {
        BankAccount account =
            CreateTerminalCandidate(cancel);

        AccountClosureFinancialClearance financial =
            AccountLifecycleTestData.CreateFinancialClearance(
                ledgerBalance:
                    verifiedBalanceCents / 100m);

        AssertRejected<InvalidOperationException>(
            account,
            () => Terminate(account, financial: financial));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Terminate_RejectsZeroClearanceForNonzeroAccountBalance(
        bool cancel)
    {
        BankAccount account =
            CreateTerminalCandidate(
                cancel,
                balance: 500.00m);

        AssertRejected<InvalidOperationException>(
            account,
            () => Terminate(account));
    }

    [Theory]
    [InlineData(false, "pending")]
    [InlineData(true, "pending")]
    [InlineData(false, "obligations")]
    [InlineData(true, "obligations")]
    [InlineData(false, "holds")]
    [InlineData(true, "holds")]
    [InlineData(false, "funding")]
    [InlineData(true, "funding")]
    [InlineData(false, "settlement")]
    [InlineData(true, "settlement")]
    [InlineData(false, "incomplete")]
    [InlineData(true, "incomplete")]
    [InlineData(false, "unverified")]
    [InlineData(true, "unverified")]
    public void Terminate_RejectsUnclearedFinancialConditions(
        bool cancel,
        string scenario)
    {
        BankAccount account =
            CreateTerminalCandidate(cancel);

        AccountClosureFinancialClearance financial =
            AccountLifecycleTestData.CreateFinancialClearance(
                hasPendingFinancialTransactions:
                    scenario == "pending",

                hasUnresolvedFinancialObligations:
                    scenario == "obligations",

                hasUnresolvedMonetaryHolds:
                    scenario == "holds",

                hasOutstandingFundingArrangements:
                    scenario == "funding",

                requiredExternalSettlementsConfirmed:
                    scenario != "settlement",

                isComplete:
                    scenario != "incomplete",

                isVerified:
                    scenario != "unverified");

        AssertRejected<InvalidOperationException>(
            account,
            () => Terminate(account, financial: financial));
    }

    [Theory]
    [InlineData(false, "blocked")]
    [InlineData(true, "blocked")]
    [InlineData(false, "incomplete")]
    [InlineData(true, "incomplete")]
    [InlineData(false, "unverified")]
    [InlineData(true, "unverified")]
    public void Terminate_RequiresAuthoritativeRestrictionClearance(
        bool cancel,
        string scenario)
    {
        BankAccount account =
            CreateTerminalCandidate(cancel);

        AccountClosureRestrictionClearance restriction =
            AccountLifecycleTestData.CreateRestrictionClearance(
                hasClosureBlockingRestriction:
                    scenario == "blocked",
                isComplete:
                    scenario != "incomplete",
                isVerified:
                    scenario != "unverified");

        AssertRejected<InvalidOperationException>(
            account,
            () => Terminate(
                account,
                restriction: restriction));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void Terminate_RejectsEvidenceForAnotherAccount(
        bool cancel,
        bool financialEvidence)
    {
        BankAccount account =
            CreateTerminalCandidate(cancel);

        long otherAccountId = account.AccountId + 1;

        AccountClosureFinancialClearance financial =
            AccountLifecycleTestData.CreateFinancialClearance(
                accountId:
                    financialEvidence
                        ? otherAccountId
                        : account.AccountId);

        AccountClosureRestrictionClearance restriction =
            AccountLifecycleTestData.CreateRestrictionClearance(
                accountId:
                    financialEvidence
                        ? account.AccountId
                        : otherAccountId);

        AssertRejected<ArgumentException>(
            account,
            () => Terminate(
                account,
                financial: financial,
                restriction: restriction));
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, false, true)]
    [InlineData(false, true, false)]
    [InlineData(false, true, true)]
    [InlineData(true, false, false)]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]
    [InlineData(true, true, true)]
    public void Terminate_RejectsEvidenceOutsideCurrentStatusPeriod(
        bool cancel,
        bool financialEvidence,
        bool futureEvidence)
    {
        BankAccount account =
            AccountLifecycleTestData.CreateAccount(
                status: cancel
                    ? AccountStatus.Pending
                    : AccountStatus.Open,
                statusEffectiveFrom:
                    AccountLifecycleTestData.Timestamp.AddDays(10));

        DateTimeOffset invalidTimestamp =
            futureEvidence
                ? AccountLifecycleTestData.EffectiveAt.AddTicks(1)
                : account.StatusEffectiveFrom.AddTicks(-1);

        AccountClosureFinancialClearance financial =
            AccountLifecycleTestData.CreateFinancialClearance(
                verifiedAt:
                    financialEvidence
                        ? invalidTimestamp
                        : AccountLifecycleTestData.EffectiveAt);

        AccountClosureRestrictionClearance restriction =
            AccountLifecycleTestData.CreateRestrictionClearance(
                verifiedAt:
                    financialEvidence
                        ? AccountLifecycleTestData.EffectiveAt
                        : invalidTimestamp);

        AssertRejected<ArgumentOutOfRangeException>(
            account,
            () => Terminate(
                account,
                financial: financial,
                restriction: restriction));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void Terminate_AcceptsEvidenceAtInclusivePeriodBoundaries(
        bool cancel,
        bool evidenceAtTermination)
    {
        BankAccount account =
            CreateTerminalCandidate(cancel);

        DateTimeOffset verifiedAt =
            evidenceAtTermination
                ? AccountLifecycleTestData.EffectiveAt
                : account.StatusEffectiveFrom;

        AccountLifecycleTransition transition =
            Terminate(
                account,
                financial:
                    AccountLifecycleTestData.CreateFinancialClearance(
                        verifiedAt: verifiedAt),
                restriction:
                    AccountLifecycleTestData.CreateRestrictionClearance(
                        verifiedAt: verifiedAt));

        Assert.Equal(
            cancel
                ? AccountStatusConstants.CancelledId
                : AccountStatusConstants.ClosedId,
            transition.NewAccountStatusId);
    }

    [Theory]
    [InlineData(false, false, true)]
    [InlineData(false, true, false)]
    [InlineData(false, false, false)]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]
    [InlineData(true, false, false)]
    public void Terminate_RejectsUnconfirmedRelationshipSnapshot(
        bool cancel,
        bool isComplete,
        bool isVerified)
    {
        BankAccount account =
            CreateTerminalCandidate(cancel);

        AccountLifecycleRelationshipSnapshot snapshot =
            AccountLifecycleTestData.CreateSnapshot(
                relationships: [],
                isComplete: isComplete,
                isVerified: isVerified);

        AssertRejected<InvalidOperationException>(
            account,
            () => Terminate(account, snapshot: snapshot));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Terminate_RejectsRelationshipSnapshotForAnotherAccount(
        bool cancel)
    {
        BankAccount account =
            CreateTerminalCandidate(cancel);

        long otherAccountId =
            account.AccountId + 1;

        AccountLifecycleRelationshipSnapshot snapshot =
            AccountLifecycleTestData.CreateSnapshot(
                relationships:
                    [AccountLifecycleTestData.CreateRelationship(
                        accountId: otherAccountId)],
                accountId: otherAccountId);

        AssertRejected<ArgumentException>(
            account,
            () => Terminate(account, snapshot: snapshot));
    }

    [Theory]
    [InlineData(false, "before-creation")]
    [InlineData(true, "before-creation")]
    [InlineData(false, "at-termination")]
    [InlineData(true, "at-termination")]
    [InlineData(false, "after-termination")]
    [InlineData(true, "after-termination")]
    public void Terminate_RejectsInvalidRelationshipValidityPeriod(
        bool cancel,
        string scenario)
    {
        BankAccount account =
            CreateTerminalCandidate(cancel);

        DateTimeOffset relationshipEffectiveFrom =
            scenario switch
            {
                "before-creation" =>
                    account.CreatedAt.AddTicks(-1),

                "at-termination" =>
                    AccountLifecycleTestData.EffectiveAt,

                "after-termination" =>
                    AccountLifecycleTestData.EffectiveAt.AddTicks(1),

                _ => throw new ArgumentOutOfRangeException(
                    nameof(scenario))
            };

        AccountLifecycleRelationshipSnapshot snapshot =
            AccountLifecycleTestData.CreateSnapshot(
                relationships:
                    [AccountLifecycleTestData.CreateRelationship(
                        effectiveFrom: relationshipEffectiveFrom)]);

        AssertRejected<ArgumentException>(
            account,
            () => Terminate(account, snapshot: snapshot));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Terminate_AcceptsOneTickRelationshipValidityPeriod(
        bool cancel)
    {
        BankAccount account =
            CreateTerminalCandidate(cancel);

        DateTimeOffset relationshipEffectiveFrom =
            AccountLifecycleTestData.EffectiveAt.AddTicks(-1);

        AccountLifecycleRelationshipSnapshot snapshot =
            AccountLifecycleTestData.CreateSnapshot(
                relationships:
                    [AccountLifecycleTestData.CreateRelationship(
                        effectiveFrom: relationshipEffectiveFrom)]);

        AccountLifecycleTransition transition =
            Terminate(account, snapshot: snapshot);

        AccountRelationshipArchivalInstruction instruction =
            Assert.Single(
                transition.RelationshipArchivalInstructions);

        Assert.Equal(
            TimeSpan.FromTicks(1),
            instruction.EffectiveTo -
                instruction.EffectiveFrom);
    }

    [Theory]
    [InlineData(false, "relationships")]
    [InlineData(true, "relationships")]
    [InlineData(false, "financial")]
    [InlineData(true, "financial")]
    [InlineData(false, "restriction")]
    [InlineData(true, "restriction")]
    public void Terminate_RejectsMissingRequiredEvidence(
        bool cancel,
        string missingEvidence)
    {
        BankAccount account =
            CreateTerminalCandidate(cancel);

        AccountLifecycleRelationshipSnapshot snapshot =
            missingEvidence == "relationships"
                ? null!
                : AccountLifecycleTestData.CreateSnapshot();

        AccountClosureFinancialClearance financial =
            missingEvidence == "financial"
                ? null!
                : AccountLifecycleTestData.CreateFinancialClearance();

        AccountClosureRestrictionClearance restriction =
            missingEvidence == "restriction"
                ? null!
                : AccountLifecycleTestData.CreateRestrictionClearance();

        AccountLifecycleChangeContext context =
            AccountLifecycleTestData.CreateContext();

        AssertRejected<ArgumentNullException>(
            account,
            () =>
            {
                if (cancel)
                {
                    account.Cancel(
                        snapshot,
                        financial,
                        restriction,
                        context);
                }
                else
                {
                    account.Close(
                        snapshot,
                        financial,
                        restriction,
                        context);
                }
            });
    }

    [Fact]
    public void Cancel_RejectsUnassignedAccountIdentity()
    {
        BankAccount account = BankAccount.Create(
            "00001001",
            ProductConfigurationTestData.CreateProduct(),
            AccountLifecycleTestData.Timestamp);

        AssertRejected<InvalidOperationException>(
            account,
            () => Terminate(account));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Terminate_DoesNotMutateCallerRelationshipCollection(
        bool cancel)
    {
        BankAccount account =
            CreateTerminalCandidate(cancel);

        CustomerAccount relationship =
            AccountLifecycleTestData.CreateRelationship();

        var relationships =
            new List<CustomerAccount> { relationship };

        AccountLifecycleRelationshipSnapshot snapshot =
            AccountLifecycleTestData.CreateSnapshot(
                relationships: relationships);

        AccountLifecycleTransition transition =
            Terminate(account, snapshot: snapshot);

        Assert.Same(
            relationship,
            Assert.Single(relationships));

        Assert.Same(
            relationship,
            Assert.Single(snapshot.Relationships));

        relationships.Clear();

        Assert.Single(snapshot.Relationships);

        Assert.Single(
            transition.RelationshipArchivalInstructions);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Terminate_ExposesReadOnlyArchivalInstructions(
        bool cancel)
    {
        BankAccount account =
            CreateTerminalCandidate(cancel);

        AccountLifecycleTransition transition =
            Terminate(account);

        ICollection<AccountRelationshipArchivalInstruction> collection =
            Assert.IsAssignableFrom<
                ICollection<AccountRelationshipArchivalInstruction>>(
                    transition.RelationshipArchivalInstructions);

        Assert.True(collection.IsReadOnly);

        Assert.Throws<NotSupportedException>(
            () => collection.Clear());

        Assert.Single(
            transition.RelationshipArchivalInstructions);
    }

    private static AccountStatus GetStartingStatus(
        long statusId)
    {
        return statusId switch
        {
            AccountStatusConstants.PendingId =>
                AccountStatus.Pending,

            AccountStatusConstants.OpenId =>
                AccountStatus.Open,

            AccountStatusConstants.DormantId =>
                AccountStatus.Dormant,

            _ => throw new ArgumentOutOfRangeException(
                nameof(statusId))
        };
    }


    [Theory]
    [InlineData(false, "EUR")]
    [InlineData(false, "JPY")]
    [InlineData(false, "KWD")]
    [InlineData(true, "EUR")]
    [InlineData(true, "JPY")]
    [InlineData(true, "KWD")]
    public void Terminate_RejectsIncompatibleClearanceCurrency(
        bool cancel,
        string currencyCode)
    {
        BankAccount account =
            CreateTerminalCandidate(cancel);

        Money zero = Money.Zero(
            Currency.Resolve(
                currencyCode,
                AccountLifecycleTestData.Timestamp));

        var financial = CreateMonetaryClearance(account, zero);

        var before =
            AccountLifecycleTestData.CaptureState(account);

        Money originalBalance = account.CurrentBalance;

        var exception = Assert.Throws<InvalidOperationException>(
            () => Terminate(account, financial: financial));

        Assert.Equal(
            "Financial clearance currency does not match the account currency.",
            exception.Message);

        Assert.Equal(
            before,
            AccountLifecycleTestData.CaptureState(account));

        Assert.Same(originalBalance, account.CurrentBalance);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Terminate_AcceptsEquivalentUsdDefinitions(
        bool cancel)
    {
        BankAccount account =
            CreateTerminalCandidate(cancel);

        Currency currency = Currency.CreateUsd(
            AccountLifecycleTestData.EffectiveAt);

        Money zero = Money.Zero(currency);

        Money originalBalance = account.CurrentBalance;

        Assert.NotSame(account.Currency, currency);

        Assert.True(
            account.Currency.HasSameDefinition(currency));

        Terminate(
            account,
            financial: CreateMonetaryClearance(account, zero));

        Assert.Equal(
            cancel
                ? AccountStatusConstants.CancelledId
                : AccountStatusConstants.ClosedId,
            account.AccountStatusId);

        Assert.Same(originalBalance, account.CurrentBalance);
    }

    [Theory]
    [InlineData(false, "0.01")]
    [InlineData(false, "-0.01")]
    [InlineData(true, "0.01")]
    [InlineData(true, "-0.01")]
    public void Terminate_RejectsMonetaryLedgerMismatch(
        bool cancel,
        string input)
    {
        decimal amount = decimal.Parse(
            input,
            System.Globalization.CultureInfo.InvariantCulture);

        BankAccount account =
            CreateTerminalCandidate(cancel);

        Money originalBalance = account.CurrentBalance;

        var financial = CreateMonetaryClearance(
            account,
            Money.Create(amount, account.Currency));

        var before =
            AccountLifecycleTestData.CaptureState(account);

        var exception = Assert.Throws<InvalidOperationException>(
            () => Terminate(account, financial: financial));

        Assert.Equal(
            "Verified financial clearance balance does not match the account ledger balance.",
            exception.Message);

        Assert.Equal(
            before,
            AccountLifecycleTestData.CaptureState(account));

        Assert.Same(originalBalance, account.CurrentBalance);
    }

    [Theory]
    [InlineData(false, "0.01")]
    [InlineData(false, "999999999999999.99")]
    [InlineData(true, "0.01")]
    [InlineData(true, "999999999999999.99")]
    public void Terminate_RejectsMatchingNonzeroMonetaryBalance(
        bool cancel,
        string input)
    {
        decimal amount = decimal.Parse(
            input,
            System.Globalization.CultureInfo.InvariantCulture);

        BankAccount account =
            CreateTerminalCandidate(cancel, balance: amount);

        Money originalBalance = account.CurrentBalance;

        var financial = CreateMonetaryClearance(
            account,
            originalBalance);

        var before =
            AccountLifecycleTestData.CaptureState(account);

        var exception = Assert.Throws<InvalidOperationException>(
            () => Terminate(account, financial: financial));

        Assert.Equal(
            "Account termination requires an exact zero ledger balance.",
            exception.Message);

        Assert.Equal(
            before,
            AccountLifecycleTestData.CaptureState(account));

        Assert.Same(originalBalance, account.CurrentBalance);
    }

    [Theory]
    [InlineData(false, "EUR")]
    [InlineData(false, "JPY")]
    [InlineData(false, "KWD")]
    [InlineData(true, "EUR")]
    [InlineData(true, "JPY")]
    [InlineData(true, "KWD")]
    public void Terminate_CanRecoverAfterCurrencyRejection(
        bool cancel,
        string currencyCode)
    {
        BankAccount account =
            CreateTerminalCandidate(cancel);

        Money originalBalance = account.CurrentBalance;

        Money invalidZero = Money.Zero(
            Currency.Resolve(
                currencyCode,
                AccountLifecycleTestData.Timestamp));

        var financial = CreateMonetaryClearance(
            account,
            invalidZero);

        AssertRejected<InvalidOperationException>(
            account,
            () => Terminate(account, financial: financial));

        Assert.Same(originalBalance, account.CurrentBalance);

        Terminate(account);

        Assert.Equal(
            cancel
                ? AccountStatusConstants.CancelledId
                : AccountStatusConstants.ClosedId,
            account.AccountStatusId);

        Assert.Same(originalBalance, account.CurrentBalance);
    }

    [Theory]
    [InlineData(false, false, true)]
    [InlineData(false, true, false)]
    [InlineData(false, false, false)]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]
    [InlineData(true, false, false)]
    public void Terminate_ValidatesEvidenceBeforeCurrency(
        bool cancel,
        bool complete,
        bool verified)
    {
        BankAccount account =
            CreateTerminalCandidate(cancel);

        Money zero = Money.Zero(
            Currency.Resolve(
                "EUR",
                AccountLifecycleTestData.Timestamp));

        var financial = CreateMonetaryClearance(
            account,
            zero,
            complete,
            verified);

        var before =
            AccountLifecycleTestData.CaptureState(account);

        Money originalBalance = account.CurrentBalance;

        var exception = Assert.Throws<InvalidOperationException>(
            () => Terminate(account, financial: financial));

        Assert.Equal(
            "Complete and verified financial clearance is required.",
            exception.Message);

        Assert.Equal(
            before,
            AccountLifecycleTestData.CaptureState(account));

        Assert.Same(originalBalance, account.CurrentBalance);
    }

    private static AccountClosureFinancialClearance
        CreateMonetaryClearance(
            BankAccount account,
            Money balance,
            bool complete = true,
            bool verified = true)
    {
        return AccountClosureFinancialClearance.Create(
            account.AccountId,
            AccountLifecycleTestData.EffectiveAt,
            balance,
            false,
            false,
            false,
            false,
            true,
            complete,
            verified);
    }

    private static BankAccount CreateTerminalCandidate(
        bool cancel,
        decimal balance = 0.00m)
    {
        return AccountLifecycleTestData.CreateAccount(
            status: cancel
                ? AccountStatus.Pending
                : AccountStatus.Open,
            balance: balance);
    }

    private static AccountLifecycleTransition Terminate(
        BankAccount account,
        AccountLifecycleRelationshipSnapshot? snapshot = null,
        AccountClosureFinancialClearance? financial = null,
        AccountClosureRestrictionClearance? restriction = null,
        AccountLifecycleChangeContext? context = null)
    {
        snapshot ??=
            AccountLifecycleTestData.CreateSnapshot();

        financial ??=
            AccountLifecycleTestData.CreateFinancialClearance();

        restriction ??=
            AccountLifecycleTestData.CreateRestrictionClearance();

        context ??=
            AccountLifecycleTestData.CreateContext();

        return account.AccountStatusId ==
            AccountStatusConstants.PendingId
                ? account.Cancel(
                    snapshot,
                    financial,
                    restriction,
                    context)
                : account.Close(
                    snapshot,
                    financial,
                    restriction,
                    context);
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
