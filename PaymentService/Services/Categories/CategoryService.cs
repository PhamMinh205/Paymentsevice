using PaymentService.Common;
using PaymentService.DTOs.Categories;
using PaymentService.Models;
using PaymentService.Repositories.Categories;

namespace PaymentService.Services.Categories
{
    public interface ICategoryService
    {
        Task<List<CategoryResponse>> GetAsync(string userId, CategoryType? type);
        Task<ServiceResult<CategoryResponse>> GetByIdAsync(int id, string userId);
        Task<ServiceResult<CategoryResponse>> CreateAsync(string userId, CreateCategoryRequest request);
        Task<ServiceResult<CategoryResponse>> UpdateAsync(int id, string userId, UpdateCategoryRequest request);
        Task<ServiceResult<bool>> DeleteAsync(int id, string userId);
    }

    public class CategoryService : ICategoryService
    {
        private readonly ICategoryRepository _categories;
        public CategoryService(ICategoryRepository categories) => _categories = categories;

        public async Task<List<CategoryResponse>> GetAsync(string userId, CategoryType? type) =>
            (await _categories.GetVisibleForUserAsync(userId, type)).Select(Map).ToList();

        public async Task<ServiceResult<CategoryResponse>> GetByIdAsync(int id, string userId)
        {
            var category = await _categories.GetVisibleByIdAsync(id, userId);
            return category == null ? ServiceResult<CategoryResponse>.NotFound("Không tìm thấy danh mục.") : ServiceResult<CategoryResponse>.Success(Map(category));
        }

        public async Task<ServiceResult<CategoryResponse>> CreateAsync(string userId, CreateCategoryRequest request)
        {
            var category = new Category { UserId = userId, Name = request.Name.Trim(), Icon = request.Icon.Trim(), Color = request.Color.Trim(), Type = request.Type };
            await _categories.AddAsync(category);
            await _categories.SaveChangesAsync();
            return ServiceResult<CategoryResponse>.Success(Map(category));
        }

        public async Task<ServiceResult<CategoryResponse>> UpdateAsync(int id, string userId, UpdateCategoryRequest request)
        {
            var category = await _categories.GetVisibleByIdAsync(id, userId);
            if (category == null) return ServiceResult<CategoryResponse>.NotFound("Không tìm thấy danh mục.");
            if (category.UserId == null) return ServiceResult<CategoryResponse>.Forbidden("Không thể sửa danh mục hệ thống.");

            category.Name = request.Name.Trim();
            category.Icon = request.Icon.Trim();
            category.Color = request.Color.Trim();
            category.Type = request.Type;
            _categories.Update(category);
            await _categories.SaveChangesAsync();

            return ServiceResult<CategoryResponse>.Success(Map(category));
        }

        public async Task<ServiceResult<bool>> DeleteAsync(int id, string userId)
        {
            var category = await _categories.GetVisibleByIdAsync(id, userId);
            if (category == null) return ServiceResult<bool>.NotFound("Không tìm thấy danh mục.");
            if (category.UserId == null) return ServiceResult<bool>.Forbidden("Không thể xoá danh mục hệ thống.");
            if (await _categories.HasTransactionsAsync(id, userId)) return ServiceResult<bool>.Conflict("Danh mục đã có giao dịch, không thể xoá.");

            _categories.Delete(category);
            await _categories.SaveChangesAsync();
            return ServiceResult<bool>.Success(true);
        }

        private static CategoryResponse Map(Category category) => new()
        {
            Id = category.Id,
            Name = category.Name,
            Icon = category.Icon,
            Color = category.Color,
            Type = category.Type,
            IsSystem = category.UserId == null
        };
    }
}
