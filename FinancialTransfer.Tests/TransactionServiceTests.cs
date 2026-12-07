using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FinancialTransfer.Api.Data;
using FinancialTransfer.Api.DTOs;
using FinancialTransfer.Api.Entities;
using FinancialTransfer.Api.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FinancialTransfer.Tests;

public class TransactionServiceTests : IDisposable
{
    private readonly List<SqliteConnection> _connections = new();

    private AppDbContext CreateDbContext()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        _connections.Add(connection);

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        var context = new AppDbContext(options);
        context.Database.EnsureCreated();

        return context;
    }

    public void Dispose()
    {
        foreach (var conn in _connections)
        {
            conn.Dispose();
        }
    }

    private static TransactionService CreateService(AppDbContext context)
    {
        return new TransactionService(context);
    }

    private static async Task<(Account Source, Account Destination)> SeedAccountsAsync(
        AppDbContext context,
        decimal sourceBalance = 1000m,
        decimal destinationBalance = 250m,
        string currency = "TRY")
    {
        var customer1 = new Customer
        {
            FullName = "Ayşe Yılmaz",
            Email = "ayse@example.com",
            PhoneNumber = "05551112233"
        };
        var customer2 = new Customer
        {
            FullName = "Mehmet Kaya",
            Email = "mehmet@example.com",
            PhoneNumber = "05554445566"
        };

        context.Customers.AddRange(customer1, customer2);
        await context.SaveChangesAsync();

    var acc1 = new Account
        {
            CustomerId = customer1.Id,
            AccountNumber = $"ACC-{Guid.NewGuid().ToString("N")[..8]}",
            Currency = currency,
            Balance = sourceBalance
        };
        var acc2 = new Account
        {
            CustomerId = customer2.Id,
            AccountNumber = $"ACC-{Guid.NewGuid().ToString("N")[..8]}",
            Currency = currency,
            Balance = destinationBalance
        };

        context.Accounts.AddRange(acc1, acc2);
        await context.SaveChangesAsync();

        return (acc1, acc2);
    }

    [Fact]
    public async Task Transfer_ShouldUpdateBalancesAndCreateDoubleEntryRecordsWithSameGroupId()
    {
        await using var context = CreateDbContext();
        var (source, destination) = await SeedAccountsAsync(context, 1000m, 250m);
        var service = CreateService(context);

        var request = new TransferRequest(
            source.Id,
            destination.Id,
            300m,
            "Kira payı"
        );

        await service.TransferAsync(request);

        var updatedSource = await context.Accounts.FindAsync(source.Id);
        var updatedDestination = await context.Accounts.FindAsync(destination.Id);
        var transactions = await context.Transactions.ToListAsync();

        Assert.Equal(700m, updatedSource!.Balance);
        Assert.Equal(550m, updatedDestination!.Balance);
        Assert.Equal(2, transactions.Count);

        var groupIds = transactions.Select(t => t.TransferGroupId).Distinct().ToList();
        Assert.Single(groupIds);
        Assert.NotNull(groupIds[0]);
    }

    [Fact]
    public async Task Transfer_ShouldThrow_WhenInsufficientBalance()
    {
        await using var context = CreateDbContext();
        var (source, destination) = await SeedAccountsAsync(context, 100m, 250m);
        var service = CreateService(context);

        var request = new TransferRequest(
            source.Id,
            destination.Id,
            500m,
            "Yetersiz bakiye testi"
        );

        await Assert.ThrowsAnyAsync<Exception>(() => service.TransferAsync(request));

        var updatedSource = await context.Accounts.FindAsync(source.Id);
        Assert.Equal(100m, updatedSource!.Balance);
    }

    [Fact]
    public async Task Transfer_ShouldThrow_WhenSourceAndDestinationAreSameAccount()
    {
        await using var context = CreateDbContext();
        var (source, _) = await SeedAccountsAsync(context, 1000m, 250m);
        var service = CreateService(context);

        var request = new TransferRequest(
            source.Id,
            source.Id,
            100m,
            "Aynı hesap testi"
        );

        await Assert.ThrowsAnyAsync<Exception>(() => service.TransferAsync(request));
    }

    [Fact]
    public async Task Withdraw_ShouldThrow_WhenInsufficientBalance()
    {
        await using var context = CreateDbContext();
        var (source, _) = await SeedAccountsAsync(context, 100m, 250m);
        var service = CreateService(context);

        var request = new WithdrawRequest(
            source.Id,
            500m,
            "Yetersiz bakiye çekim testi"
        );

        await Assert.ThrowsAnyAsync<Exception>(() => service.WithdrawAsync(request));
    }
}