namespace ABS.Application.Models;

/// <summary>
/// Minimal customer information approved for the synthetic preview.
/// Excludes birth dates, audit metadata, and internal relationships.
/// </summary>
public sealed record CustomerInquiryResult(
    long CustomerId,
    string CustomerNumber,
    string DisplayName,
    long CustomerStatusId);
