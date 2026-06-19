using ExpenseDiary.App;
using ExpenseDiary.Data;
using ExpenseDiary.Services;
using Microsoft.EntityFrameworkCore;

// дозволяє коректно відображати кирилицю в консолі
Console.OutputEncoding = System.Text.Encoding.UTF8;

using var db = new AppDbContext();

// застосовує всі ще не застосовані міграції та створює БД, якщо її ще немає
db.Database.Migrate();

var categoryService = new CategoryService(db);
var transactionService = new TransactionService(db);
var reportService = new ReportService(db);
var budgetService = new BudgetService(db);

var app = new ConsoleApp(categoryService, transactionService, reportService, budgetService);
await app.RunAsync();
