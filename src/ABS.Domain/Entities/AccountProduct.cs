using ABS.Domain.Constants;
using ABS.Domain.Validation;
using ABS.Domain.ValueObjects;

namespace ABS.Domain.Entities;

public sealed class AccountProduct
{
    // Temporary deterministic currency reference timestamp.
    // Authoritative reference metadata will be supplied
    // by the persistence layer in a subsequent increment.
    private static readonly DateTimeOffset CurrencyReferenceTimestamp =
        new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    // Identity and classification
    public long AccountProductId { get; private set; }
    public long AccountTypeId { get; private set; }
    public string ProductCode { get; private set; }
    public string Description { get; private set; }

    // Authoritative currency definition
    public Currency Currency { get; }

    public long CurrencyId =>
        Currency.CurrencyId;

    public string CurrencyCode =>
        Currency.CurrencyCode;

    // Nullable bank configuration overrides
    public int? MaxJointOwners { get; private set; }
    public int? MaxCoBorrowers { get; private set; }
    public bool? DormancyEnabled { get; private set; }
    public int? DormancyThresholdDays { get; private set; }
    public bool? AllowDormantDeposits { get; private set; }
    public bool? RequireDormancyReactivation { get; private set; }

    // Authoritative monetary requirements
    public Money MinimumOpeningDepositAmount { get; }

    public Money MinimumBalanceAmount { get; }

    // Read-only compatibility projections
    public decimal MinimumOpeningDeposit =>
        MinimumOpeningDepositAmount.Amount;

    public decimal MinimumBalance =>
        MinimumBalanceAmount.Amount;

    // Product policies
    public bool AllowOverdraft { get; private set; }
    public bool AllowIndividualCustomers { get; private set; }
    public bool AllowOrganizationCustomers { get; private set; }

    // Lifecycle and auditing
    public bool IsAssignable { get; private set; }
    public DateTimeOffset EffectiveFrom { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private AccountProduct(
        long accountProductId,
        long accountTypeId,
        string productCode,
        string description,
        Currency currency,
        int? maxJointOwners,
        int? maxCoBorrowers,
        bool? dormancyEnabled,
        int? dormancyThresholdDays,
        bool? allowDormantDeposits,
        bool? requireDormancyReactivation,
        Money minimumOpeningDepositAmount,
        Money minimumBalanceAmount,
        bool allowOverdraft,
        bool allowIndividualCustomers,
        bool allowOrganizationCustomers,
        bool isAssignable,
        DateTimeOffset timestamp)
    {
        ArgumentNullException.ThrowIfNull(currency);

        ArgumentNullException.ThrowIfNull(
            minimumOpeningDepositAmount);

        ArgumentNullException.ThrowIfNull(
            minimumBalanceAmount);

        if (!currency.HasSameDefinition(
                minimumOpeningDepositAmount.Currency))
        {
            throw new ArgumentException(
                "Minimum opening deposit currency must match the product currency.",
                nameof(minimumOpeningDepositAmount));
        }

        if (!currency.HasSameDefinition(
                minimumBalanceAmount.Currency))
        {
            throw new ArgumentException(
                "Minimum balance currency must match the product currency.",
                nameof(minimumBalanceAmount));
        }

        AccountProductId = accountProductId;
        AccountTypeId = accountTypeId;
        ProductCode = productCode;
        Description = description;
        Currency = currency;

        MaxJointOwners = maxJointOwners;
        MaxCoBorrowers = maxCoBorrowers;
        DormancyEnabled = dormancyEnabled;
        DormancyThresholdDays = dormancyThresholdDays;
        AllowDormantDeposits = allowDormantDeposits;
        RequireDormancyReactivation = requireDormancyReactivation;

        MinimumOpeningDepositAmount =
            minimumOpeningDepositAmount;

        MinimumBalanceAmount =
            minimumBalanceAmount;

        AllowOverdraft = allowOverdraft;
        AllowIndividualCustomers = allowIndividualCustomers;
        AllowOrganizationCustomers = allowOrganizationCustomers;

        IsAssignable = isAssignable;
        EffectiveFrom = timestamp;
        CreatedAt = timestamp;
        UpdatedAt = timestamp;
    }

    public static AccountProduct Create(
        long accountTypeId,
        string productCode,
        string description,
        string currencyCode,
        DateTimeOffset timestamp,
        int? maxJointOwners = null,
        int? maxCoBorrowers = null,
        bool? dormancyEnabled = null,
        int? dormancyThresholdDays = null,
        bool? allowDormantDeposits = null,
        bool? requireDormancyReactivation = null,
        decimal minimumOpeningDeposit = 0.00m,
        decimal minimumBalance = 0.00m,
        bool allowOverdraft = false,
        bool allowIndividualCustomers = true,
        bool allowOrganizationCustomers = false,
        bool isAssignable = true)
    {
        if (accountTypeId != AccountTypeConstants.CheckingId &&
            accountTypeId != AccountTypeConstants.SavingsId)
        {
            throw new ArgumentOutOfRangeException(
                nameof(accountTypeId),
                "Only checking and savings account types are supported.");
        }

        string validatedProductCode =
            ValidateProductCode(productCode);

        string validatedDescription =
            StringValidator.ValidateRequired(
                description,
                AccountProductConstants.DescriptionMaxLength,
                nameof(description));

        if (!string.Equals(
                currencyCode,
                AccountProductConstants.SupportedCurrencyCode,
                StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "Only USD currency is supported.",
                nameof(currencyCode));
        }

        if (maxJointOwners is < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxJointOwners),
                "Maximum joint owners cannot be negative.");
        }

        if (maxCoBorrowers is < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxCoBorrowers),
                "Maximum co-borrowers cannot be negative.");
        }

        if (dormancyThresholdDays is <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(dormancyThresholdDays),
                "Dormancy threshold must be greater than zero.");
        }

        if (minimumOpeningDeposit < 0.00m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(minimumOpeningDeposit),
                "Minimum opening deposit cannot be negative.");
        }

        if (minimumBalance < 0.00m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(minimumBalance),
                "Minimum balance cannot be negative.");
        }

        if (allowOverdraft)
        {
            throw new ArgumentException(
                "Overdraft processing is not currently supported.",
                nameof(allowOverdraft));
        }

        if (allowOrganizationCustomers)
        {
            throw new ArgumentException(
                "Organization customer onboarding is not currently supported.",
                nameof(allowOrganizationCustomers));
        }

        DateTimeOffset utcTimestamp =
            timestamp.ToUniversalTime();

        Currency currency =
            Currency.Resolve(
                currencyCode,
                CurrencyReferenceTimestamp);

        if (!currency.IsSupported || !currency.IsActive)
        {
            throw new ArgumentException(
                "The currency is not supported for operational products.",
                nameof(currencyCode));
        }

        Money validatedMinimumOpeningDeposit =
            CreateMonetaryRequirement(
                minimumOpeningDeposit,
                currency,
                nameof(minimumOpeningDeposit));

        Money validatedMinimumBalance =
            CreateMonetaryRequirement(
                minimumBalance,
                currency,
                nameof(minimumBalance));

        return new AccountProduct(
            AccountProductConstants.UnassignedAccountProductId,
            accountTypeId,
            validatedProductCode,
            validatedDescription,
            currency,
            maxJointOwners,
            maxCoBorrowers,
            dormancyEnabled,
            dormancyThresholdDays,
            allowDormantDeposits,
            requireDormancyReactivation,
            validatedMinimumOpeningDeposit,
            validatedMinimumBalance,
            allowOverdraft,
            allowIndividualCustomers,
            allowOrganizationCustomers,
            isAssignable,
            utcTimestamp);
    }

    public static AccountProduct Reconstitute(
        long accountProductId,
        long accountTypeId,
        string productCode,
        string description,
        string currencyCode,
        DateTimeOffset effectiveFrom,
        DateTimeOffset createdAt,
        DateTimeOffset updatedAt,
        int? maxJointOwners,
        int? maxCoBorrowers,
        bool? dormancyEnabled,
        int? dormancyThresholdDays,
        bool? allowDormantDeposits,
        bool? requireDormancyReactivation,
        decimal minimumOpeningDeposit,
        decimal minimumBalance,
        bool allowOverdraft,
        bool allowIndividualCustomers,
        bool allowOrganizationCustomers,
        bool isAssignable)
    {
        if (accountProductId <=
            AccountProductConstants.UnassignedAccountProductId)
        {
            throw new ArgumentOutOfRangeException(
                nameof(accountProductId),
                "An existing account product must have a positive ID.");
        }

        DateTimeOffset utcEffectiveFrom =
            effectiveFrom.ToUniversalTime();

        DateTimeOffset utcCreatedAt =
            createdAt.ToUniversalTime();

        DateTimeOffset utcUpdatedAt =
            updatedAt.ToUniversalTime();

        if (utcUpdatedAt < utcCreatedAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(updatedAt),
                "UpdatedAt cannot precede CreatedAt.");
        }

        if (utcEffectiveFrom < utcCreatedAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(effectiveFrom),
                "EffectiveFrom cannot precede CreatedAt.");
        }

        AccountProduct product = Create(
            accountTypeId,
            productCode,
            description,
            currencyCode,
            utcCreatedAt,
            maxJointOwners,
            maxCoBorrowers,
            dormancyEnabled,
            dormancyThresholdDays,
            allowDormantDeposits,
            requireDormancyReactivation,
            minimumOpeningDeposit,
            minimumBalance,
            allowOverdraft,
            allowIndividualCustomers,
            allowOrganizationCustomers,
            isAssignable);

        product.AccountProductId = accountProductId;
        product.EffectiveFrom = utcEffectiveFrom;
        product.CreatedAt = utcCreatedAt;
        product.UpdatedAt = utcUpdatedAt;

        return product;
    }

    // Persistence reconstruction using authoritative currency metadata.
    public static AccountProduct Reconstitute(
        long accountProductId,
        long accountTypeId,
        string productCode,
        string description,
        Currency currency,
        DateTimeOffset effectiveFrom,
        DateTimeOffset createdAt,
        DateTimeOffset updatedAt,
        int? maxJointOwners,
        int? maxCoBorrowers,
        bool? dormancyEnabled,
        int? dormancyThresholdDays,
        bool? allowDormantDeposits,
        bool? requireDormancyReactivation,
        decimal minimumOpeningDeposit,
        decimal minimumBalance,
        bool allowOverdraft,
        bool allowIndividualCustomers,
        bool allowOrganizationCustomers,
        bool isAssignable)
    {
        if (accountProductId <=
            AccountProductConstants.UnassignedAccountProductId)
        {
            throw new ArgumentOutOfRangeException(
                nameof(accountProductId),
                "An existing account product must have a positive ID.");
        }

        DateTimeOffset utcEffectiveFrom =
            effectiveFrom.ToUniversalTime();

        DateTimeOffset utcCreatedAt =
            createdAt.ToUniversalTime();

        DateTimeOffset utcUpdatedAt =
            updatedAt.ToUniversalTime();

        if (utcUpdatedAt < utcCreatedAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(updatedAt),
                "UpdatedAt cannot precede CreatedAt.");
        }

        if (utcEffectiveFrom < utcCreatedAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(effectiveFrom),
                "EffectiveFrom cannot precede CreatedAt.");
        }

        AccountProduct product = CreateWithCurrency(
            accountTypeId,
            productCode,
            description,
            currency,
            utcCreatedAt,
            maxJointOwners,
            maxCoBorrowers,
            dormancyEnabled,
            dormancyThresholdDays,
            allowDormantDeposits,
            requireDormancyReactivation,
            minimumOpeningDeposit,
            minimumBalance,
            allowOverdraft,
            allowIndividualCustomers,
            allowOrganizationCustomers,
            isAssignable);

        product.AccountProductId = accountProductId;
        product.EffectiveFrom = utcEffectiveFrom;
        product.CreatedAt = utcCreatedAt;
        product.UpdatedAt = utcUpdatedAt;

        return product;
    }

    private static AccountProduct CreateWithCurrency(
        long accountTypeId,
        string productCode,
        string description,
        Currency currency,
        DateTimeOffset timestamp,
        int? maxJointOwners = null,
        int? maxCoBorrowers = null,
        bool? dormancyEnabled = null,
        int? dormancyThresholdDays = null,
        bool? allowDormantDeposits = null,
        bool? requireDormancyReactivation = null,
        decimal minimumOpeningDeposit = 0.00m,
        decimal minimumBalance = 0.00m,
        bool allowOverdraft = false,
        bool allowIndividualCustomers = true,
        bool allowOrganizationCustomers = false,
        bool isAssignable = true)
    {
        if (accountTypeId != AccountTypeConstants.CheckingId &&
            accountTypeId != AccountTypeConstants.SavingsId)
        {
            throw new ArgumentOutOfRangeException(
                nameof(accountTypeId),
                "Only checking and savings account types are supported.");
        }

        string validatedProductCode =
            ValidateProductCode(productCode);

        string validatedDescription =
            StringValidator.ValidateRequired(
                description,
                AccountProductConstants.DescriptionMaxLength,
                nameof(description));

        ArgumentNullException.ThrowIfNull(currency);

        if (!string.Equals(
                currency.CurrencyCode,
                AccountProductConstants.SupportedCurrencyCode,
                StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "Only USD currency is supported.",
                nameof(currency));
        }

        if (maxJointOwners is < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxJointOwners),
                "Maximum joint owners cannot be negative.");
        }

        if (maxCoBorrowers is < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxCoBorrowers),
                "Maximum co-borrowers cannot be negative.");
        }

        if (dormancyThresholdDays is <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(dormancyThresholdDays),
                "Dormancy threshold must be greater than zero.");
        }

        if (minimumOpeningDeposit < 0.00m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(minimumOpeningDeposit),
                "Minimum opening deposit cannot be negative.");
        }

        if (minimumBalance < 0.00m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(minimumBalance),
                "Minimum balance cannot be negative.");
        }

        if (allowOverdraft)
        {
            throw new ArgumentException(
                "Overdraft processing is not currently supported.",
                nameof(allowOverdraft));
        }

        if (allowOrganizationCustomers)
        {
            throw new ArgumentException(
                "Organization customer onboarding is not currently supported.",
                nameof(allowOrganizationCustomers));
        }

        DateTimeOffset utcTimestamp =
            timestamp.ToUniversalTime();

        if (!currency.IsSupported || !currency.IsActive)
        {
            throw new ArgumentException(
                "The currency is not supported for operational products.",
                nameof(currency));
        }

        Money validatedMinimumOpeningDeposit =
            CreateMonetaryRequirement(
                minimumOpeningDeposit,
                currency,
                nameof(minimumOpeningDeposit));

        Money validatedMinimumBalance =
            CreateMonetaryRequirement(
                minimumBalance,
                currency,
                nameof(minimumBalance));

        return new AccountProduct(
            AccountProductConstants.UnassignedAccountProductId,
            accountTypeId,
            validatedProductCode,
            validatedDescription,
            currency,
            maxJointOwners,
            maxCoBorrowers,
            dormancyEnabled,
            dormancyThresholdDays,
            allowDormantDeposits,
            requireDormancyReactivation,
            validatedMinimumOpeningDeposit,
            validatedMinimumBalance,
            allowOverdraft,
            allowIndividualCustomers,
            allowOrganizationCustomers,
            isAssignable,
            utcTimestamp);
    }

    private static Money CreateMonetaryRequirement(
        decimal amount,
        Currency currency,
        string parameterName)
    {
        try
        {
            return Money.Create(
                amount,
                currency);
        }
        catch (ArgumentOutOfRangeException exception)
            when (exception.ParamName == nameof(amount))
        {
            throw new ArgumentOutOfRangeException(
                parameterName,
                amount,
                "The monetary requirement exceeds supported storage capacity.");
        }
        catch (ArgumentException exception)
            when (exception.ParamName == nameof(amount))
        {
            throw new ArgumentException(
                "The monetary requirement exceeds the permitted currency precision.",
                parameterName,
                exception);
        }
    }

    private static string ValidateProductCode(
        string productCode)
    {
        string validatedCode =
            StringValidator.ValidateRequired(
                productCode,
                AccountProductConstants.ProductCodeMaxLength,
                nameof(productCode));

        foreach (char character in validatedCode)
        {
            if (!char.IsAsciiLetterOrDigit(character) &&
                character != '_' &&
                character != '-')
            {
                throw new ArgumentException(
                    "Product code may contain only ASCII letters, digits, underscores and hyphens.",
                    nameof(productCode));
            }
        }

        return validatedCode.ToUpperInvariant();
    }
}
