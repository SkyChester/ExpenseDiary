using System.Globalization;

namespace ExpenseDiary.Helpers;

public static class ConsoleInput
{
    public static int ReadInt(string prompt, int? min = null, int? max = null)
    {
        while (true)
        {
            Console.Write(prompt);
            var input = Console.ReadLine();

            if (int.TryParse(input, out var value)
                && (min is null || value >= min)
                && (max is null || value <= max))
            {
                return value;
            }

            Console.WriteLine("Некоректне число. Спробуйте ще раз.");
        }
    }

    public static decimal ReadPositiveDecimal(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            var input = Console.ReadLine();

            if (decimal.TryParse(input, NumberStyles.Number, CultureInfo.InvariantCulture, out var value)
                && value > 0)
            {
                return value;
            }

            Console.WriteLine("Сума має бути додатним числом, більшим за 0. Спробуйте ще раз.");
        }
    }

    public static DateTime ReadDateOrDefault(string prompt, DateTime defaultValue)
    {
        while (true)
        {
            Console.Write($"{prompt} (дд.мм.рррр, Enter = {defaultValue:dd.MM.yyyy}): ");
            var input = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(input))
            {
                return defaultValue;
            }

            if (DateTime.TryParseExact(input, "dd.MM.yyyy", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var date))
            {
                return date;
            }

            Console.WriteLine("Некоректний формат дати. Спробуйте ще раз.");
        }
    }

    public static string ReadNonEmptyString(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            var input = Console.ReadLine();

            if (!string.IsNullOrWhiteSpace(input))
            {
                return input.Trim();
            }

            Console.WriteLine("Поле не може бути порожнім.");
        }
    }

    public static string? ReadOptionalString(string prompt)
    {
        Console.Write(prompt);
        var input = Console.ReadLine();
        return string.IsNullOrWhiteSpace(input) ? null : input.Trim();
    }

    public static bool Confirm(string prompt)
    {
        while (true)
        {
            Console.Write($"{prompt} (т/н): ");
            var input = Console.ReadLine()?.Trim().ToLower();

            if (input is "т" or "так" or "y" or "yes")
            {
                return true;
            }

            if (input is "н" or "ні" or "n" or "no")
            {
                return false;
            }

            Console.WriteLine("Будь ласка, введіть 'т' (так) або 'н' (ні).");
        }
    }
}
