using StudentContingent.Domain.Model;

namespace StudentContingent.Client.Services;

// русские подписи для enum и CSS-класс для плашки статуса
public static class Labels
{
    public static string Of(StudentStatus status) => status switch
    {
        StudentStatus.NotEnrolled => "Не зачислен",
        StudentStatus.Studying => "Обучается",
        StudentStatus.AcademicLeave => "Академический отпуск",
        StudentStatus.Expelled => "Отчислен",
        StudentStatus.Graduated => "Выпускник",
        _ => status.ToString()
    };

    public static string Of(MovementType type) => type switch
    {
        MovementType.Enrollment => "Зачисление",
        MovementType.CourseTransfer => "Перевод на следующий курс",
        MovementType.GroupTransfer => "Перевод в другую группу",
        MovementType.AcademicLeave => "Академический отпуск",
        MovementType.ReturnFromLeave => "Выход из академического отпуска",
        MovementType.Expulsion => "Отчисление",
        MovementType.Reinstatement => "Восстановление",
        MovementType.Graduation => "Выпуск",
        MovementType.FundingChange => "Изменение финансирования",
        _ => type.ToString()
    };

    public static string Of(FundingBasis basis) => basis switch
    {
        FundingBasis.Budget => "Бюджет",
        FundingBasis.Contract => "Договор",
        
        _ => basis.ToString()
    };

    public static string Of(ContactType type) => type switch
    {
        ContactType.Phone => "Телефон",
        ContactType.Email => "E-mail",
        ContactType.Address => "Адрес",
        _ => type.ToString()
    };

    public static string Of(FundingBasis? basis) => basis.HasValue ? Of(basis.Value) : "неизвестно";
    public static string YesNo(bool? value) => value.HasValue ? (value.Value ? "да" : "нет") : "неизвестно";

    public static string Css(StudentStatus status) => "badge badge-" + status.ToString().ToLowerInvariant();

    // текст ошибки, если API не запущен
    public static string Error(Exception ex) => ex is ApiException or InvalidOperationException
        ? ex.Message
        : "Не удалось связаться с API. Проверьте, что проект StudentContingent.API запущен. (" + ex.Message + ")";
}
