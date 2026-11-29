namespace StudentContingent.Domain.Model;

// образовательная программа (направление подготовки)
public class StudyProgram : IEntity
{
    public Guid Id { get; set; }
    // код по ОКСО, например 09.03.01
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Profile { get; set; } = string.Empty;
    public string Level { get; set; } = string.Empty;
    public string StudyForm { get; set; } = string.Empty;
    public double DurationYears { get; set; }

    // к какому подразделению относится
    public Guid DepartmentId { get; set; }
    public Department Department { get; set; } = null!;

    public List<StudyGroup> Groups { get; set; } = new List<StudyGroup>();
}
