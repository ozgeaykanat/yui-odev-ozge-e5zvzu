using System.ComponentModel.DataAnnotations;
using FinancialTransfer.Api.Entities;

namespace FinancialTransfer.Api.DTOs;

public record CreateCustomerRequest(
    [Required, StringLength(150, MinimumLength = 2)] string FullName,
    [Required, EmailAddress, StringLength(150)] string Email,
    [Phone, StringLength(30)] string? PhoneNumber
);

public record UpdateCustomerRequest(
    [Required, StringLength(150, MinimumLength = 2)] string FullName,
    [Required, EmailAddress, StringLength(150)] string Email,
    [Phone, StringLength(30)] string? PhoneNumber
);

public record CreateAccountRequest(
    [Required] int CustomerId,
    [Required, StringLength(3, MinimumLength = 3)] string Currency,
    [Range(0, double.MaxValue)] decimal InitialBalance = 0m
);

public record UpdateAccountStatusRequest(
    [Required] AccountStatus Status
);

public record AccountSummaryResponse(
    int Id,
    string AccountNumber,
    string Currency,
    decimal Balance,
    AccountStatus Status
);

public record AccountDetailResponse(
    int Id,
    int CustomerId,
    string CustomerName,
    string AccountNumber,
    string Currency,
    decimal Balance,
    AccountStatus Status,
    DateTime CreatedAt
);

public record CustomerResponse(
    int Id,
    string FullName,
    string Email,
    string? PhoneNumber,
    DateTime CreatedAt,
    List<AccountSummaryResponse> Accounts
);