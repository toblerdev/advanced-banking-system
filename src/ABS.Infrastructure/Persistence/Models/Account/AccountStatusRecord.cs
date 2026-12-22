namespace ABS.Infrastructure.Persistence.Models.Account;

public sealed class AccountStatusRecord
{
    public long AccountStatusId { get; set; }
    public string AccountStatusCode { get; set; } = null!;
    public string Description { get; set; } = null!;
}
