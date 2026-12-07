using FinancialTransfer.Api.Data;
using FinancialTransfer.Api.DTOs;
using FinancialTransfer.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace FinancialTransfer.Api.Services;

public class CustomerAccountService
{
    private readonly AppDbContext _context;

    public CustomerAccountService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<CustomerResponse> CreateCustomerAsync(CreateCustomerRequest request)
    {
        var emailExists = await _context.Customers
            .AnyAsync(c => c.Email.ToLower() == request.Email.Trim().ToLower());

        if (emailExists)
            throw new InvalidOperationException("Bu e-posta adresiyle kayıtlı bir müşteri zaten mevcut.");

        var customer = new Customer
        {
            FullName = request.FullName.Trim(),
            Email = request.Email.Trim(),
            PhoneNumber = request.PhoneNumber?.Trim()
        };

        _context.Customers.Add(customer);
        await _context.SaveChangesAsync();

        return MapToCustomerResponse(customer);
    }

    public async Task<CustomerResponse> UpdateCustomerAsync(int id, UpdateCustomerRequest request)
    {
        var customer = await _context.Customers
            .Include(c => c.Accounts)
            .FirstOrDefaultAsync(c => c.Id == id)
            ?? throw new KeyNotFoundException("Müşteri bulunamadı.");

        var emailInUse = await _context.Customers
            .AnyAsync(c => c.Id != id && c.Email.ToLower() == request.Email.Trim().ToLower());

        if (emailInUse)
            throw new InvalidOperationException("Bu e-posta adresi başka bir müşteride kayıtlı.");

        customer.FullName = request.FullName.Trim();
        customer.Email = request.Email.Trim();
        customer.PhoneNumber = request.PhoneNumber?.Trim();

        await _context.SaveChangesAsync();

        return MapToCustomerResponse(customer);
    }

    public async Task<List<CustomerResponse>> GetAllCustomersAsync()
    {
        var customers = await _context.Customers
            .AsNoTracking()
            .Include(c => c.Accounts)
            .OrderBy(c => c.Id)
            .ToListAsync();

        return customers.Select(MapToCustomerResponse).ToList();
    }

    public async Task<List<AccountDetailResponse>> GetAllAccountsAsync()
    {
        return await _context.Accounts
            .AsNoTracking()
            .Include(a => a.Customer)
            .OrderBy(a => a.Id)
            .Select(a => new AccountDetailResponse(
                a.Id,
                a.CustomerId,
                a.Customer.FullName,
                a.AccountNumber,
                a.Currency,
                a.Balance,
                a.Status,
                a.CreatedAt
            ))
            .ToListAsync();
    }

    public async Task<AccountDetailResponse> CreateAccountAsync(CreateAccountRequest request)
    {
        var customer = await _context.Customers.FindAsync(request.CustomerId)
            ?? throw new KeyNotFoundException("Hesap açılacak müşteri bulunamadı.");

        var account = new Account
        {
            CustomerId = customer.Id,
            AccountNumber = GenerateAccountNumber(),
            Currency = request.Currency.Trim().ToUpperInvariant(),
            Balance = Math.Round(request.InitialBalance, 2),
            Status = AccountStatus.Active
        };

        _context.Accounts.Add(account);
        await _context.SaveChangesAsync();

        return new AccountDetailResponse(
            account.Id,
            customer.Id,
            customer.FullName,
            account.AccountNumber,
            account.Currency,
            account.Balance,
            account.Status,
            account.CreatedAt
        );
    }

    public async Task<AccountDetailResponse> GetAccountByIdAsync(int accountId)
    {
        var account = await _context.Accounts
            .AsNoTracking()
            .Include(a => a.Customer)
            .FirstOrDefaultAsync(a => a.Id == accountId)
            ?? throw new KeyNotFoundException("Hesap bulunamadı.");

        return new AccountDetailResponse(
            account.Id,
            account.CustomerId,
            account.Customer.FullName,
            account.AccountNumber,
            account.Currency,
            account.Balance,
            account.Status,
            account.CreatedAt
        );
    }

    public async Task<AccountDetailResponse> UpdateAccountStatusAsync(int accountId, AccountStatus status)
    {
        var account = await _context.Accounts
            .Include(a => a.Customer)
            .FirstOrDefaultAsync(a => a.Id == accountId)
            ?? throw new KeyNotFoundException("Hesap bulunamadı.");

        if (account.Status == status)
            throw new InvalidOperationException("Hesap zaten bu durumda.");

        if (status == AccountStatus.Passive && account.Balance != 0m)
            throw new InvalidOperationException("Bakiyesi sıfır olmayan hesap pasife alınamaz.");

        if (account.Status == AccountStatus.Passive && account.Balance > 0m)
        {
            status = AccountStatus.Active;
        }

        account.Status = status;
        await _context.SaveChangesAsync();

        return new AccountDetailResponse(
            account.Id,
            account.CustomerId,
            account.Customer.FullName,
            account.AccountNumber,
            account.Currency,
            account.Balance,
            account.Status,
            account.CreatedAt
        );
    }

    private static string GenerateAccountNumber()
    {
        return $"TR{DateTime.UtcNow:yyyyMMdd}{Random.Shared.Next(100000, 999999)}";
    }

    private static CustomerResponse MapToCustomerResponse(Customer customer)
    {
        return new CustomerResponse(
            customer.Id,
            customer.FullName,
            customer.Email,
            customer.PhoneNumber,
            customer.CreatedAt,
            customer.Accounts.Select(a => new AccountSummaryResponse(
                a.Id,
                a.AccountNumber,
                a.Currency,
                a.Balance,
                a.Status
            )).ToList()
        );
    }
}