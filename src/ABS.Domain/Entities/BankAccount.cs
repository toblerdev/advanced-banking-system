using ABS.Domain.Constants;
using ABS.Domain.Enums;
using ABS.Domain.Services;
using ABS.Domain.Validation;
using ABS.Domain.ValueObjects;

namespace ABS.Domain.Entities;

public sealed class BankAccount
{
    // Identity and product association

    public long AccountId { get; private set; }
    public string AccountNumber { get; private set; }

    public AccountProduct Product { get; private set; }

    public long AccountProductId => Product.AccountProductId;
    public long AccountTypeId => Product.AccountTypeId;

    public string AccountType => AccountTypeId switch
    {
        AccountTypeConstants.CheckingId => "Checking",
        AccountTypeConstants.SavingsId => "Savings",
        _ => throw new InvalidOperationException(
            "Unsupported account type.")
    };

    public Currency Currency { get; }

    public long CurrencyId => Currency.CurrencyId;

    public string CurrencyCode => Currency.CurrencyCode;

    // Account status and balance

    public AccountStatus Status { get; private set; }

    public long AccountStatusId => Status.AccountStatusId;

    public Money CurrentBalance { get; private set; }

    public decimal Balance => CurrentBalance.Amount;

    // Lifecycle and auditing

    public DateTimeOffset StatusEffectiveFrom { get; private set; }
    public DateTimeOffset ProductEffectiveFrom { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private BankAccount(
        long accountId,
        string accountNumber,
        AccountProduct product,
        AccountStatus status,
        Money currentBalance,
        DateTimeOffset statusEffectiveFrom,
        DateTimeOffset productEffectiveFrom,
        DateTimeOffset createdAt,
        DateTimeOffset updatedAt)
    {
        ArgumentNullException.ThrowIfNull(currentBalance);

        if (!product.Currency.HasSameDefinition(
                currentBalance.Currency))
        {
            throw new ArgumentException(
                "Account balance currency must match the product currency.",
                nameof(currentBalance));
        }

        if (currentBalance.Amount < MoneyConstants.ZeroAmount)
        {
            throw new ArgumentOutOfRangeException(
                nameof(currentBalance),
                "Account balance cannot be negative.");
        }

        AccountId = accountId;
        AccountNumber = accountNumber;
        Product = product;
        Currency = product.Currency;
        Status = status;
        CurrentBalance = currentBalance;

        StatusEffectiveFrom = statusEffectiveFrom;
        ProductEffectiveFrom = productEffectiveFrom;
        CreatedAt = createdAt;
        UpdatedAt = updatedAt;
    }

    public static BankAccount Create(
        string accountNumber,
        AccountProduct product,
        DateTimeOffset timestamp)
    {
        string validatedAccountNumber =
            ValidateAccountNumber(accountNumber);

        ValidateProduct(product);

        DateTimeOffset utcTimestamp =
            timestamp.ToUniversalTime();

        if (!product.IsAssignable)
        {
            throw new ArgumentException(
                "The account product is not assignable.",
                nameof(product));
        }

        if (product.EffectiveFrom > utcTimestamp)
        {
            throw new ArgumentException(
                "The account product is not yet effective.",
                nameof(product));
        }

        return new BankAccount(
            BankAccountConstants.UnassignedAccountId,
            validatedAccountNumber,
            product,
            AccountStatus.Pending,
            Money.Zero(product.Currency),
            utcTimestamp,
            utcTimestamp,
            utcTimestamp,
            utcTimestamp);
    }

    public static BankAccount Reconstitute(
        long accountId,
        string accountNumber,
        AccountProduct product,
        AccountStatus status,
        decimal balance,
        DateTimeOffset statusEffectiveFrom,
        DateTimeOffset productEffectiveFrom,
        DateTimeOffset createdAt,
        DateTimeOffset updatedAt)
    {
        if (accountId <=
            BankAccountConstants.UnassignedAccountId)
        {
            throw new ArgumentOutOfRangeException(
                nameof(accountId),
                "An existing account must have a positive ID.");
        }

        string validatedAccountNumber =
            ValidateAccountNumber(accountNumber);

        ValidateProduct(product);

        ArgumentNullException.ThrowIfNull(status);

        if (balance < 0.00m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(balance),
                "Account balance cannot be negative.");
        }

        DateTimeOffset utcCreatedAt =
            createdAt.ToUniversalTime();

        DateTimeOffset utcUpdatedAt =
            updatedAt.ToUniversalTime();

        DateTimeOffset utcStatusEffectiveFrom =
            statusEffectiveFrom.ToUniversalTime();

        DateTimeOffset utcProductEffectiveFrom =
            productEffectiveFrom.ToUniversalTime();

        if (utcUpdatedAt < utcCreatedAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(updatedAt),
                "UpdatedAt cannot precede CreatedAt.");
        }

        if (utcStatusEffectiveFrom < utcCreatedAt ||
            utcStatusEffectiveFrom > utcUpdatedAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(statusEffectiveFrom),
                "Status effective date must fall within the account lifecycle.");
        }

        if (utcProductEffectiveFrom < utcCreatedAt ||
            utcProductEffectiveFrom > utcUpdatedAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(productEffectiveFrom),
                "Product effective date must fall within the account lifecycle.");
        }

        Money currentBalance = CreateValidatedBalance(
            balance,
            product.Currency);

        return new BankAccount(
            accountId,
            validatedAccountNumber,
            product,
            status,
            currentBalance,
            utcStatusEffectiveFrom,
            utcProductEffectiveFrom,
            utcCreatedAt,
            utcUpdatedAt);
    }

    public AccountLifecycleTransition OpenAccount(
        AccountLifecycleRelationshipSnapshot relationshipSnapshot,
        IReadOnlyCollection<Customer> customers,
        IReadOnlyCollection<RelationshipRole> relationshipRoles,
        BankConfiguration bankConfiguration,
        AccountOpeningFundingEvidence fundingEvidence,
        AccountLifecycleChangeContext changeContext)
    {
        AccountLifecycleValidator.ValidateOpening(
            this,
            relationshipSnapshot,
            customers,
            relationshipRoles,
            bankConfiguration,
            fundingEvidence,
            changeContext);

        return ApplyLifecycleChange(
            AccountStatus.Open,
            changeContext,
            Array.Empty<AccountRelationshipArchivalInstruction>());
    }

    public AccountLifecycleTransition MarkDormant(
        AccountLifecycleRelationshipSnapshot relationshipSnapshot,
        IReadOnlyCollection<RelationshipRole> relationshipRoles,
        BankConfiguration bankConfiguration,
        AccountQualifyingActivityEvidence activityEvidence,
        bool grandfatheringEstablished,
        AccountLifecycleChangeContext changeContext)
    {
        AccountLifecycleValidator.ValidateDormancyDesignation(
            this,
            relationshipSnapshot,
            relationshipRoles,
            bankConfiguration,
            activityEvidence,
            grandfatheringEstablished,
            changeContext);

        return ApplyLifecycleChange(
            AccountStatus.Dormant,
            changeContext,
            Array.Empty<AccountRelationshipArchivalInstruction>());
    }

    public AccountLifecycleTransition Reactivate(
        AccountLifecycleRelationshipSnapshot relationshipSnapshot,
        IReadOnlyCollection<RelationshipRole> relationshipRoles,
        BankConfiguration bankConfiguration,
        AccountReactivationReviewEvidence? reviewEvidence,
        bool grandfatheringEstablished,
        AccountLifecycleChangeContext changeContext)
    {
        AccountLifecycleValidator.ValidateReactivation(
            this,
            relationshipSnapshot,
            relationshipRoles,
            bankConfiguration,
            reviewEvidence,
            grandfatheringEstablished,
            changeContext);

        return ApplyLifecycleChange(
            AccountStatus.Open,
            changeContext,
            Array.Empty<AccountRelationshipArchivalInstruction>());
    }

    public AccountLifecycleTransition Close(
        AccountLifecycleRelationshipSnapshot relationshipSnapshot,
        AccountClosureFinancialClearance financialClearance,
        AccountClosureRestrictionClearance restrictionClearance,
        AccountLifecycleChangeContext changeContext)
    {
        IReadOnlyCollection<AccountRelationshipArchivalInstruction>
            archivalInstructions =
                AccountLifecycleValidator.ValidateAndPrepareTermination(
                    this,
                    AccountStatus.Closed,
                    relationshipSnapshot,
                    financialClearance,
                    restrictionClearance,
                    changeContext);

        return ApplyLifecycleChange(
            AccountStatus.Closed,
            changeContext,
            archivalInstructions);
    }

    public AccountLifecycleTransition Cancel(
        AccountLifecycleRelationshipSnapshot relationshipSnapshot,
        AccountClosureFinancialClearance financialClearance,
        AccountClosureRestrictionClearance restrictionClearance,
        AccountLifecycleChangeContext changeContext)
    {
        IReadOnlyCollection<AccountRelationshipArchivalInstruction>
            archivalInstructions =
                AccountLifecycleValidator.ValidateAndPrepareTermination(
                    this,
                    AccountStatus.Cancelled,
                    relationshipSnapshot,
                    financialClearance,
                    restrictionClearance,
                    changeContext);

        return ApplyLifecycleChange(
            AccountStatus.Cancelled,
            changeContext,
            archivalInstructions);
    }

    private AccountLifecycleTransition ApplyLifecycleChange(
        AccountStatus newStatus,
        AccountLifecycleChangeContext changeContext,
        IReadOnlyCollection<AccountRelationshipArchivalInstruction>
            archivalInstructions)
    {
        var transition = new AccountLifecycleTransition(
            AccountId,
            AccountStatusId,
            newStatus.AccountStatusId,
            StatusEffectiveFrom,
            changeContext,
            archivalInstructions);

        Status = newStatus;

        StatusEffectiveFrom = changeContext.EffectiveAt;

        UpdatedAt = changeContext.EffectiveAt;

        return transition;
    }

    public void Deposit(
        decimal amount,
        DateTimeOffset timestamp,
        AccountRestrictionSnapshot restrictionSnapshot)
    {
        if (amount <= 0.00m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(amount),
                "Deposit amount must be greater than zero.");
        }

        if (AccountStatusId != AccountStatusConstants.OpenId)
        {
            throw new InvalidOperationException(
                "Deposits are permitted only for open accounts.");
        }

        DateTimeOffset utcTimestamp =
            timestamp.ToUniversalTime();

        if (utcTimestamp < UpdatedAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(timestamp),
                "Deposit timestamp cannot precede UpdatedAt.");
        }

        ArgumentNullException.ThrowIfNull(restrictionSnapshot);

        AccountRestrictionEvaluationResult restrictionResult =
            AccountRestrictionEvaluator.Evaluate(
                this,
                AccountRestrictionOperation.Deposit,
                restrictionSnapshot,
                utcTimestamp);

        if (restrictionResult.Status !=
            AccountRestrictionEvaluationStatus.Clear)
        {
            throw new InvalidOperationException(
                $"Deposit restriction evaluation failed: {restrictionResult.Status}.");
        }

        Money depositAmount = Money.Create(
            amount,
            Currency);

        Money proposedBalance = CurrentBalance.Add(
            depositAmount);

        CurrentBalance = proposedBalance;
        UpdatedAt = utcTimestamp;
    }

    private static Money CreateValidatedBalance(
        decimal balance,
        Currency currency)
    {
        try
        {
            return Money.Create(balance, currency);
        }
        catch (ArgumentOutOfRangeException)
        {
            throw new ArgumentOutOfRangeException(
                nameof(balance),
                "Account balance exceeds monetary storage capacity.");
        }
        catch (ArgumentException)
        {
            throw new ArgumentException(
                "Account balance does not conform to currency precision.",
                nameof(balance));
        }
    }

    private static string ValidateAccountNumber(
        string accountNumber)
    {
        if (string.IsNullOrEmpty(accountNumber))
        {
            throw new ArgumentException(
                "Account number must be provided.",
                nameof(accountNumber));
        }

        if (accountNumber.Length >
            BankAccountConstants.AccountNumberMaxLength)
        {
            throw new ArgumentException(
                "Account number exceeds the maximum length.",
                nameof(accountNumber));
        }

        foreach (char character in accountNumber)
        {
            if (!char.IsAsciiDigit(character))
            {
                throw new ArgumentException(
                    "Account number must contain only ASCII digits.",
                    nameof(accountNumber));
            }
        }

        return accountNumber;
    }

    private static void ValidateProduct(
        AccountProduct product)
    {
        ArgumentNullException.ThrowIfNull(product);

        if (product.AccountProductId <=
            AccountProductConstants.UnassignedAccountProductId)
        {
            throw new ArgumentException(
                "The account product must have an assigned ID.",
                nameof(product));
        }
    }
}
