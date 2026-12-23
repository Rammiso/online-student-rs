namespace OnlineSrs.Api.Dtos;

/// <summary>Data for a new applicant account (US-01).</summary>
public sealed record RegisterRequest(string? FullName, string? Email, string? NationalId, string? Password);

public sealed record LoginRequest(string? Email, string? Password);

public sealed record LoginResponse(string Token, DateTime ExpiresAtUtc, int UserId, string FullName, string Role);

public sealed record UserResponse(int UserId, string FullName, string Email, string? NationalId, string Role, bool IsActive, DateTime CreatedAt);

/// <summary>Data for a new registrar officer account (US-20).</summary>
public sealed record CreateRegistrarRequest(string? FullName, string? Email, string? Password);

public sealed record RegistrarResponse(int UserId, string FullName, string Email, bool IsActive, DateTime CreatedAt);
