namespace FinancialTransfer.Api.Entities;

public class Transaction
{
    public long Id { get; set; }
    public string TransactionNumber { get; set; } = string.Empty;
    public int AccountId { get; set; }
    public int? RelatedAccountId { get; set; }
    public Guid? TransferGroupId { get; set; }
    public TransactionType Type { get; set; }
    public TransactionStatus Status { get; set; }
    public decimal Amount { get; set; }
    public string? Description { get; set; }
    public string? FailureReason { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Account Account { get; set; } = null!;
}