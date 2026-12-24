namespace ABS.Infrastructure.Persistence.Models.Configuration;

public sealed class SyntheticDataAuthorizationRecord
{
    public string DatasetCode { get; set; } = null!;

    public bool IsAuthorized { get; set; }

    public DateTimeOffset AuthorizedAt { get; set; }

    public string AuthorizedBy { get; set; } = null!;
}
