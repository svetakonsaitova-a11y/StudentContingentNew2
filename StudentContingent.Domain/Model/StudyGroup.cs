namespace StudentContingent.Domain.Model;

// академическая группа
public class StudyGroup : IEntity
{
    public Guid Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public int Course { get; set; }
    public int EnrollmentYear { get; set; }

    // программа группы
    public Guid StudyProgramId { get; set; }
    public StudyProgram StudyProgram { get; set; } = null!;

    // куратор группы, может не быть
    public Guid? CuratorUserId { get; set; }

    // студенты, которые сейчас в группе
    public List<Student> Students { get; set; } = new List<Student>();
}
