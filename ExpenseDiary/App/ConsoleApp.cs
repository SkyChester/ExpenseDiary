using ExpenseDiary.Helpers;
using ExpenseDiary.Models;
using ExpenseDiary.Services;

namespace ExpenseDiary.App;

/// <summary>
/// Текстове меню застосунку. Координує сервіси та виводить дані в консоль.
/// </summary>
public class ConsoleApp
{
    private readonly CategoryService _categories;
    private readonly TransactionService _transactions;
    private readonly ReportService _reports;
    private readonly BudgetService _budget;

    public ConsoleApp(
        CategoryService categories,
        TransactionService transactions,
        ReportService reports,
        BudgetService budget)
    {
        _categories = categories;
        _transactions = transactions;
        _reports = reports;
        _budget = budget;
    }

    public async Task RunAsync()
    {
        await SeedDefaultCategoriesAsync();

        var running = true;
        while (running)
        {
            PrintMenu();
            var choice = ConsoleInput.ReadInt("Ваш вибір: ", 1, 8);

            try
            {
                switch (choice)
                {
                    case 1: await AddExpenseAsync(); break;
                    case 2: await AddIncomeAsync(); break;
                    case 3: await ViewOperationsAsync(); break;
                    case 4: await EditOrDeleteOperationAsync(); break;
                    case 5: await ManageCategoriesAsync(); break;
                    case 6: await ShowMonthlyReportAsync(); break;
                    case 7: await SetBudgetLimitAsync(); break;
                    case 8: running = false; break;
                }
            }
            catch (Exception ex)
            {
                // люба проблема не валить програму, а виводить проблему юзеру
                Console.WriteLine($"Сталася помилка: {ex.Message}");
            }

            if (running)
            {
                Console.WriteLine();
                Console.WriteLine("Натисніть Enter, щоб повернутися в меню...");
                Console.ReadLine();
            }
        }

        Console.WriteLine("До побачення!");
    }

    private static void PrintMenu()
    {
        Console.Clear();
        Console.WriteLine("========= Щоденник витрат =========");
        Console.WriteLine("1. Додати витрату");
        Console.WriteLine("2. Додати дохід");
        Console.WriteLine("3. Переглянути операції за місяць");
        Console.WriteLine("4. Редагувати / видалити операцію");
        Console.WriteLine("5. Категорії витрат");
        Console.WriteLine("6. Звіт за місяць");
        Console.WriteLine("7. Ліміт бюджету на місяць");
        Console.WriteLine("8. Вихід");
        Console.WriteLine("====================================");
    }

    private async Task SeedDefaultCategoriesAsync()
    {
        var existing = await _categories.GetAllAsync();
        if (existing.Count > 0)
        {
            return;
        }

        foreach (var name in new[] { "Їжа", "Транспорт", "Розваги" })
        {
            await _categories.CreateAsync(name);
        }
    }

    // додати витрату
    private async Task AddExpenseAsync()
    {
        Console.WriteLine("--- Нова витрата ---");

        var categories = await _categories.GetAllAsync();
        if (categories.Count == 0)
        {
            Console.WriteLine("Спочатку додайте хоча б одну категорію (пункт меню 5).");
            return;
        }

        PrintCategories(categories);
        var categoryId = ConsoleInput.ReadInt("Оберіть ID категорії: ");

        if (categories.All(c => c.Id != categoryId))
        {
            Console.WriteLine("Категорію з таким ID не знайдено.");
            return;
        }

        var amount = ConsoleInput.ReadPositiveDecimal("Сума витрати: ");
        var date = ConsoleInput.ReadDateOrDefault("Дата витрати", DateTime.Today);
        var comment = ConsoleInput.ReadOptionalString("Коментар (необов'язково): ");

        await _transactions.AddExpenseAsync(amount, date, categoryId, comment);
        Console.WriteLine("Витрату додано.");

        await WarnIfOverBudgetAsync(date.Year, date.Month);
    }

    // додати дохід
    private async Task AddIncomeAsync()
    {
        Console.WriteLine("--- Новий дохід ---");

        var amount = ConsoleInput.ReadPositiveDecimal("Сума доходу: ");
        var date = ConsoleInput.ReadDateOrDefault("Дата доходу", DateTime.Today);
        var source = ConsoleInput.ReadOptionalString("Джерело доходу (необов'язково): ");

        await _transactions.AddIncomeAsync(amount, date, source);
        Console.WriteLine("Дохід додано.");
    }

    // переглянути операції
    private async Task ViewOperationsAsync()
    {
        Console.WriteLine("--- Операції за місяць ---");
        var (year, month) = ReadYearMonth();

        var transactions = await _transactions.GetForMonthAsync(year, month);
        if (transactions.Count == 0)
        {
            Console.WriteLine("За цей місяць операцій не знайдено.");
            return;
        }

        PrintTransactionsTable(transactions);
    }

    // редагування чи видалення операцій
    private async Task EditOrDeleteOperationAsync()
    {
        Console.WriteLine("--- Редагування / видалення операції ---");
        var id = ConsoleInput.ReadInt("Введіть ID операції: ");

        var transaction = await _transactions.FindByIdAsync(id);
        if (transaction is null)
        {
            Console.WriteLine("Операцію з таким ID не знайдено.");
            return;
        }

        PrintTransactionDetails(transaction);

        Console.WriteLine("1 - Редагувати, 2 - Видалити, 3 - Скасувати");
        var action = ConsoleInput.ReadInt("Дія: ", 1, 3);

        switch (action)
        {
            case 1:
                await EditTransactionAsync(transaction);
                break;

            case 2:
                if (ConsoleInput.Confirm($"Видалити операцію #{transaction.Id}?"))
                {
                    await _transactions.DeleteAsync(transaction.Id);
                    Console.WriteLine("Операцію видалено.");
                }
                else
                {
                    Console.WriteLine("Видалення скасовано.");
                }
                break;

            case 3:
                Console.WriteLine("Скасовано.");
                break;
        }
    }

    private async Task EditTransactionAsync(Transaction transaction)
    {
        transaction.Amount = ConsoleInput.ReadPositiveDecimal(
            $"Нова сума (поточна {transaction.Amount:0.00}): ");
        transaction.Date = ConsoleInput.ReadDateOrDefault("Нова дата", transaction.Date);

        if (transaction.Type == TransactionType.Expense)
        {
            var categories = await _categories.GetAllAsync();
            PrintCategories(categories);
            var categoryId = ConsoleInput.ReadInt(
                $"Нова категорія (поточна ID {transaction.CategoryId}): ");

            if (categories.Any(c => c.Id == categoryId))
            {
                transaction.CategoryId = categoryId;
            }
            else
            {
                Console.WriteLine("Невідома категорія, залишено попередню.");
            }

            transaction.Comment = ConsoleInput.ReadOptionalString(
                $"Новий коментар (поточний: {transaction.Comment ?? "-"}): ");
        }
        else
        {
            transaction.Comment = ConsoleInput.ReadOptionalString(
                $"Нове джерело (поточне: {transaction.Comment ?? "-"}): ");
        }

        await _transactions.SaveChangesAsync();
        Console.WriteLine("Зміни збережено.");
    }

    // категорії
    private async Task ManageCategoriesAsync()
    {
        Console.WriteLine("1 - Список категорій, 2 - Додати категорію");
        var action = ConsoleInput.ReadInt("Дія: ", 1, 2);

        switch (action)
        {
            case 1:
                PrintCategories(await _categories.GetAllAsync());
                break;

            case 2:
                var name = ConsoleInput.ReadNonEmptyString("Назва нової категорії: ");
                var created = await _categories.CreateAsync(name);
                Console.WriteLine(created is null
                    ? "Категорія з такою назвою вже існує."
                    : $"Категорію '{created.Name}' додано (ID {created.Id}).");
                break;
        }
    }

    // звіт за місяць
    private async Task ShowMonthlyReportAsync()
    {
        Console.WriteLine("--- Звіт за місяць ---");
        var (year, month) = ReadYearMonth();

        var report = await _reports.BuildMonthlyReportAsync(year, month);

        Console.WriteLine();
        Console.WriteLine($"Звіт за {month:00}.{year}:");
        Console.WriteLine($"Доходи:   {report.TotalIncome,12:0.00}");
        Console.WriteLine($"Витрати:  {report.TotalExpense,12:0.00}");
        Console.WriteLine($"Баланс:   {report.Balance,12:0.00}");

        if (report.ExpensesByCategory.Count > 0)
        {
            Console.WriteLine();
            Console.WriteLine("Витрати за категоріями:");

            var maxTotal = report.ExpensesByCategory.Max(c => c.Total);

            foreach (var category in report.ExpensesByCategory)
            {
                // псевдографіка, довжина смужки з # пропорційна сумі витрат
                var barLength = maxTotal == 0
                    ? 0
                    : (int)Math.Round((double)(category.Total / maxTotal) * 30);

                var bar = new string('#', Math.Max(barLength, 1));
                Console.WriteLine($"{category.CategoryName,-15} {category.Total,10:0.00}  {bar}");
            }
        }

        await WarnIfOverBudgetAsync(year, month, report.TotalExpense);
    }

    // ліміт бюджету на місяць
    private async Task SetBudgetLimitAsync()
    {
        var current = await _budget.GetMonthlyLimitAsync();
        Console.WriteLine(current is null
            ? "Ліміт ще не встановлено."
            : $"Поточний ліміт: {current:0.00}");

        var limit = ConsoleInput.ReadPositiveDecimal("Новий ліміт на місяць: ");
        await _budget.SetMonthlyLimitAsync(limit);
        Console.WriteLine("Ліміт оновлено.");
    }

    private async Task WarnIfOverBudgetAsync(int year, int month, decimal? knownExpenseTotal = null)
    {
        var limit = await _budget.GetMonthlyLimitAsync();
        if (limit is null)
        {
            return;
        }

        var totalExpense = knownExpenseTotal
            ?? (await _reports.BuildMonthlyReportAsync(year, month)).TotalExpense;

        if (totalExpense > limit)
        {
            Console.WriteLine();
            Console.WriteLine(
                $"УВАГА: витрати за {month:00}.{year} ({totalExpense:0.00}) перевищили ліміт ({limit:0.00})!");
        }
    }

    // допоміжні методи виводу 
    private static (int Year, int Month) ReadYearMonth()
    {
        var year = ConsoleInput.ReadInt($"Рік (наприклад {DateTime.Today.Year}): ", 2000, 2100);
        var month = ConsoleInput.ReadInt("Місяць (1-12): ", 1, 12);
        return (year, month);
    }

    private static void PrintCategories(List<Category> categories)
    {
        Console.WriteLine("ID  Назва");
        foreach (var c in categories)
        {
            Console.WriteLine($"{c.Id,-3} {c.Name}");
        }
    }

    private static void PrintTransactionsTable(List<Transaction> transactions)
    {
        Console.WriteLine(
            $"{"ID",-4}{"Дата",-12}{"Тип",-10}{"Сума",10}  {"Категорія/Джерело",-20}Коментар");

        foreach (var t in transactions)
        {
            var type = t.Type == TransactionType.Income ? "Дохід" : "Витрата";
            
            var categoryOrSource = t.Type == TransactionType.Income
                ? (t.Comment ?? "-")
                : (t.Category?.Name ?? "-");
            
            var comment = t.Type == TransactionType.Expense ? (t.Comment ?? "") : "";

            Console.WriteLine(
                $"{t.Id,-4}{t.Date,-12:dd.MM.yyyy}{type,-10}{t.Amount,10:0.00}  {categoryOrSource,-20}{comment}");
        }
    }

    private static void PrintTransactionDetails(Transaction t)
    {
        Console.WriteLine($"ID: {t.Id}");
        Console.WriteLine($"Дата: {t.Date:dd.MM.yyyy}");
        Console.WriteLine($"Тип: {(t.Type == TransactionType.Income ? "Дохід" : "Витрата")}");
        Console.WriteLine($"Сума: {t.Amount:0.00}");

        if (t.Type == TransactionType.Expense)
        {
            Console.WriteLine($"Категорія: {t.Category?.Name ?? "-"} (ID {t.CategoryId})");
        }

        Console.WriteLine($"Коментар/джерело: {t.Comment ?? "-"}");
    }
}
