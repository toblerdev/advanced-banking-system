using ABS.Domain.Constants;
using ABS.Domain.Validation;

namespace ABS.Domain.Entities;

public sealed class AccountProduct
{
    // Identity and classification
    public long AccountProductId { get; private set; }
    public long AccountTypeId { get; private set; }
    public string ProductCode { get; private set; }
    public string Description { get; private set; }
    public string CurrencyCode { get; private set; }

    // Nullable bank configuration overrides
    public int? MaxJointOwners { get; private set; }
    public int? MaxCoBorrowers { get; private set; }
    public bool? DormancyEnabled { get; private set; }
    public int? DormancyThresholdDays { get; private set; }
    public bool? AllowDormantDeposits { get; private set; }
    public bool? RequireDormancyReactivation { get; private set; }

    // Product policies
    public decimal MinimumOpeningDeposit { get; private set; }
    public decimal MinimumBalance { get; private set; }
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
        string currencyCode,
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
        bool isAssignable,
        DateTimeOffset timestamp)
    {
        AccountProductId = accountProductId;
        AccountTypeId = accountTypeId;
        ProductCode = productCode;
        Description = description;
        CurrencyCode = currencyCode;

        MaxJointOwners = maxJointOwners;
        MaxCoBorrowers = maxCoBorrowers;
        DormancyEnabled = dormancyEnabled;
        DormancyThresholdDays = dormancyThresholdDays;
        AllowDormantDeposits = allowDormantDeposits;
        RequireDormancyReactivation = requireDormancyReactivation;

        MinimumOpeningDeposit = minimumOpeningDeposit;
        MinimumBalance = minimumBalance;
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

        string validatedProductCode = ValidateProductCode(productCode);

        string validatedDescription = StringValidator.ValidateRequired(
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

        DateTimeOffset utcTimestamp = timestamp.ToUniversalTime();

        return new AccountProduct(
            AccountProductConstants.UnassignedAccountProductId,
            accountTypeId,
            validatedProductCode,
            validatedDescription,
            currencyCode,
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

    private static string ValidateProductCode(string productCode)
    {
        string validatedCode = StringValidator.ValidateRequired(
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
