using FinancialTransfer.Api.DTOs;
using FinancialTransfer.Api.Entities;
using FinancialTransfer.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace FinancialTransfer.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TransactionsController : ControllerBase
{
    private readonly TransactionService _transactionService;

    public TransactionsController(TransactionService transactionService)
    {
        _transactionService = transactionService;
    }

    [HttpPost("deposit")]
    public async Task<ActionResult<TransactionItemResponse>> Deposit([FromBody] DepositRequest request)
    {
        var result = await _transactionService.DepositAsync(request);
        return Ok(result);
    }

    [HttpPost("withdraw")]
    public async Task<ActionResult<TransactionItemResponse>> Withdraw([FromBody] WithdrawRequest request)
    {
        var result = await _transactionService.WithdrawAsync(request);
        return Ok(result);
    }

    [HttpPost("transfer")]
    public async Task<ActionResult<TransferResultResponse>> Transfer([FromBody] TransferRequest request)
    {
        var result = await _transactionService.TransferAsync(request);
        return Ok(result);
    }

    [HttpGet("account/{accountId:int}")]
    public async Task<ActionResult<List<TransactionItemResponse>>> GetByAccount(
        int accountId,
        [FromQuery] TransactionType? type,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate)
    {
        var result = await _transactionService.GetAccountTransactionsAsync(accountId, type, fromDate, toDate);
        return Ok(result);
    }

    [HttpGet("account/{accountId:int}/summary")]
    public async Task<ActionResult<TransactionSummaryResponse>> GetSummary(int accountId)
    {
        var summary = await _transactionService.GetAccountSummaryAsync(accountId);
        return Ok(summary);
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<TransactionItemResponse>>> GetAll([FromQuery] TransactionQueryRequest request)
    {
        var result = await _transactionService.GetTransactionsAsync(request);
        return Ok(result);
    }
[HttpGet("{id:long}")]
    public async Task<ActionResult<TransactionItemResponse>> GetById(long id)
    {
        var item = await _transactionService.GetTransactionByIdAsync(id);
        return Ok(item);
    }
}