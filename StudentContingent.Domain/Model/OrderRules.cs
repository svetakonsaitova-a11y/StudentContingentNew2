using System.Text.RegularExpressions;

namespace StudentContingent.Domain.Model;

//совместимость приказов и событий
public static class OrderRules
{
    private sealed record Rule(string Type, MovementType[] Events, string[] Aliases);
    private static readonly Rule[] Rules =
    {
        new("О зачислении", [MovementType.Enrollment], ["Зачисление"]),
        new("О переводе на следующий курс", [MovementType.CourseTransfer], ["Перевод на следующий курс", "О переводе на следующий курс обучения"]),
        new("О переводе в другую группу", [MovementType.GroupTransfer], ["Перевод в другую группу", "О переводе между группами", "О переводе в другую академическую группу"]),
        new("О переводе", [MovementType.CourseTransfer, MovementType.GroupTransfer], []),
        new("О предоставлении академического отпуска", [MovementType.AcademicLeave], ["Академический отпуск", "Об академическом отпуске"]),
        new("О выходе из академического отпуска", [MovementType.ReturnFromLeave], ["Выход из академического отпуска"]),
        new("Об отчислении", [MovementType.Expulsion], ["Отчисление"]),
        new("О восстановлении", [MovementType.Reinstatement], ["Восстановление"]),
        new("О выпуске", [MovementType.Graduation], ["Выпуск", "Об окончании обучения"]),
        new("Об изменении условий финансирования", [MovementType.FundingChange], ["Об изменении финансирования", "Об изменении основы обучения", "О смене основы обучения"])
    };

    public static IReadOnlyList<string> Types { get; } = Array.AsReadOnly(Rules.Select(r => r.Type).ToArray());
    private static string Key(string? value) => Regex.Replace((value ?? "").Trim().TrimEnd('.'), @"\s+", " ").ToLowerInvariant().Replace('ё', 'е');
    private static Rule? Find(string? value)
    {
        var key = Key(value);
        return Rules.FirstOrDefault(r => Key(r.Type) == key || r.Aliases.Any(a => Key(a) == key));
    }

    public static string? KnownType(string? value) => Find(value)?.Type;
    public static bool CanApply(string? orderType, MovementType movement) => Find(orderType)?.Events.Contains(movement) == true;
    public static IReadOnlyList<MovementType> EventsFor(string? orderType) => Array.AsReadOnly(Find(orderType)?.Events ?? []);
    public static string TypeFor(MovementType movement) => Rules.FirstOrDefault(r => r.Events.Contains(movement))?.Type
        ?? throw new InvalidOperationException("Неизвестный тип события движения.");

    public static string NormalizeType(string? value) => KnownType(value)
        ?? throw new InvalidOperationException("Выберите тип приказа из списка. Назначение произвольного или старого названия нельзя определить автоматически.");

    public static void ValidateMovement(Order order, MovementType movement)
    {
        if (!CanApply(order.OrderType, movement))
            throw new InvalidOperationException($"Приказ № {order.Number} «{order.OrderType}» не подходит для этого события. Нужен приказ «{TypeFor(movement)}».");
    }
}
