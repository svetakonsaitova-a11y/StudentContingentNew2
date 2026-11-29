using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using StudentContingent.Domain.Model;

namespace StudentContingent.API.Models;

public interface IEntityRequest<T>
{
    Guid Id { get; set; }
    T ToEntity();
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public class StudentWriteRequest : IEntityRequest<Student>
{
    public Guid Id { get; set; }
    [Required] public string LastName { get; set; } = "";
    [Required] public string FirstName { get; set; } = "";
    public string MiddleName { get; set; } = "";
    public DateTime BirthDate { get; set; }
    public string Gender { get; set; } = "";
    public string Citizenship { get; set; } = "";
    [Required] public string RecordBookNumber { get; set; } = "";
    public FundingBasis FundingBasis { get; set; }
    public bool IsTargeted { get; set; }
    [Required] public List<ContactWriteRequest> Contacts { get; set; } = new();
    [Required] public List<DocumentWriteRequest> IdentityDocuments { get; set; } = new();
    [Required] public List<EducationWriteRequest> PreviousEducations { get; set; } = new();
    [Required] public List<RepresentativeWriteRequest> Representatives { get; set; } = new();
    [Required] public List<Guid> BenefitIds { get; set; } = new();
    public Student ToEntity() => new()
    {
        Id = Id, LastName = LastName, FirstName = FirstName, MiddleName = MiddleName,
        BirthDate = BirthDate, Gender = Gender, Citizenship = Citizenship,
        RecordBookNumber = RecordBookNumber, FundingBasis = FundingBasis, IsTargeted = IsTargeted,
        Contacts = Contacts.Select(c => c?.ToEntity() ?? throw new InvalidOperationException("Пустой элемент контактов.")).ToList(),
        IdentityDocuments = IdentityDocuments.Select(d => d?.ToEntity() ?? throw new InvalidOperationException("Пустой элемент документов.")).ToList(),
        PreviousEducations = PreviousEducations.Select(e => e?.ToEntity() ?? throw new InvalidOperationException("Пустой элемент образования.")).ToList(),
        Representatives = Representatives.Select(r => r?.ToEntity() ?? throw new InvalidOperationException("Пустой элемент представителей.")).ToList(),
        Benefits = BenefitIds.Distinct().Select(id => new BenefitCategory { Id = id }).ToList()
    };
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public class ContactWriteRequest
{
    public Guid Id { get; set; }
    public ContactType Type { get; set; }
    [Required] public string Value { get; set; } = "";
    public bool IsPrimary { get; set; }
    public ContactInfo ToEntity() => new() { Id = Id, Type = Type, Value = Value, IsPrimary = IsPrimary };
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public class DocumentWriteRequest
{
    public Guid Id { get; set; }
    [Required] public string DocumentType { get; set; } = "";
    public string Series { get; set; } = "";
    [Required] public string Number { get; set; } = "";
    public DateTime IssueDate { get; set; }
    [Required] public string IssuedBy { get; set; } = "";
    public IdentityDocument ToEntity() => new() { Id = Id, DocumentType = DocumentType, Series = Series, Number = Number, IssueDate = IssueDate, IssuedBy = IssuedBy };
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public class EducationWriteRequest
{
    public Guid Id { get; set; }
    [Required] public string Level { get; set; } = "";
    [Required] public string Institution { get; set; } = "";
    public int GraduationYear { get; set; }
    [Required] public string DocumentType { get; set; } = "";
    [Required] public string DocumentNumber { get; set; } = "";
    public PreviousEducation ToEntity() => new() { Id = Id, Level = Level, Institution = Institution, GraduationYear = GraduationYear, DocumentType = DocumentType, DocumentNumber = DocumentNumber };
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public class RepresentativeWriteRequest
{
    public Guid Id { get; set; }
    [Required] public string FullName { get; set; } = "";
    [Required] public string Relationship { get; set; } = "";
    [Required] public string Phone { get; set; } = "";
    public Representative ToEntity() => new() { Id = Id, FullName = FullName, Relationship = Relationship, Phone = Phone };
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public class GroupWriteRequest : IEntityRequest<StudyGroup>
{
    public Guid Id { get; set; }
    [Required] public string Number { get; set; } = "";
    public int Course { get; set; }
    public int EnrollmentYear { get; set; }
    public Guid StudyProgramId { get; set; }
    public Guid? CuratorUserId { get; set; }
    public StudyGroup ToEntity() => new() { Id = Id, Number = Number, Course = Course, EnrollmentYear = EnrollmentYear, StudyProgramId = StudyProgramId, CuratorUserId = CuratorUserId };
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public class OrderWriteRequest : IEntityRequest<Order>
{
    public Guid Id { get; set; }
    [Required] public string Number { get; set; } = "";
    public DateTime Date { get; set; }
    [Required] public string OrderType { get; set; } = "";
    [Required] public string SignedBy { get; set; } = "";
    public Order ToEntity() => new() { Id = Id, Number = Number, Date = Date, OrderType = OrderType, SignedBy = SignedBy };
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public class DepartmentWriteRequest : IEntityRequest<Department>
{
    public Guid Id { get; set; }
    [Required] public string Name { get; set; } = "";
    [Required] public string ShortName { get; set; } = "";
    [Required] public string Type { get; set; } = "";
    public Department ToEntity() => new() { Id = Id, Name = Name, ShortName = ShortName, Type = Type };
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public class ProgramWriteRequest : IEntityRequest<StudyProgram>
{
    public Guid Id { get; set; }
    [Required] public string Code { get; set; } = "";
    [Required] public string Name { get; set; } = "";
    public string Profile { get; set; } = "";
    [Required] public string Level { get; set; } = "";
    [Required] public string StudyForm { get; set; } = "";
    public double DurationYears { get; set; }
    public Guid DepartmentId { get; set; }
    public StudyProgram ToEntity() => new() { Id = Id, Code = Code, Name = Name, Profile = Profile, Level = Level, StudyForm = StudyForm, DurationYears = DurationYears, DepartmentId = DepartmentId };
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public class BenefitWriteRequest : IEntityRequest<BenefitCategory>
{
    public Guid Id { get; set; }
    [Required] public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public BenefitCategory ToEntity() => new() { Id = Id, Name = Name, Description = Description };
}
