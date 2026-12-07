using FinancialTransfer.Api.Data;
using FinancialTransfer.Api.DTOs;
using FinancialTransfer.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace FinancialTransfer.Api.Services;

public class TransactionService
{
    // true  : bakiyesi 0'a düşen aktif hesap otomatik pasife alınır.
    // false : sadece "0 bakiyeli pasif hesap para gelince aktif olur" kuralı çalışır.
    private const bool DeactivateOnZeroBalance = true;

    private readonly AppDbContext _context;

    public TransactionService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<TransactionItemResponse> DepositAsync(DepositRequest request)
    {
        var amount = Math.Round(request.Amount, 2);
        if (amount <= 0)
            throw new ArgumentException("Yatırılacak tutar sıfırdan büyük olmalıdır.");

        await using var dbTx = await _context.Database.BeginTransactionAsync();

        var account = await LockAccountAsync(request.AccountId)
            ?? throw new KeyNotFoundException("Hesap bulunamadı.");

        EnsureAccountCanReceiveFunds(account);

        var previousBalance = account.Balance;
        account.Balance = Math.Round(account.Balance + amount, 2);
        ActivateIfWasEmptyAndNowFunded(account, previousBalance);

        var tx = new Transaction
        {
            TransactionNumber = GenerateTransactionNumber("DEP"),
            AccountId = account.Id,
            RelatedAccountId = null,
            TransferGroupId = null,
            Type = TransactionType.Deposit,
            Status = TransactionStatus.Success,
            Amount = amount,
            Description = request.Description?.Trim() ?? "Para yatırma işlemi"
        };

        _context.Transactions.Add(tx);
        await _context.SaveChangesAsync();
        await dbTx.CommitAsync();

        return MapToResponse(tx);
    }

    public async Task<TransactionItemResponse> WithdrawAsync(WithdrawRequest request)
    {
        var amount = Math.Round(request.Amount, 2);
        if (amount <= 0)
            throw new ArgumentException("Çekilecek tutar sıfırdan büyük olmalıdır.");

        await using var dbTx = await _context.Database.BeginTransactionAsync();

        var account = await LockAccountAsync(request.AccountId)
            ?? throw new KeyNotFoundException("Hesap bulunamadı.");

        EnsureAccountIsActive(account);

        if (account.Balance < amount)
            throw new InvalidOperationException("Yetersiz bakiye.");

        account.Balance = Math.Round(account.Balance - amount, 2);
        DeactivateIfBalanceIsZero(account);

        var tx = new Transaction
        {
            TransactionNumber = GenerateTransactionNumber("WDR"),
            AccountId = account.Id,
            RelatedAccountId = null,
            TransferGroupId = null,
            Type = TransactionType.Withdraw,
            Status = TransactionStatus.Success,
            Amount = amount,
            Description = request.Description?.Trim() ?? "Para çekme işlemi"
        };

        _context.Transactions.Add(tx);
        await _context.SaveChangesAsync();
        await dbTx.CommitAsync();

        return MapToResponse(tx);
    }

    public async Task<TransferResultResponse> TransferAsync(TransferRequest request)
    {
        if (request.SourceAccountId == request.DestinationAccountId)
            throw new ArgumentException("Gönderen ve alıcı hesap aynı olamaz.");

        var amount = Math.Round(request.Amount, 2);
        if (amount <= 0)
            throw new ArgumentException("Transfer tutarı sıfırdan büyük olmalıdır.");

        await using var dbTx = await _context.Database.BeginTransactionAsync();

        // Deadlock'u önlemek için kilitler her zaman küçük Id'den büyüğe alınır.
        var firstId = Math.Min(request.SourceAccountId, request.DestinationAccountId);
        var secondId = Math.Max(request.SourceAccountId, request.DestinationAccountId);

        var firstLocked = await LockAccountAsync(firstId)
            ?? throw new KeyNotFoundException($"Hesap bulunamadı (Id: {firstId}).");

        var secondLocked = await LockAccountAsync(secondId)
            ?? throw new KeyNotFoundException($"Hesap bulunamadı (Id: {secondId}).");

        var sourceAccount = request.SourceAccountId == firstId ? firstLocked : secondLocked;
        var destinationAccount = request.DestinationAccountId == firstId ? firstLocked : secondLocked;

        EnsureAccountIsActive(sourceAccount);
        EnsureAccountCanReceiveFunds(destinationAccount);

        if (!string.Equals(sourceAccount.Currency, destinationAccount.Currency, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Farklı para birimlerine sahip hesaplar arasında transfer yapılamaz.");

        if (sourceAccount.Balance < amount)
            throw new InvalidOperationException("Gönderen hesabın bakiyesi yetersiz.");

        var destinationPreviousBalance = destinationAccount.Balance;

        sourceAccount.Balance = Math.Round(sourceAccount.Balance - amount, 2);
        destinationAccount.Balance = Math.Round(destinationAccount.Balance + amount, 2);

        DeactivateIfBalanceIsZero(sourceAccount);
        ActivateIfWasEmptyAndNowFunded(destinationAccount, destinationPreviousBalance);

        var transferGroupId = Guid.NewGuid();
        var desc = request.Description?.Trim() ?? "Hesaplar arası transfer";

        var debitTx = new Transaction
        {
            TransactionNumber = GenerateTransactionNumber("TRF-DR"),
            AccountId = sourceAccount.Id,
            RelatedAccountId = destinationAccount.Id,
            TransferGroupId = transferGroupId,
            Type = TransactionType.TransferDebit,
            Status = TransactionStatus.Success,
            Amount = amount,
            Description = desc
        };

        var creditTx = new Transaction
        {
            TransactionNumber = GenerateTransactionNumber("TRF-CR"),
            AccountId = destinationAccount.Id,
            RelatedAccountId = sourceAccount.Id,
            TransferGroupId = transferGroupId,
            Type = TransactionType.TransferCredit,
            Status = TransactionStatus.Success,
            Amount = amount,
            Description = desc
        };

        _context.Transactions.AddRange(debitTx, creditTx);
        await _context.SaveChangesAsync();
        await dbTx.CommitAsync();

        return new TransferResultResponse(
            transferGroupId,
            amount,
            sourceAccount.Balance,
            destinationAccount.Balance,
            MapToResponse(debitTx),
            MapToResponse(creditTx)
        );
    }

    public async Task<PagedResult<TransactionItemResponse>> GetTransactionsAsync(TransactionQueryRequest request)
    {
        var page = request.Page < 1 ? 1 : request.Page;
        var pageSize = Math.Clamp(request.PageSize, 1, 100);

        var query = _context.Transactions
            .AsNoTracking()
            .AsQueryable();

        if (request.AccountId.HasValue)
            query = query.Where(t => t.AccountId == request.AccountId.Value);

        if (request.Type.HasValue)
            query = query.Where(t => t.Type == request.Type.Value);

        if (request.FromDate.HasValue)
            query = query.Where(t => t.CreatedAt >= request.FromDate.Value);

        if (request.ToDate.HasValue)
            query = query.Where(t => t.CreatedAt <= request.ToDate.Value);

        if (request.MinAmount.HasValue)
            query = query.Where(t => t.Amount >= request.MinAmount.Value);

        if (request.MaxAmount.HasValue)
            query = query.Where(t => t.Amount <= request.MaxAmount.Value);

        var totalCount = await query.CountAsync();
        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);

        var isAsc = string.Equals(request.SortDir, "asc", StringComparison.OrdinalIgnoreCase);

        query = (request.SortBy?.Trim().ToLowerInvariant()) switch
        {
            "amount" => isAsc
                ? query.OrderBy(t => t.Amount).ThenBy(t => t.Id)
                : query.OrderByDescending(t => t.Amount).ThenByDescending(t => t.Id),
            "id" => isAsc
                ? query.OrderBy(t => t.Id)
                : query.OrderByDescending(t => t.Id),
            _ => isAsc
                ? query.OrderBy(t => t.CreatedAt).ThenBy(t => t.Id)
                : query.OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.Id)
        };

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResult<TransactionItemResponse>(
            items.Select(MapToResponse).ToList(),
            totalCount,
            page,
            pageSize,
            totalPages
        );
    }

    public async Task<TransactionItemResponse> GetTransactionByIdAsync(long id)
    {
        var tx = await _context.Transactions
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id)
            ?? throw new KeyNotFoundException("İşlem kaydı bulunamadı.");

        return MapToResponse(tx);
    }

    public async Task<List<TransactionItemResponse>> GetAccountTransactionsAsync(
        int accountId,
        TransactionType? type = null,
        DateTime? fromDate = null,
        DateTime? toDate = null)
    {
        var accountExists = await _context.Accounts.AnyAsync(a => a.Id == accountId);
        if (!accountExists)
            throw new KeyNotFoundException("Hesap bulunamadı.");

        var query = _context.Transactions
            .AsNoTracking()
            .Where(t => t.AccountId == accountId);

        if (type.HasValue)
            query = query.Where(t => t.Type == type.Value);

        if (fromDate.HasValue)
            query = query.Where(t => t.CreatedAt >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(t => t.CreatedAt <= toDate.Value);

        var list = await query
            .OrderByDescending(t => t.CreatedAt)
            .ThenByDescending(t => t.Id)
            .ToListAsync();

        return list.Select(MapToResponse).ToList();
    }

    public async Task<TransactionSummaryResponse> GetAccountSummaryAsync(int accountId)
    {
        var accountExists = await _context.Accounts.AnyAsync(a => a.Id == accountId);
        if (!accountExists)
            throw new KeyNotFoundException("Hesap bulunamadı.");

        // Tüm entity yerine sadece gereken iki alan çekilir.
        // Toplama bellekte yapılır: SQLite, decimal için SQL tarafında SUM desteklemez.
        var rows = await _context.Transactions
            .AsNoTracking()
            .Where(t => t.AccountId == accountId && t.Status == TransactionStatus.Success)
            .Select(t => new { t.Type, t.Amount })
            .ToListAsync();

        var deposits = rows.Where(t => t.Type == TransactionType.Deposit).Sum(t => t.Amount);
        var withdrawals = rows.Where(t => t.Type == TransactionType.Withdraw).Sum(t => t.Amount);
        var debits = rows.Where(t => t.Type == TransactionType.TransferDebit).Sum(t => t.Amount);
        var credits = rows.Where(t => t.Type == TransactionType.TransferCredit).Sum(t => t.Amount);

        return new TransactionSummaryResponse(
            accountId,
            deposits,
            withdrawals,
            debits,
            credits,
            rows.Count
        );
    }

    private async Task<Account?> LockAccountAsync(int accountId)
    {
        var isSqlite = _context.Database.ProviderName?
            .Contains("Sqlite", StringComparison.OrdinalIgnoreCase) == true;

        if (isSqlite)
        {
            return await _context.Accounts
                .FirstOrDefaultAsync(a => a.Id == accountId);
        }

        return await _context.Accounts
            .FromSql($"SELECT * FROM accounts WHERE \"Id\" = {accountId} FOR UPDATE")
            .FirstOrDefaultAsync();
    }

    private static void EnsureAccountIsActive(Account account)
    {
        if (account.Status != AccountStatus.Active)
            throw new InvalidOperationException("İşlem yalnızca aktif durumdaki hesaplarda gerçekleştirilebilir.");
    }

    private static void EnsureAccountCanReceiveFunds(Account account)
    {
        if (account.Status != AccountStatus.Active && account.Status != AccountStatus.Passive)
            throw new InvalidOperationException("Bu durumdaki hesap para girişi kabul edemez.");
    }

    /// <summary>
    /// Hesap pasifse, para gelmeden önce bakiyesi 0 (veya altı) idiyse ve şimdi bakiye pozitifse aktifleştirir.
    /// Bakiyesi dolu olup elle pasife alınmış hesaplar bu kuralla kendiliğinden aktifleşmez.
    /// </summary>
    private static void ActivateIfWasEmptyAndNowFunded(Account account, decimal previousBalance)
    {
        if (account.Status == AccountStatus.Passive && previousBalance <= 0m && account.Balance > 0m)
            account.Status = AccountStatus.Active;
    }

    /// <summary>
    /// Aktif hesabın bakiyesi 0'a düştüyse pasife alır.
    /// </summary>
    private static void DeactivateIfBalanceIsZero(Account account)
    {
        if (DeactivateOnZeroBalance && account.Status == AccountStatus.Active && account.Balance <= 0m)
            account.Status = AccountStatus.Passive;
    }

    private static string GenerateTransactionNumber(string prefix)
    {
        // Saniye + rastgele sayı yoğun yükte çakışabildiği için Guid parçası eklendi.
        return $"{prefix}-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
    }

    private static TransactionItemResponse MapToResponse(Transaction tx)
    {
        return new TransactionItemResponse(
            tx.Id,
            tx.TransactionNumber,
            tx.AccountId,
            tx.RelatedAccountId,
            tx.TransferGroupId,
            tx.Type,
            tx.Status,
            tx.Amount,
            tx.Description,
            tx.FailureReason,
            tx.CreatedAt
        );
    }
}