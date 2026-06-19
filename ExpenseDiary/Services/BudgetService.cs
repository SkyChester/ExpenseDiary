using ExpenseDiary.Data;
using ExpenseDiary.Models;
using Microsoft.EntityFrameworkCore;

namespace ExpenseDiary.Services;

public class BudgetService
{
    private readonly AppDbContext _db;

    public BudgetService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<decimal?> GetMonthlyLimitAsync()
    {
        var setting = await _db.BudgetSettings.FirstOrDefaultAsync();
        return setting?.MonthlyLimit;
    }

    public async Task SetMonthlyLimitAsync(decimal limit)
    {
        var setting = await _db.BudgetSettings.FirstOrDefaultAsync();

        if (setting is null)
        {
            _db.BudgetSettings.Add(new BudgetSetting { MonthlyLimit = limit });
        }
        else
        {
            setting.MonthlyLimit = limit;
        }

        await _db.SaveChangesAsync();
    }
}
