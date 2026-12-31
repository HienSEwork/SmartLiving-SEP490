using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.LocalServices;

public sealed class DeleteServiceCategoryHandler(
    IServiceCategoryRepository categories, ILocalServiceRepository localServiceRepository, IUnitOfWork unitOfWork)
{
    public async Task HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var category = await categories.GetByIdAsync(id, cancellationToken) ?? throw BusinessException.NotFound("service category");
        if (await localServiceRepository.AnyAsync(s => s.CategoryId == id || s.OtherCategories.Any(c => c.CategoryId == id), cancellationToken))
            throw LocalServiceRules.Conflict("Danh mục đang được sử dụng; hãy ngừng sử dụng thay vì xóa để giữ lịch sử.");
        categories.Remove(category);
        try { await unitOfWork.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateException) { throw LocalServiceRules.Conflict("Danh mục đang được sử dụng, không thể xóa."); }
    }
}
