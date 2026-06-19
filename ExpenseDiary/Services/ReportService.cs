using ExpenseDiary.Data;
using ExpenseDiary.Models;
using Microsoft.EntityFrameworkCore;

namespace ExpenseDiary.Services;

public record CategoryTotal(string CategoryName, decimal Total);

public record MonthlyReport(
    int Year,
    int Month,
    decimal TotalIncome,
    decimal TotalExpense,
    List<CategoryTotal> ExpensesByCategory)
{
    public decimal Balance => TotalIncome - TotalExpense;
}

public class ReportService
{
    private readonly AppDbContext _db;

    public ReportService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<MonthlyReport> BuildMonthlyReportAsync(int year, int month)
    {
        var from = new DateTime(year, month, 1);
        var to = from.AddMonths(1);
        
        var allTransactions = await _db.Transactions
            .Include(t => t.Category)
            .Where(t => t.Date >= from && t.Date < to)
            .ToListAsync();

        // примітка з ІІшки: EF Core 10 не може перекласти GroupBy по навігаційній властивості в SQL,
        // тому спочатку отримуємо дані (ToListAsync), а потім групуємо на стороні C#.
        var totalIncome = allTransactions
            .Where(t => t.Type == TransactionType.Income)
            .Sum(t => t.Amount);

        var totalExpense = allTransactions
            .Where(t => t.Type == TransactionType.Expense)
            .Sum(t => t.Amount);

        var byCategory = allTransactions
            .Where(t => t.Type == TransactionType.Expense && t.Category != null)
            .GroupBy(t => t.Category!.Name)
            .Select(g => new CategoryTotal(g.Key, g.Sum(t => t.Amount)))
            .OrderByDescending(c => c.Total)
            .ToList();

        return new MonthlyReport(year, month, totalIncome, totalExpense, byCategory);
    }
}