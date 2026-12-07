using FinancialTransfer.Api.DTOs;
using FinancialTransfer.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace FinancialTransfer.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AccountsController : ControllerBase
{
    private readonly CustomerAccountService _service;

    public AccountsController(CustomerAccountService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<AccountDetailResponse>>> GetAll()
    {
        var accounts = await _service.GetAllAccountsAsync();
        return Ok(accounts);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<AccountDetailResponse>> GetById(int id)
    {
        var account = await _service.GetAccountByIdAsync(id);
        return Ok(account);
    }

    [HttpPost]
    public async Task<ActionResult<AccountDetailResponse>> Create([FromBody] CreateAccountRequest request)
    {
        var created = await _service.CreateAccountAsync(request);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPatch("{id:int}/status")]
    public async Task<ActionResult<AccountDetailResponse>> UpdateStatus(int id, [FromBody] UpdateAccountStatusRequest request)
    {
        
        var updated = await _service.UpdateAccountStatusAsync(id, request.Status);
        
        return Ok(updated);
    }
}