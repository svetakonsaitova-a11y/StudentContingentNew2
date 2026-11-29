namespace StudentContingent.Domain.Model;

// событие движения контингента (зачисление, перевод, отчисление и т.д.)
// история только пополняется, события не редактируем и не удаляем
public class MovementEvent : IEntity
{
    public Guid Id { get; set; }
    public MovementType EventType { get; set; }
    public DateTime EffectiveDate { get; set; }
    public int SequenceNumber { get; set; }
    public FundingBasis? PreviousFundingBasis { get; set; }
    public FundingBasis? NewFundingBasis { get; set; }
    public bool? PreviousIsTargeted { get; set; }
    public bool? NewIsTargeted { get; set; }
    // статус до и после события
    public StudentStatus PreviousStatus { get; set; }
    public StudentStatus NewStatus { get; set; }

    public Guid StudentId { get; set; }
    public Student Student { get; set; } = null!;

    // приказ-основание
    public Guid OrderId { get; set; }
    public Order Order { get; set; } = null!;

    // из какой группы и в какую (может не быть)
    public Guid? FromGroupId { get; set; }
    public StudyGroup? FromGroup { get; set; }

    public Guid? ToGroupId { get; set; }
    public StudyGroup? ToGroup { get; set; }
}
