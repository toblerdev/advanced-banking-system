namespace ABS.Infrastructure.Persistence.Models.Account;

public sealed class AccountTypeRecord
{
    public long AccountTypeId { get; set; }
    public string AccountTypeCode { get; set; } = null!;
    public string Description { get; set; } = null!;
    public bool IsAssignable { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
