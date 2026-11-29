using StudentContingent.Domain.Model;

namespace StudentContingent.Infrastructure.Repository;

// условия поиска, пустые поля не учитываются
public class StudentFilter
{
    public string? LastName { get; set; }
    public string? RecordBookNumber { get; set; }
    public Guid? StudyGroupId { get; set; }
    public Guid? StudyProgramId { get; set; }
    public int? Course { get; set; }
    public StudentStatus? Status { get; set; }
    public FundingBasis? FundingBasis { get; set; }
}

// строка сводки по контингенту
public class ContingentSummaryRow
{
    public int? Course { get; set; }
    public StudentStatus Status { get; set; }
    public FundingBasis FundingBasis { get; set; }
    public int Count { get; set; }
}
