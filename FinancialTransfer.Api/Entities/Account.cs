namespace FinancialTransfer.Api.Entities;

public class Account
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public string AccountNumber { get; set; } = string.Empty;
    public string Currency { get; set; } = "TRY";
    public decimal Balance { get; set; } = 0m;
public enum AccountStatus
{
    Active = 0,
    Inactive = 1
}
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Customer Customer { get; set; } = null!;
    public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
    public Entities.AccountStatus Status { get; internal set; }
}