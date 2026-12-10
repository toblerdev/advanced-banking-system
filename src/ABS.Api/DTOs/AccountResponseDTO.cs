namespace ABS.Api.DTOS;

public sealed record AccountResponseDTO(
    long AccountId,
    string AccountType,
    decimal Balance);
