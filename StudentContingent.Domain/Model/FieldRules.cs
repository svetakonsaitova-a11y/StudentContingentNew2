using System.Text.RegularExpressions;

namespace StudentContingent.Domain.Model;

// Общие форматы для интерфейса и серверной проверки. Это правила учебного модуля,
// а не проверка подлинности документов или существования телефонного номера.
public static class FieldRules
{
    public const int PhoneLength = 11;
    public const int RecordBookLength = 7;
    public static string Digits(string? value) => new((value ?? "").Where(c => c is >= '0' and <= '9').ToArray());

    public static string FormatRecordBookInput(string? value)
    {
        var digits = Digits(value);
        // Не обрезаем уже сохранённое значение при первом отображении.
        return digits.Length > 2 ? digits[..2] + "-" + digits[2..] : digits;
    }

    public static string FormatProgramCodeInput(string? value)
    {
        var digits = Digits(value);
        return digits.Length > 4 ? digits[..2] + "." + digits[2..4] + "." + digits[4..]
            : digits.Length > 2 ? digits[..2] + "." + digits[2..] : digits;
    }

    public static string Phone(string? value, string label)
    {
        var text = EntityValidation.Text(value, label, 40);
        if (!Regex.IsMatch(text, @"\A\+?[0-9 ()\-\u00a0]+\z"))
            throw new InvalidOperationException($"Поле «{label}»: нужны 11 цифр, первая — 7 или 8.");
        var digits = Digits(text);
        if (digits.Length != PhoneLength || digits[0] is not ('7' or '8'))
            throw new InvalidOperationException($"Поле «{label}»: нужны 11 цифр, первая — 7 или 8. Например: 79001234567.");
        return digits;
    }

    public static string Name(string? value, string label, int max = 100, bool required = true)
    {
        var text = EntityValidation.Text(value, label, max, required);
        if (text.Length != 0 && !Regex.IsMatch(text, @"\A[\p{L}\p{M}]+(?:[ '\u2019\u02bc-][\p{L}\p{M}]+)*\z"))
            throw new InvalidOperationException($"Поле «{label}»: допустимы буквы, пробелы, дефисы и апострофы.");
        return text;
    }

    public static bool IsRussianPassport(string? type) => (type ?? "").Trim().ToLowerInvariant() is
        "паспорт" or "паспорт рф" or "паспорт гражданина рф" or "паспорт гражданина российской федерации";

    public static string PassportDigits(string? value, int length, string label)
    {
        var text = EntityValidation.Text(value, label, 30).Replace(" ", "");
        if (!Regex.IsMatch(text, @"\A[0-9]{" + length + @"}\z"))
            throw new InvalidOperationException($"Поле «{label}»: нужно ровно {length} цифр.");
        return text;
    }
}
