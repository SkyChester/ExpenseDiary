using ExpenseDiary.Models;
using Microsoft.EntityFrameworkCore;

namespace ExpenseDiary.Data;

public class AppDbContext : DbContext
{
    private const string DbFileName = "expenses.db";

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<BudgetSetting> BudgetSettings => Set<BudgetSetting>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            optionsBuilder.UseSqlite($"Data Source={DbFileName}");
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Category>(entity =>
        {
            entity.Property(c => c.Name)
                .IsRequired()
                .HasMaxLength(100);

            // не дасть створити дві категорії з однаковими назвами
            entity.HasIndex(c => c.Name).IsUnique();
        });

        modelBuilder.Entity<Transaction>(entity =>
        {
            entity.Property(t => t.Amount)
                .HasColumnType("decimal(18,2)")
                .IsRequired();

            entity.Property(t => t.Date)
                .IsRequired();
            
            entity.Property(t => t.Type)
                .HasConversion<string>()
                .IsRequired();

            entity.HasOne(t => t.Category)
                .WithMany(c => c.Transactions)
                .HasForeignKey(t => t.CategoryId)
                .OnDelete(DeleteBehavior.SetNull); // видалення категорії не видаляє операції

            // захист на рівні БД, сума завжди більше 0
            entity.ToTable(t => t.HasCheckConstraint("CK_Transaction_Amount_Positive", "Amount > 0"));
        });

        modelBuilder.Entity<BudgetSetting>(entity =>
        {
            entity.Property(b => b.MonthlyLimit)
                .HasColumnType("decimal(18,2)");
        });
    }
}
