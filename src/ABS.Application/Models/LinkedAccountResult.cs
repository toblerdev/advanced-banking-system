namespace ABS.Application.Models;

/// <summary>Ownership of the selected customer only. No other party is identified.</summary>
public sealed record LinkedAccountResult(
    AccountInquiryResult Account,
    string RoleCode,
    bool IsPrimaryOwner,
    bool IsJointOwner);
