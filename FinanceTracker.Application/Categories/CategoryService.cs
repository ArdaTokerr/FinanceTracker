using FinanceTracker.Application.Common.Exceptions;
using FinanceTracker.Application.Common.Interfaces;
using FinanceTracker.Domain.Entities;
using FluentValidation;

namespace FinanceTracker.Application.Categories;

public class CategoryService(
    ICategoryRepository repository,
    ICurrentUserService currentUser,
    IValidator<CreateCategoryRequest> createValidator,
    IValidator<UpdateCategoryRequest> updateValidator) : ICategoryService
{
    public async Task<List<CategoryDto>> GetAllAsync()
    {
        var categories = await repository.GetAllAsync(currentUser.UserId);
        return categories.Select(ToDto).ToList();
    }

    public async Task<CategoryDto> GetByIdAsync(Guid id)
    {
        var category = await GetOwnCategoryAsync(id);
        return ToDto(category);
    }

    public async Task<CategoryDto> CreateAsync(CreateCategoryRequest request)
    {
        await createValidator.ValidateAndThrowAsync(request);

        var name = request.Name.Trim();
        if (await repository.NameExistsAsync(currentUser.UserId, name, request.Type))
            throw new ConflictException($"'{name}' adında bir kategori zaten var.");

        var category = new Category
        {
            Name = name,
            Type = request.Type,
            Color = request.Color ?? "#808080",
            UserId = currentUser.UserId
        };

        repository.Add(category);
        await repository.SaveChangesAsync();
        return ToDto(category);
    }

    public async Task<CategoryDto> UpdateAsync(Guid id, UpdateCategoryRequest request)
    {
        await updateValidator.ValidateAndThrowAsync(request);

        var category = await GetOwnCategoryAsync(id);
        var name = request.Name.Trim();

        if (await repository.NameExistsAsync(currentUser.UserId, name, category.Type, excludeId: id))
            throw new ConflictException($"'{name}' adında bir kategori zaten var.");

        category.Name = name;
        category.Color = request.Color ?? category.Color;

        await repository.SaveChangesAsync();
        return ToDto(category);
    }

    public async Task DeleteAsync(Guid id)
    {
        var category = await GetOwnCategoryAsync(id);

        if (await repository.HasTransactionsAsync(id))
            throw new ConflictException("Bu kategoriye ait işlemler var. Önce onları silmelisin.");

        repository.Remove(category);
        await repository.SaveChangesAsync();
    }

    // Başkasının kategorisine erişmeye çalışan da "bulunamadı" alır, kaydın varlığını bile öğrenemez
    private async Task<Category> GetOwnCategoryAsync(Guid id) =>
        await repository.GetByIdAsync(id, currentUser.UserId)
        ?? throw new NotFoundException("Kategori", id);

    private static CategoryDto ToDto(Category c) => new(c.Id, c.Name, c.Type, c.Color);
}