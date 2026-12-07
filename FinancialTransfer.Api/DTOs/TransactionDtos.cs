using System.ComponentModel.DataAnnotations;
using FinancialTransfer.Api.Entities;

namespace FinancialTransfer.Api.DTOs;

public record TransactionQueryRequest(
    int? AccountId = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    TransactionType? Type = null,
    decimal? MinAmount = null,
    decimal? MaxAmount = null,
    string? SortBy = "date",   // "date" | "amount" | "id"
    string? SortDir = "desc",  // "asc" | "desc"
    int Page = 1,
    int PageSize = 20
);

public record PagedResult<T>(
    IReadOnlyList<T> Items,
    int TotalCount,
    int Page,
    int PageSize,
    int TotalPages
);

public record DepositRequest(
    [Required] int AccountId,
    [Required, Range(0.01, double.MaxValue)] decimal Amount,
    [StringLength(250)] string? Description
);

public record WithdrawRequest(
    [Required] int AccountId,
    [Required, Range(0.01, double.MaxValue)] decimal Amount,
    [StringLength(250)] string? Description
);

public record TransferRequest(
    [Required] int SourceAccountId,
    [Required] int DestinationAccountId,
    [Required, Range(0.01, double.MaxValue)] decimal Amount,
    [StringLength(250)] string? Description
);

public record TransactionItemResponse(
    long Id,
    string TransactionNumber,
    int AccountId,
    int? RelatedAccountId,
    Guid? TransferGroupId,
    TransactionType Type,
    TransactionStatus Status,
    decimal Amount,
    string? Description,
    string? FailureReason,
    DateTime CreatedAt
);

public record TransferResultResponse(
    Guid TransferGroupId,
    decimal Amount,
    decimal SourceBalanceAfter,
    decimal DestinationBalanceAfter,
    TransactionItemResponse DebitTransaction,
    TransactionItemResponse CreditTransaction
);

public record TransactionSummaryResponse(
    int AccountId,
    decimal TotalDeposits,
    decimal TotalWithdrawals,
    decimal TotalTransferDebits,
    decimal TotalTransferCredits,
    int TransactionCount
);