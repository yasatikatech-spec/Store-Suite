using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Application.Interfaces;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Enums;
using StoreSuiteSM.Domain.Interfaces;

namespace StoreSuiteSM.Application.Services;

public class BankTransactionService : IBankTransactionService
{
    private readonly IUnitOfWork _unitOfWork;

    public BankTransactionService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<BankTransactionSummaryDto> GetSummaryAsync(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        BankTransactionType? type = null)
    {
        var all = await _unitOfWork.BankTransactions.GetOrderedAsync();

        var totalIn = all.Where(t => t.Type == BankTransactionType.In).Sum(t => t.Amount);
        var totalOut = all.Where(t => t.Type == BankTransactionType.Out).Sum(t => t.Amount);

        var filtered = all.AsEnumerable();
        if (fromDate.HasValue)
        {
            var from = fromDate.Value.Date;
            filtered = filtered.Where(t => t.TransactionDate >= from);
        }
        if (toDate.HasValue)
        {
            var to = toDate.Value.Date.AddDays(1).AddTicks(-1);
            filtered = filtered.Where(t => t.TransactionDate <= to);
        }
        if (type.HasValue)
        {
            filtered = filtered.Where(t => t.Type == type.Value);
        }

        return new BankTransactionSummaryDto
        {
            AvailableBalance = totalIn - totalOut,
            TotalIn = totalIn,
            TotalOut = totalOut,
            TotalCount = all.Count,
            Transactions = filtered.Select(ToDto).ToList()
        };
    }

    public async Task<BankTransactionDto?> GetByIdAsync(int id)
    {
        var entity = await _unitOfWork.BankTransactions.GetByIdAsync(id);
        return entity is null ? null : ToDto(entity);
    }

    public async Task<ServiceResult<BankTransactionDto>> CreateAsync(CreateBankTransactionDto dto)
    {
        if (dto.Amount <= 0)
        {
            return ServiceResult<BankTransactionDto>.Failure("Amount must be greater than 0.");
        }

        if (string.IsNullOrWhiteSpace(dto.Description))
        {
            return ServiceResult<BankTransactionDto>.Failure("Description is required.");
        }

        var entity = new BankTransaction
        {
            Type = dto.Type,
            Amount = decimal.Round(dto.Amount, 2, MidpointRounding.AwayFromZero),
            Description = dto.Description.Trim(),
            TransactionDate = dto.TransactionDate,
            Reference = string.IsNullOrWhiteSpace(dto.Reference) ? null : dto.Reference.Trim()
        };

        await _unitOfWork.BankTransactions.AddAsync(entity);
        await _unitOfWork.SaveChangesAsync();

        return ServiceResult<BankTransactionDto>.Success(ToDto(entity));
    }

    public async Task<ServiceResult<BankTransactionDto>> UpdateAsync(UpdateBankTransactionDto dto)
    {
        if (dto.Amount <= 0)
        {
            return ServiceResult<BankTransactionDto>.Failure("Amount must be greater than 0.");
        }

        if (string.IsNullOrWhiteSpace(dto.Description))
        {
            return ServiceResult<BankTransactionDto>.Failure("Description is required.");
        }

        var entity = await _unitOfWork.BankTransactions.GetByIdAsync(dto.Id);
        if (entity is null)
        {
            return ServiceResult<BankTransactionDto>.Failure("Bank transaction not found.");
        }

        entity.Type = dto.Type;
        entity.Amount = decimal.Round(dto.Amount, 2, MidpointRounding.AwayFromZero);
        entity.Description = dto.Description.Trim();
        entity.TransactionDate = dto.TransactionDate;
        entity.Reference = string.IsNullOrWhiteSpace(dto.Reference) ? null : dto.Reference.Trim();
        entity.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.BankTransactions.Update(entity);
        await _unitOfWork.SaveChangesAsync();

        return ServiceResult<BankTransactionDto>.Success(ToDto(entity));
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var entity = await _unitOfWork.BankTransactions.GetByIdAsync(id);
        if (entity is null)
        {
            return ServiceResult.Failure("Bank transaction not found.");
        }

        _unitOfWork.BankTransactions.Remove(entity);
        await _unitOfWork.SaveChangesAsync();
        return ServiceResult.Success();
    }

    private static BankTransactionDto ToDto(BankTransaction entity) => new()
    {
        Id = entity.Id,
        Type = entity.Type,
        Amount = entity.Amount,
        Description = entity.Description,
        TransactionDate = entity.TransactionDate,
        Reference = entity.Reference,
        CreatedAt = entity.CreatedAt
    };
}
