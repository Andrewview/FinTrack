using FinTrack.Data;
using FinTrack.Models;

namespace FinTrack.Services;

public interface ITransferService
{
    Task<Transfer?> GetByIdAsync(int id);

    /// <summary>Зберігає переказ. Рахунки мають бути різними, суми — додатними, інакше буде <see cref="ArgumentException"/>.</summary>
    Task SaveAsync(Transfer transfer);

    Task DeleteAsync(int id);
}

public class TransferService(DatabaseService database) : ITransferService
{
    public async Task<Transfer?> GetByIdAsync(int id)
    {
        var db = await database.GetConnectionAsync();
        return await db.Table<Transfer>().FirstOrDefaultAsync(t => t.Id == id);
    }

    public async Task SaveAsync(Transfer transfer)
    {
        if (transfer.FromAccountId == transfer.ToAccountId)
            throw new ArgumentException("Source and destination accounts must differ.", nameof(transfer));
        if (transfer.AmountFrom <= 0 || transfer.AmountTo <= 0)
            throw new ArgumentException("Amounts must be positive.", nameof(transfer));

        var db = await database.GetConnectionAsync();
        if (transfer.Id == 0)
            await db.InsertAsync(transfer);
        else
            await db.UpdateAsync(transfer);
    }

    public async Task DeleteAsync(int id)
    {
        var db = await database.GetConnectionAsync();
        await db.DeleteAsync<Transfer>(id);
    }
}
