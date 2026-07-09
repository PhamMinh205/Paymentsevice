using Microsoft.AspNetCore.Mvc;
using PaymentService.DTOs.Categories;
using PaymentService.Models;
using PaymentService.Services.Categories;

namespace PaymentService.Controllers.Api
{
    public class CategoriesController : BaseApiController
    {
        private readonly ICategoryService _categories;
        public CategoriesController(ICategoryService categories) => _categories = categories;

        [HttpGet]
        public async Task<ActionResult<List<CategoryResponse>>> Get([FromQuery] CategoryType? type = null) => await _categories.GetAsync(CurrentUserId, type);

        [HttpGet("{id:int}")]
        public async Task<ActionResult> GetById(int id) => FromResult(await _categories.GetByIdAsync(id, CurrentUserId));

        [HttpPost]
        public async Task<ActionResult> Create(CreateCategoryRequest request) => FromResult(await _categories.CreateAsync(CurrentUserId, request));

        [HttpPut("{id:int}")]
        public async Task<ActionResult> Update(int id, UpdateCategoryRequest request) => FromResult(await _categories.UpdateAsync(id, CurrentUserId, request));

        [HttpDelete("{id:int}")]
        public async Task<ActionResult> Delete(int id) => FromResult(await _categories.DeleteAsync(id, CurrentUserId));
    }
}
