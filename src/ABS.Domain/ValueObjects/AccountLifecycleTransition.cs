using ABS.Domain.Constants;
using ABS.Domain.Validation;

namespace ABS.Domain.ValueObjects;

public sealed class AccountLifecycleTransition
{
    public long AccountId { get; }

    public long PreviousAccountStatusId { get; }

    public long NewAccountStatusId { get; }

    public DateTimeOffset PreviousStatusEffectiveFrom { get; }

    public DateTimeOffset EffectiveAt { get; }

    public long ActorId { get; }

    public string ChangeReason { get; }

    public IReadOnlyCollection<AccountRelationshipArchivalInstruction>
        RelationshipArchivalInstructions { get; }

    internal AccountLifecycleTransition(
        long accountId,
        long previousAccountStatusId,
        long newAccountStatusId,
        DateTimeOffset previousStatusEffectiveFrom,
        AccountLifecycleChangeContext changeContext,
        IReadOnlyCollection<AccountRelationshipArchivalInstruction>
            relationshipArchivalInstructions)
    {
        if (accountId <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(accountId),
                "Account identity must be greater than zero.");
        }

        ArgumentNullException.ThrowIfNull(changeContext);

        ArgumentNullException.ThrowIfNull(
            relationshipArchivalInstructions);

        if (!AccountLifecycleTransitionPolicy.IsPermitted(
            previousAccountStatusId,
            newAccountStatusId))
        {
            throw new ArgumentException(
                "The account lifecycle transition is not permitted.",
                nameof(newAccountStatusId));
        }

        DateTimeOffset utcPreviousStatusEffectiveFrom =
            previousStatusEffectiveFrom.ToUniversalTime();

        if (utcPreviousStatusEffectiveFrom ==
                DateTimeOffset.MinValue ||
            utcPreviousStatusEffectiveFrom >=
                changeContext.EffectiveAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(previousStatusEffectiveFrom),
                "Previous status must precede the lifecycle transition.");
        }

        AccountRelationshipArchivalInstruction[] instructions =
            relationshipArchivalInstructions.ToArray();

        if (instructions.Any(item => item is null))
        {
            throw new ArgumentException(
                "Archival instructions cannot contain null entries.",
                nameof(relationshipArchivalInstructions));
        }

        bool isTerminalTransition =
            newAccountStatusId ==
                AccountStatusConstants.ClosedId ||
            newAccountStatusId ==
                AccountStatusConstants.CancelledId;

        if (!isTerminalTransition &&
            instructions.Length != 0)
        {
            throw new ArgumentException(
                "Nonterminal transitions cannot archive relationships.",
                nameof(relationshipArchivalInstructions));
        }

        if (instructions.Any(item =>
            item.AccountId != accountId ||
            item.EffectiveTo != changeContext.EffectiveAt))
        {
            throw new ArgumentException(
                "Archival instructions must correspond to the account and transition timestamp.",
                nameof(relationshipArchivalInstructions));
        }

        if (instructions
            .GroupBy(item => item.CustomerId)
            .Any(group => group.Count() > 1))
        {
            throw new ArgumentException(
                "Duplicate relationship archival instructions are not permitted.",
                nameof(relationshipArchivalInstructions));
        }

        AccountId = accountId;

        PreviousAccountStatusId =
            previousAccountStatusId;

        NewAccountStatusId =
            newAccountStatusId;

        PreviousStatusEffectiveFrom =
            utcPreviousStatusEffectiveFrom;

        EffectiveAt = changeContext.EffectiveAt;

        ActorId = changeContext.ActorId;

        ChangeReason = changeContext.ChangeReason;

        RelationshipArchivalInstructions =
            Array.AsReadOnly(
                instructions
                    .OrderBy(item => item.CustomerId)
                    .ToArray());
    }
}
