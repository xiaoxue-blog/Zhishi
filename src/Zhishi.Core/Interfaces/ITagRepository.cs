using Zhishi.Core.Models;

namespace Zhishi.Core.Interfaces;

public interface ITagRepository
{
    Task<List<Tag>> GetAllAsync();
    Task<Tag?> GetByIdAsync(int id);
    Task<Tag?> GetByNameAsync(string name);
    Task<Tag> AddAsync(Tag tag);
    Task DeleteAsync(int id);
}
