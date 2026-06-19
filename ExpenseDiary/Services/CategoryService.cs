using ExpenseDiary.Data;
using ExpenseDiary.Models;
using Microsoft.EntityFrameworkCore;

namespace ExpenseDiary.Services;

public class CategoryService
{
    private readonly AppDbContext _db;

    public CategoryService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<Category>> GetAllAsync()
    {
        return await _db.Categories
            .OrderBy(c => c.Name)
            .ToListAsync();
    }
    
    public async Task<Category?> CreateAsync(string name)
    {
        var alreadyExists = await _db.Categories
            .AnyAsync(c => c.Name.ToLower() == name.ToLower());

        if (alreadyExists)
        {
            return null;
        }

        var category = new Category { Name = name };
        _db.Categories.Add(category);
        await _db.SaveChangesAsync();
        return category;
    }
}
