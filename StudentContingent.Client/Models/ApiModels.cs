using StudentContingent.Domain.Model;

namespace StudentContingent.Client.Models;

// такие же классы, как в API (клиент не ссылается на проект API)
public class MovementRequest
{
    public Guid OrderId { get; set; }
    public MovementType EventType { get; set; }
    public DateTime EffectiveDate { get; set; }
    public Guid? ToGroupId { get; set; }
    public FundingBasis? NewFundingBasis { get; set; }
    public bool? NewIsTargeted { get; set; }
}

public class SummaryRow
{
    public int? Course { get; set; }
    public StudentStatus Status { get; set; }
    public FundingBasis FundingBasis { get; set; }
    public int Count { get; set; }
}

public class ProblemInfo
{
    public string? Title { get; set; }
    public string? Detail { get; set; }
}
