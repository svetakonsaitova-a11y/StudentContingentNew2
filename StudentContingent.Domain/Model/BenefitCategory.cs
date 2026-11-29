namespace StudentContingent.Domain.Model;

// льготная категория, со студентами связь многие ко многим
public class BenefitCategory : IEntity
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public List<Student> Students { get; set; } = new List<Student>();
}
