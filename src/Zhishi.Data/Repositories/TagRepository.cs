using Microsoft.EntityFrameworkCore;
using Zhishi.Core.Interfaces;
using Zhishi.Core.Models;

namespace Zhishi.Data.Repositories;

public class TagRepository : ITagRepository
{
    private readonly ZhishiDbContext _db;

    public TagRepository(ZhishiDbContext db)
    {
        _db = db;
    }

    public async Task<List<Tag>> GetAllAsync()
    {
        return await _db.Tags
            .OrderBy(t => t.Name)
            .ToListAsync();
    }

    public async Task<Tag?> GetByIdAsync(int id)
    {
        return await _db.Tags.FindAsync(id);
    }

    public async Task<Tag?> GetByNameAsync(string name)
    {
        return await _db.Tags.FirstOrDefaultAsync(t => t.Name == name);
    }

    public async Task<Tag> AddAsync(Tag tag)
    {
        _db.Tags.Add(tag);
        await _db.SaveChangesAsync();
        return tag;
    }

    public async Task DeleteAsync(int id)
    {
        var entity = await _db.Tags.FindAsync(id);
        if (entity != null)
        {
            _db.Tags.Remove(entity);
            await _db.SaveChangesAsync();
        }
    }
}
