namespace StudentContingent.Domain.Model;

// контакт студента: телефон, почта или адрес
public class ContactInfo : IEntity
{
    public Guid Id { get; set; }
    public ContactType Type { get; set; }
    public string Value { get; set; } = string.Empty;
    public bool IsPrimary { get; set; }

    // чей это контакт
    public Guid StudentId { get; set; }
    public Student Student { get; set; } = null!;
}
