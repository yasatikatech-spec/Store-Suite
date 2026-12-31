using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StoreSuiteSM.Api.Contracts;
using StoreSuiteSM.Api.Filters;
using StoreSuiteSM.Application.Authorization;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Application.Interfaces;

namespace StoreSuiteSM.Api.Controllers;

[ApiController]
[Tags("Admin")]
[Authorize]
[Route("api/admin/product-types")]
public sealed class AdminProductTypesController(
    IProductTypeService productTypeService,
    IRolePermissionService rolePermissionService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<AdminProductTypeResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AdminProductTypeResponse>>> GetAll()
    {
        if (!await HasAccessAsync()) return AccessDenied();
        return Ok((await productTypeService.GetAllAsync()).Select(ToResponse).ToList());
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType<AdminProductTypeResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AdminProductTypeResponse>> GetById(int id)
    {
        if (!await HasAccessAsync()) return AccessDenied();
        var productType = await productTypeService.GetByIdAsync(id);
        return productType is null ? NotFound() : Ok(ToResponse(productType));
    }

    [HttpPost]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    [ProducesResponseType<AdminProductTypeResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AdminProductTypeResponse>> Create(SaveAdminProductTypeRequest request)
    {
        if (!await HasAccessAsync()) return AccessDenied();
        var result = await productTypeService.CreateAsync(ToDto(request));
        if (!result.Succeeded || result.Data is null)
        {
            return BadRequest(ApiProblem(StatusCodes.Status400BadRequest, "Product type could not be created", result.Error ?? "The product type could not be created."));
        }

        var response = ToResponse(result.Data);
        return CreatedAtAction(nameof(GetById), new { id = result.Data.Id }, response);
    }

    [HttpPut("{id:int}")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    [ProducesResponseType<AdminProductTypeResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AdminProductTypeResponse>> Update(
        int id,
        SaveAdminProductTypeRequest request)
    {
        if (!await HasAccessAsync()) return AccessDenied();
        var dto = ToDto(request);
        dto.Id = id;
        var result = await productTypeService.UpdateAsync(dto);
        if (!result.Succeeded || result.Data is null)
        {
            var statusCode = result.Error == "Product type not found."
                ? StatusCodes.Status404NotFound
                : StatusCodes.Status400BadRequest;
            return StatusCode(statusCode, ApiProblem(
                statusCode,
                statusCode == StatusCodes.Status404NotFound ? "Product type not found" : "Product type could not be updated",
                result.Error ?? "The product type could not be updated."));
        }

        return Ok(ToResponse(result.Data));
    }

    [HttpDelete("{id:int}")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await HasAccessAsync()) return AccessDenied();
        var result = await productTypeService.DeleteAsync(id);
        if (!result.Succeeded)
        {
            var statusCode = result.Error == "Product type not found."
                ? StatusCodes.Status404NotFound
                : StatusCodes.Status409Conflict;
            return StatusCode(statusCode, ApiProblem(
                statusCode,
                statusCode == StatusCodes.Status404NotFound ? "Product type not found" : "Product type is in use",
                result.Error ?? "The product type could not be deleted."));
        }

        return NoContent();
    }

    private Task<bool> HasAccessAsync() => rolePermissionService.HasAccessAsync(User, AppModule.ProductTypes);

    private ObjectResult AccessDenied() => StatusCode(StatusCodes.Status403Forbidden, ApiProblem(
        StatusCodes.Status403Forbidden,
        "Access denied",
        "Your role does not have permission to manage product types."));

    private ProblemDetails ApiProblem(int statusCode, string title, string detail) => new()
    {
        Status = statusCode,
        Title = title,
        Detail = detail,
        Instance = Request.Path
    };

    private static ProductTypeDto ToDto(SaveAdminProductTypeRequest request) => new()
    {
        Name = request.Name.Trim(),
        Unit = string.IsNullOrWhiteSpace(request.Unit) ? "Piece" : request.Unit.Trim(),
        TracksStock = request.TracksStock,
        AllowsDecimalQuantity = request.AllowsDecimalQuantity,
        IsActive = request.IsActive,
        Attributes = request.Attributes.Select(attribute => new ProductTypeAttributeDto
        {
            Id = attribute.Id,
            Name = attribute.Name.Trim(),
            DataType = attribute.DataType,
            IsRequired = attribute.IsRequired,
            IsVariant = attribute.IsVariant,
            DefaultValue = attribute.DefaultValue?.Trim()
        }).ToList()
    };

    private static AdminProductTypeResponse ToResponse(ProductTypeDto productType) =>
        new(
            productType.Id,
            productType.Name,
            productType.Unit,
            productType.TracksStock,
            productType.AllowsDecimalQuantity,
            productType.IsActive,
            productType.CategoryCount,
            productType.ProductItemCount,
            productType.Attributes
                .OrderBy(attribute => attribute.DisplayOrder)
                .Select(attribute => new AdminProductTypeAttributeResponse(
                    attribute.Id,
                    attribute.Name,
                    attribute.DataType,
                    attribute.IsRequired,
                    attribute.IsVariant,
                    attribute.DisplayOrder,
                    attribute.DefaultValue))
                .ToList());
}
