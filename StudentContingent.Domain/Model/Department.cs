namespace StudentContingent.Domain.Model;

// подразделение (институт или факультет)
public class Department : IEntity
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ShortName { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;

    // программы подразделения
    public List<StudyProgram> Programs { get; set; } = new List<StudyProgram>();
}
