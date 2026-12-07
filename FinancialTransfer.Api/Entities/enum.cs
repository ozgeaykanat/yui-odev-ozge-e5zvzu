namespace FinancialTransfer.Api.Entities;

public enum AccountStatus
{
    Active = 1,
    Passive = 2
}

public enum TransactionType
{
    Deposit = 1,        // Hesaba para yükleme
    Withdraw = 2,       // Hesaptan para çekme
    TransferDebit = 3,  // Transfer - kaynak hesaptan çıkış
    TransferCredit = 4  // Transfer - hedef hesaba giriş
}

public enum TransactionStatus
{
    Pending = 1,
    Success = 2,
    Failed = 3
}