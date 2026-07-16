using Microsoft.EntityFrameworkCore;
using Zhishi.Core.Interfaces;
using Zhishi.Core.Models;

namespace Zhishi.Data.Repositories;

public class CategoryRepository : ICategoryRepository
{
    private readonly ZhishiDbContext _db;

    public CategoryRepository(ZhishiDbContext db)
    {
        _db = db;
    }

    public async Task<List<Category>> GetAllAsync()
    {
        return await _db.Categories
            .OrderBy(c => c.Id)
            .ToListAsync();
    }

    public async Task<Category?> GetByIdAsync(int id)
    {
        return await _db.Categories.FindAsync(id);
    }

    public async Task<Category> AddAsync(Category category)
    {
        _db.Categories.Add(category);
        await _db.SaveChangesAsync();
        return category;
    }

    public async Task UpdateAsync(Category category)
    {
        _db.Categories.Update(category);
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var entity = await _db.Categories.FindAsync(id);
        if (entity != null)
        {
            _db.Categories.Remove(entity);
            await _db.SaveChangesAsync();
        }
    }
}
