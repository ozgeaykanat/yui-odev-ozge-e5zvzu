using FinancialTransfer.Api.DTOs;
using FinancialTransfer.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace FinancialTransfer.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CustomersController : ControllerBase
{
    private readonly CustomerAccountService _service;

    public CustomersController(CustomerAccountService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<List<CustomerResponse>>> GetAll()
    {
        var customers = await _service.GetAllCustomersAsync();
        return Ok(customers);
    }

    [HttpPost]
    public async Task<ActionResult<CustomerResponse>> Create([FromBody] CreateCustomerRequest request)
    {
        var created = await _service.CreateCustomerAsync(request);
        return CreatedAtAction(nameof(GetAll), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<CustomerResponse>> Update(int id, [FromBody] UpdateCustomerRequest request)
    {
        var updated = await _service.UpdateCustomerAsync(id, request);
        return Ok(updated);
    }
}