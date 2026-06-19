using ExpenseDiary.Data;
using ExpenseDiary.Models;
using Microsoft.EntityFrameworkCore;

namespace ExpenseDiary.Services;

public class TransactionService
{
    private readonly AppDbContext _db;

    public TransactionService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Transaction> AddExpenseAsync(decimal amount, DateTime date, int categoryId, string? comment)
    {
        var transaction = new Transaction
        {
            Amount = amount,
            Date = date.Date,
            Type = TransactionType.Expense,
            CategoryId = categoryId,
            Comment = comment
        };

        _db.Transactions.Add(transaction);
        await _db.SaveChangesAsync();
        return transaction;
    }

    public async Task<Transaction> AddIncomeAsync(decimal amount, DateTime date, string? source)
    {
        var transaction = new Transaction
        {
            Amount = amount,
            Date = date.Date,
            Type = TransactionType.Income,
            CategoryId = null,
            Comment = source
        };

        _db.Transactions.Add(transaction);
        await _db.SaveChangesAsync();
        return transaction;
    }

    public async Task<List<Transaction>> GetForMonthAsync(int year, int month)
    {
        var from = new DateTime(year, month, 1);
        var to = from.AddMonths(1);

        return await _db.Transactions
            .Include(t => t.Category)
            .Where(t => t.Date >= from && t.Date < to)
            .OrderBy(t => t.Date)
            .ToListAsync();
    }

    public async Task<Transaction?> FindByIdAsync(int id)
    {
        return await _db.Transactions
            .Include(t => t.Category)
            .FirstOrDefaultAsync(t => t.Id == id);
    }

    public async Task SaveChangesAsync()
    {
        await _db.SaveChangesAsync();
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var transaction = await _db.Transactions.FindAsync(id);
        if (transaction is null)
        {
            return false;
        }

        _db.Transactions.Remove(transaction);
        await _db.SaveChangesAsync();
        return true;
    }
}
