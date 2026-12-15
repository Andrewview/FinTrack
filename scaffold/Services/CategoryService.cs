using FinTrack.Data;
using FinTrack.Models;

namespace FinTrack.Services;

public interface ICategoryService
{
    Task<List<Category>> GetAsync(TransactionType type);
    Task<Category?> GetByIdAsync(int id);
    Task SaveAsync(Category category);

    /// <summary>Видаляє категорію, якщо за нею немає операцій. Разом із нею видаляється її бюджет.</summary>
    Task<DeleteResult> TryDeleteAsync(int id);
}

public class CategoryService(DatabaseService database) : ICategoryService
{
    public async Task<List<Category>> GetAsync(TransactionType type)
    {
        var db = await database.GetConnectionAsync();
        var all = await db.Table<Category>().ToListAsync();
        return all.Where(c => c.Type == type).OrderBy(c => c.Name).ToList();
    }

    public async Task<Category?> GetByIdAsync(int id)
    {
        var db = await database.GetConnectionAsync();
        return await db.Table<Category>().FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task SaveAsync(Category category)
    {
        var db = await database.GetConnectionAsync();
        if (category.Id == 0)
            await db.InsertAsync(category);
        else
            await db.UpdateAsync(category);
    }

    public async Task<DeleteResult> TryDeleteAsync(int id)
    {
        var db = await database.GetConnectionAsync();

        var used = await db.Table<FinanceTransaction>().CountAsync(t => t.CategoryId == id);
        if (used > 0)
            return DeleteResult.InUse;

        await db.ExecuteAsync("DELETE FROM Budget WHERE CategoryId = ?", id);
        await db.DeleteAsync<Category>(id);
        return DeleteResult.Success;
    }
}
