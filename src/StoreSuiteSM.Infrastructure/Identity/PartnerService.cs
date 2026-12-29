using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Application.Interfaces;
using StoreSuiteSM.Application.Mapping;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Interfaces;

namespace StoreSuiteSM.Infrastructure.Identity;

public class PartnerService : IPartnerService
{
    private const string DefaultPassword = "Partner@123";

    private readonly IUnitOfWork _unitOfWork;
    private readonly UserManager<ApplicationUser> _userManager;

    public PartnerService(IUnitOfWork unitOfWork, UserManager<ApplicationUser> userManager)
    {
        _unitOfWork = unitOfWork;
        _userManager = userManager;
    }

    public async Task<IReadOnlyList<PartnerDto>> GetAllAsync()
    {
        var partners = await _unitOfWork.Partners.GetAllAsync();
        var result = new List<PartnerDto>();
        foreach (var partner in partners)
        {
            result.Add(await ToDtoAsync(partner));
        }

        return result;
    }

    public async Task<PartnerDto?> GetByIdAsync(int id)
    {
        var partner = await _unitOfWork.Partners.GetByIdAsync(id);
        return partner is null ? null : await ToDtoAsync(partner);
    }

    public async Task<IReadOnlyList<PartnerUserOptionDto>> GetAvailableUsersAsync()
    {
        var partners = await _unitOfWork.Partners.GetAllAsync();
        var linkedUserIds = partners.Where(p => p.UserId is not null).Select(p => p.UserId).ToHashSet();

        var users = await _userManager.Users.OrderBy(u => u.Email).ToListAsync();
        return users
            .Where(u => !linkedUserIds.Contains(u.Id))
            .Select(u => new PartnerUserOptionDto { Id = u.Id, Email = u.Email ?? string.Empty })
            .ToList();
    }

    public async Task<ServiceResult<PartnerCreationResultDto>> CreateAsync(CreatePartnerDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
        {
            return ServiceResult<PartnerCreationResultDto>.Failure("Partner name is required.");
        }

        if ((await _unitOfWork.Partners.FindAsync(p => p.Name == dto.Name)).Count > 0)
        {
            return ServiceResult<PartnerCreationResultDto>.Failure($"A partner named '{dto.Name}' already exists.");
        }

        string userId;
        string? generatedPassword = null;

        if (!string.IsNullOrWhiteSpace(dto.ExistingUserId))
        {
            var existingUser = await _userManager.FindByIdAsync(dto.ExistingUserId);
            if (existingUser is null)
            {
                return ServiceResult<PartnerCreationResultDto>.Failure("Selected user not found.");
            }

            if ((await _unitOfWork.Partners.FindAsync(p => p.UserId == dto.ExistingUserId)).Count > 0)
            {
                return ServiceResult<PartnerCreationResultDto>.Failure("This user is already linked to a partner.");
            }

            userId = existingUser.Id;
        }
        else if (!string.IsNullOrWhiteSpace(dto.NewUserEmail))
        {
            var existingByEmail = await _userManager.FindByEmailAsync(dto.NewUserEmail);
            if (existingByEmail is not null)
            {
                return ServiceResult<PartnerCreationResultDto>.Failure(
                    $"A user with email '{dto.NewUserEmail}' already exists. Select them from the user list instead.");
            }

            var newUser = new ApplicationUser { UserName = dto.NewUserEmail, Email = dto.NewUserEmail };
            var createResult = await _userManager.CreateAsync(newUser, DefaultPassword);
            if (!createResult.Succeeded)
            {
                return ServiceResult<PartnerCreationResultDto>.Failure(
                    string.Join(" ", createResult.Errors.Select(e => e.Description)));
            }

            userId = newUser.Id;
            generatedPassword = DefaultPassword;
        }
        else
        {
            return ServiceResult<PartnerCreationResultDto>.Failure("Select an existing user or provide an email to create one.");
        }

        var partner = new Partner
        {
            Name = dto.Name,
            ContactNumber = dto.ContactNumber,
            IsActive = dto.IsActive,
            UserId = userId
        };

        await _unitOfWork.Partners.AddAsync(partner);
        await _unitOfWork.SaveChangesAsync();

        return ServiceResult<PartnerCreationResultDto>.Success(new PartnerCreationResultDto
        {
            Partner = await ToDtoAsync(partner),
            GeneratedPassword = generatedPassword
        });
    }

    public async Task<ServiceResult<PartnerDto>> UpdateAsync(UpdatePartnerDto dto)
    {
        var partner = await _unitOfWork.Partners.GetByIdAsync(dto.Id);
        if (partner is null)
        {
            return ServiceResult<PartnerDto>.Failure("Partner not found.");
        }

        if ((await _unitOfWork.Partners.FindAsync(p => p.Name == dto.Name && p.Id != dto.Id)).Count > 0)
        {
            return ServiceResult<PartnerDto>.Failure($"A partner named '{dto.Name}' already exists.");
        }

        partner.Name = dto.Name;
        partner.ContactNumber = dto.ContactNumber;
        partner.IsActive = dto.IsActive;
        partner.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.Partners.Update(partner);
        await _unitOfWork.SaveChangesAsync();

        return ServiceResult<PartnerDto>.Success(await ToDtoAsync(partner));
    }

    public async Task<ServiceResult> UpdateDefaultPurchaseSharesAsync(IReadOnlyList<DefaultPartnerShareDto> shares)
    {
        var activePartners = (await _unitOfWork.Partners.GetAllAsync())
            .Where(p => p.IsActive)
            .OrderBy(p => p.Id)
            .ToList();

        if (activePartners.Count == 0)
        {
            return ServiceResult.Failure("Add at least one active partner before setting default purchase shares.");
        }

        if (shares.Count != activePartners.Count || shares.Select(s => s.PartnerId).Distinct().Count() != shares.Count)
        {
            return ServiceResult.Failure("Default share settings must include every active partner exactly once.");
        }

        var activeIds = activePartners.Select(p => p.Id).ToHashSet();
        if (shares.Any(s => !activeIds.Contains(s.PartnerId)))
        {
            return ServiceResult.Failure("Default shares can only be set for active partners.");
        }

        if (shares.Any(s => s.SharePercentage < 0 || s.SharePercentage > 100))
        {
            return ServiceResult.Failure("Each default share must be between 0 and 100%.");
        }

        var total = shares.Sum(s => s.SharePercentage);
        if (Math.Abs(total - 100m) > 0.01m)
        {
            return ServiceResult.Failure($"Default purchase shares must total 100%. They currently total {total:0.##}%.");
        }

        var sharesByPartnerId = shares.ToDictionary(s => s.PartnerId, s => s.SharePercentage);
        foreach (var partner in activePartners)
        {
            partner.DefaultPurchaseSharePercentage = sharesByPartnerId[partner.Id];
            partner.UpdatedAt = DateTime.UtcNow;
            _unitOfWork.Partners.Update(partner);
        }

        await _unitOfWork.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var partner = await _unitOfWork.Partners.GetByIdAsync(id);
        if (partner is null)
        {
            return ServiceResult.Failure("Partner not found.");
        }

        _unitOfWork.Partners.Remove(partner);

        try
        {
            await _unitOfWork.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return ServiceResult.Failure("This partner is used in one or more purchase orders and cannot be deleted.");
        }

        return ServiceResult.Success();
    }

    private async Task<PartnerDto> ToDtoAsync(Partner partner)
    {
        string? email = null;
        if (!string.IsNullOrEmpty(partner.UserId))
        {
            var user = await _userManager.FindByIdAsync(partner.UserId);
            email = user?.Email;
        }

        return partner.ToDto(email);
    }
}
