using System.Net.Mail;
using System.Text.RegularExpressions;

namespace StudentContingent.Domain.Model;

public static class EntityValidation
{
    public static string Text(string? value, string label, int max = 200, bool required = true)
    {
        var text = value?.Trim() ?? "";
        if (required && text.Length == 0)
            throw new InvalidOperationException($"Заполните поле «{label}».");
        if (text.Length > max)
            throw new InvalidOperationException($"Поле «{label}»: не более {max} символов.");
        if (text.Any(char.IsControl))
            throw new InvalidOperationException($"Поле «{label}» содержит недопустимые управляющие символы.");
        return text;
    }

    public static void ValidateStudent(Student student)
    {
        student.LastName = FieldRules.Name(student.LastName, "Фамилия");
        student.FirstName = FieldRules.Name(student.FirstName, "Имя");
        student.MiddleName = FieldRules.Name(student.MiddleName, "Отчество", required: false);
        student.RecordBookNumber = Text(student.RecordBookNumber, "Номер зачётной книжки", 20);
        if (!Regex.IsMatch(student.RecordBookNumber, @"\A[0-9]{2}-[0-9]{4}\z"))
            throw new InvalidOperationException("Номер зачётной книжки: 2 цифры, дефис и 4 цифры. Например: 26-0001.");
        student.Gender = Text(student.Gender, "Пол", 50).ToUpperInvariant();
        if (student.Gender is not ("М" or "Ж"))
            throw new InvalidOperationException("Выберите пол: М или Ж.");
        student.Citizenship = Text(student.Citizenship, "Гражданство", 100, false);
        if (student.Citizenship.Length != 0 && !Regex.IsMatch(student.Citizenship, @"\A[\p{L}\p{M} '\u2019\u02bc.,()\-]+\z"))
            throw new InvalidOperationException("Гражданство: укажите название страны буквами либо «Без гражданства».");
        if (student.BirthDate.Date < new DateTime(1900, 1, 1) || student.BirthDate.Date > DateTime.Today)
            throw new InvalidOperationException("Укажите корректную дату рождения.");
        if (!Enum.IsDefined(student.FundingBasis))
            throw new InvalidOperationException("Выберите бюджетную или договорную основу финансирования.");
        foreach (var contact in student.Contacts)
        {
            contact.Value = Text(contact.Value, "Контакт", contact.Type == ContactType.Email ? 254 : 500);
            if (!Enum.IsDefined(contact.Type)) throw new InvalidOperationException("Неизвестный тип контакта.");
            if (contact.Type == ContactType.Email
                && (!MailAddress.TryCreate(contact.Value, out var mail) || mail.Address != contact.Value))
                throw new InvalidOperationException("Некорректный адрес электронной почты.");
            if (contact.Type == ContactType.Phone)
                contact.Value = FieldRules.Phone(contact.Value, "Телефон");
        }
        if (student.Contacts.Where(c => c.IsPrimary).GroupBy(c => c.Type).Any(g => g.Count() > 1))
            throw new InvalidOperationException("Для каждого типа контактов можно указать только один основной контакт.");
        foreach (var document in student.IdentityDocuments)
        {
            DocumentRules.NormalizeAndValidate(document, student.BirthDate);
        }
        DocumentRules.ValidateNoDuplicates(student.IdentityDocuments);
        foreach (var education in student.PreviousEducations)
        {
            education.Level = Text(education.Level, "Уровень предыдущего образования", 100);
            education.Institution = Text(education.Institution, "Учебное заведение", 500);
            education.DocumentType = Text(education.DocumentType, "Вид документа об образовании", 100);
            education.DocumentNumber = Text(education.DocumentNumber, "Номер документа об образовании", 100);
            if (education.GraduationYear < Math.Max(1900, student.BirthDate.Year) || education.GraduationYear > DateTime.Today.Year)
                throw new InvalidOperationException("Укажите корректный год окончания учебного заведения.");
        }
        foreach (var representative in student.Representatives)
        {
            representative.FullName = FieldRules.Name(representative.FullName, "ФИО представителя", 300);
            representative.Relationship = Text(representative.Relationship, "Родство или полномочия", 100);
            representative.Phone = FieldRules.Phone(representative.Phone, "Телефон представителя");
        }
    }

    public static void ValidateReference(IEntity entity)
    {
        switch (entity)
        {
            case Department d:
                d.Name = Text(d.Name, "Название подразделения");
                d.ShortName = Text(d.ShortName, "Сокращение", 20);
                d.Type = Text(d.Type, "Тип подразделения", 50);
                if (d.Programs.Count != 0) throw new InvalidOperationException("Вложенные программы не принимаются.");
                break;
            case StudyProgram p:
                p.Code = Text(p.Code, "Код направления", 10);
                if (!Regex.IsMatch(p.Code, @"\A[0-9]{2}\.[0-9]{2}\.[0-9]{2}\z"))
                    throw new InvalidOperationException("Код направления: формат 09.03.01 (6 цифр и две точки).");
                p.Name = Text(p.Name, "Название программы");
                p.Profile = Text(p.Profile, "Профиль", 200, false);
                p.Level = Text(p.Level, "Уровень образования", 50);
                p.StudyForm = Text(p.StudyForm, "Форма обучения", 50);
                if (p.DepartmentId == Guid.Empty || !double.IsFinite(p.DurationYears) || p.DurationYears < 0.5 || p.DurationYears > 10
                    || p.DurationYears * 2 != Math.Truncate(p.DurationYears * 2)
                    || p.Groups.Count != 0 || p.Department != null)
                    throw new InvalidOperationException("Укажите подразделение и срок обучения от 0,5 до 10 лет с шагом 0,5; вложенные сущности не принимаются.");
                break;
            case BenefitCategory b:
                b.Name = Text(b.Name, "Название льготной категории");
                b.Description = Text(b.Description, "Описание льготной категории", 1000, false);
                if (b.Students.Count != 0) throw new InvalidOperationException("Вложенные студенты не принимаются.");
                break;
        }
    }

    public static void ValidateOrder(Order order)
    {
        order.Number = Text(order.Number, "Номер приказа", 50);
        order.OrderType = Text(order.OrderType, "Тип приказа", 100);
        order.OrderType = OrderRules.NormalizeType(order.OrderType);
        order.SignedBy = Text(order.SignedBy, "Подписавшее лицо");
        if (order.Date == default || order.Date.Date > DateTime.Today)
            throw new InvalidOperationException("Укажите дату приказа не позднее текущего дня.");
        order.Date = order.Date.Date;
    }
}
