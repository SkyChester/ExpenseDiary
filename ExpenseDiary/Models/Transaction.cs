namespace ExpenseDiary.Models;

public class Transaction
{
    public int Id { get; set; }

    public decimal Amount { get; set; }

    public DateTime Date { get; set; }

    public TransactionType Type { get; set; }

    // для витрати йде коментар, а для доходу — джерело (зберігається в тому самому полі)
    public string? Comment { get; set; }

    public int? CategoryId { get; set; }

    public Category? Category { get; set; }
}
