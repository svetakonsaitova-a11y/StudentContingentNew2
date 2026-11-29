using StudentContingent.Domain.Model;

namespace StudentContingent.API.Models;

// что присылает клиент для проведения события. статусы до/после считает модель
public class MovementRequest
{
    public Guid OrderId { get; set; }
    public MovementType EventType { get; set; }
    public DateTime EffectiveDate { get; set; }
    public Guid? ToGroupId { get; set; }
    public FundingBasis? NewFundingBasis { get; set; }
    public bool? NewIsTargeted { get; set; }
}

// одна строка приказа (событие для одного студента)
public class OrderMovementRequest
{
    public Guid StudentId { get; set; }
    public MovementType EventType { get; set; }
    public DateTime EffectiveDate { get; set; }
    public Guid? ToGroupId { get; set; }
    public FundingBasis? NewFundingBasis { get; set; }
    public bool? NewIsTargeted { get; set; }
}
