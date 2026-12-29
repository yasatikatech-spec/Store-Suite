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
[Route("api/admin/coupons")]
public sealed class AdminCouponsController(
    ICouponService couponService,
    IRolePermissionService rolePermissionService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CouponDto>>> GetAll()
    {
        if (!await HasAccessAsync()) return Forbid();
        return Ok(await couponService.GetAllOrderedAsync());
    }

    [HttpPost]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<CouponDto>> Create(CouponDto dto)
    {
        if (!await HasAccessAsync()) return Forbid();
        var result = await couponService.CreateAsync(dto);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Create failed", detail: result.Error);

        var created = (await couponService.GetAllOrderedAsync()).OrderByDescending(c => c.Id).FirstOrDefault();
        return Ok(created);
    }

    [HttpPut("{id:int}")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<CouponDto>> Update(int id, CouponDto dto)
    {
        if (!await HasAccessAsync()) return Forbid();
        dto.Id = id;
        var result = await couponService.UpdateAsync(dto);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Update failed", detail: result.Error);
        return Ok(await couponService.GetByIdAsync(id));
    }

    [HttpDelete("{id:int}")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await HasAccessAsync()) return Forbid();
        var result = await couponService.DeleteAsync(id);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Delete failed", detail: result.Error);
        return NoContent();
    }

    private Task<bool> HasAccessAsync() => rolePermissionService.HasAccessAsync(User, AppModule.Coupons);
}
