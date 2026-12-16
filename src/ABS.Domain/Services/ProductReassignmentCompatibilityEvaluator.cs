using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Domain.Enums;

namespace ABS.Domain.Services;

public static class ProductReassignmentCompatibilityEvaluator
{
    public static ProductReassignmentCompatibilityResult Evaluate(
        BankAccount account,
        AccountProduct destinationProduct,
        DateTimeOffset effectiveAt)
    {
        ArgumentNullException.ThrowIfNull(account);

        ArgumentNullException.ThrowIfNull(destinationProduct);

        if (account.AccountId <= 0)
        {
            throw new ArgumentException(
                "Bank account must have an assigned identity.",
                nameof(account));
        }

        AccountProduct currentProduct = account.Product;

        if (currentProduct.AccountProductId <= 0)
        {
            throw new ArgumentException(
                "Current account product must have an assigned identity.",
                nameof(account));
        }

        if (destinationProduct.AccountProductId <= 0)
        {
            throw new ArgumentException(
                "Destination account product must have an assigned identity.",
                nameof(destinationProduct));
        }

        DateTimeOffset utcEffectiveAt =
            effectiveAt.ToUniversalTime();

        if (utcEffectiveAt == DateTimeOffset.MinValue)
        {
            throw new ArgumentOutOfRangeException(
                nameof(effectiveAt),
                "Evaluation timestamp must be valid.");
        }

        if (currentProduct.EffectiveFrom ==
            DateTimeOffset.MinValue)
        {
            throw new ArgumentException(
                "Current product effective timestamp is invalid.",
                nameof(account));
        }

        if (destinationProduct.EffectiveFrom ==
            DateTimeOffset.MinValue)
        {
            throw new ArgumentException(
                "Destination product effective timestamp is invalid.",
                nameof(destinationProduct));
        }

        // Deterministic compatibility validation order.

        if (currentProduct.AccountProductId ==
            destinationProduct.AccountProductId)
        {
            return ProductReassignmentCompatibilityResult
                .SameProduct;
        }

        if (account.AccountStatusId !=
            AccountStatusConstants.OpenId)
        {
            return ProductReassignmentCompatibilityResult
                .AccountNotOpen;
        }

        if (!destinationProduct.IsAssignable)
        {
            return ProductReassignmentCompatibilityResult
                .DestinationNotAssignable;
        }

        if (currentProduct.EffectiveFrom > utcEffectiveAt)
        {
            return ProductReassignmentCompatibilityResult
                .CurrentProductNotEffective;
        }

        if (destinationProduct.EffectiveFrom > utcEffectiveAt)
        {
            return ProductReassignmentCompatibilityResult
                .DestinationProductNotEffective;
        }

        if (currentProduct.AccountTypeId !=
            destinationProduct.AccountTypeId)
        {
            return ProductReassignmentCompatibilityResult
                .AccountTypeMismatch;
        }

        if (!string.Equals(
                currentProduct.CurrencyCode,
                destinationProduct.CurrencyCode,
                StringComparison.Ordinal))
        {
            return ProductReassignmentCompatibilityResult
                .CurrencyMismatch;
        }

        if (!destinationProduct.AllowIndividualCustomers)
        {
            return ProductReassignmentCompatibilityResult
                .IndividualCustomersNotAllowed;
        }

        if (account.Balance < destinationProduct.MinimumBalance)
        {
            return ProductReassignmentCompatibilityResult
                .InsufficientMinimumBalance;
        }

        if (utcEffectiveAt <= account.ProductEffectiveFrom)
        {
            return ProductReassignmentCompatibilityResult
                .EffectiveAtNotAfterCurrentAssignment;
        }

        if (utcEffectiveAt < account.UpdatedAt)
        {
            return ProductReassignmentCompatibilityResult
                .EffectiveAtBeforeAccountUpdatedAt;
        }

        return ProductReassignmentCompatibilityResult
            .Compatible;
    }
}
