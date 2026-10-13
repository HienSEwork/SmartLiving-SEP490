using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.LocalServices;

/// <summary>Create or update a service category (unique code); used by both category endpoints.</summary>
public sealed class ServiceCategoryService(IServiceCategoryRepository categories, IUnitOfWork unitOfWork)
{
    public async Task<ServiceCategoryResponse> SaveAsync(Guid? id, SaveServiceCategoryRequest request, CancellationToken cancellationToken)
    {
        var code = request.Code?.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(code) || code.Length > 40 || code.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_' && c != '-'))
            throw LocalServiceRules.Invalid("code", "Mã danh mục tối đa 40 ký tự, chỉ gồm chữ, số, dấu - hoặc _.");
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 80) throw LocalServiceRules.Invalid("name", "Tên danh mục bắt buộc, tối đa 80 ký tự.");
        if (LocalServiceRules.Clean(request.Icon)?.Length > 80) throw LocalServiceRules.Invalid("icon", "Biểu tượng tối đa 80 ký tự.");
        if (request.SortOrder < 0) throw LocalServiceRules.Invalid("sortOrder", "Thứ tự phải từ 0 trở lên.");
        if ((await categories.GetAllAsync(cancellationToken)).Any(c => c.Id != id && string.Equals(c.Code, code, StringComparison.OrdinalIgnoreCase))) throw LocalServiceRules.Conflict("Mã danh mục đã tồn tại.");
        var entity = id.HasValue ? await categories.GetByIdAsync(id.Value, cancellationToken) ?? throw BusinessException.NotFound("service category")
            : new ServiceCategory(Guid.NewGuid(), code, request.Name.Trim(), LocalServiceRules.Clean(request.Icon), request.SortOrder);
        entity.Update(code, request.Name.Trim(), LocalServiceRules.Clean(request.Icon), request.SortOrder, request.IsActive);
        if (!id.HasValue) await categories.AddAsync(entity, cancellationToken);
        try { await unitOfWork.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        { throw LocalServiceRules.Conflict("Mã danh mục đã tồn tại."); }
        return LocalServiceRules.MapCategory(entity);
    }
}
