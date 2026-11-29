namespace StudentContingent.Domain.Model;

// общий интерфейс для всех сущностей: у каждой есть Id
public interface IEntity
{
    Guid Id { get; set; }
}
