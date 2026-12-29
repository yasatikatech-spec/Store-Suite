using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StoreSuiteSM.Api.Filters;
using StoreSuiteSM.Application.Authorization;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Application.Interfaces;

namespace StoreSuiteSM.Api.Controllers;

[ApiController]
[Authorize]
[Tags("Admin")]
[Route("api/admin/expenses")]
public sealed class AdminExpensesController(
    IExpenseService expenseService,
    IExpenseCategoryService categoryService,
    IPartnerService partnerService,
    IRolePermissionService rolePermissionService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<object>> GetAll()
    {
        if (!await HasAccessAsync()) return Forbid();
        var expenses = await expenseService.GetAllAsync();
        var categories = await categoryService.GetAllAsync();
        var partners = await partnerService.GetAllAsync();
        return Ok(new
        {
            expenses,
            categories,
            partners = partners.Select(p => new { p.Id, p.Name })
        });
    }

    [HttpPost]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<ExpenseDto>> Create(CreateExpenseDto dto)
    {
        if (!await HasAccessAsync()) return Forbid();
        var result = await expenseService.CreateAsync(dto);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Create expense failed", detail: result.Error);
        return Ok(result.Data);
    }

    [HttpPut("{id:int}")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<ExpenseDto>> Update(int id, UpdateExpenseDto dto)
    {
        if (!await HasAccessAsync()) return Forbid();
        dto.Id = id;
        var result = await expenseService.UpdateAsync(dto);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Update expense failed", detail: result.Error);
        return Ok(result.Data);
    }

    [HttpDelete("{id:int}")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await HasAccessAsync()) return Forbid();
        var result = await expenseService.DeleteAsync(id);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Delete failed", detail: result.Error);
        return NoContent();
    }

    [HttpPost("categories")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<ExpenseCategoryDto>> CreateCategory(CreateCategoryRequest request)
    {
        if (!await HasAccessAsync()) return Forbid();
        var result = await categoryService.GetOrCreateAsync(new CreateExpenseCategoryDto
        {
            Name = request.Name
        });
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Create category failed", detail: result.Error);
        return Ok(result.Data);
    }

    [HttpDelete("categories/{id:int}")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<IActionResult> DeleteCategory(int id)
    {
        if (!await HasAccessAsync()) return Forbid();
        var result = await categoryService.DeleteAsync(id);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Delete failed", detail: result.Error);
        return NoContent();
    }

    private Task<bool> HasAccessAsync() => rolePermissionService.HasAccessAsync(User, AppModule.Expenses);

    public sealed record CreateCategoryRequest(string Name, string? Description);
}
