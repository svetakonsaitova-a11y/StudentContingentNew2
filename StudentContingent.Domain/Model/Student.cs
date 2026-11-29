namespace StudentContingent.Domain.Model;

// студент - главный класс модели
// статус и группа меняются только через apply(по приказу)
public class Student : IEntity
{
    public Guid Id { get; set; }
    public string LastName { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string MiddleName { get; set; } = string.Empty;
    public DateTime BirthDate { get; set; }
    public string Gender { get; set; } = string.Empty;
    public string Citizenship { get; set; } = string.Empty;
    // номер зачётки, должен быть уникальным
    public string RecordBookNumber { get; set; } = string.Empty;
    // новая карточка всегда "не зачислен"
    public StudentStatus Status { get; set; } = StudentStatus.NotEnrolled;
    public FundingBasis FundingBasis { get; set; } = FundingBasis.Budget;
    public bool IsTargeted { get; set; }
    public DateTime? LastMovementDate { get; private set; }
    public int MovementSequence { get; private set; }

    // текущая группа (пусто, если студент не учится)
    public Guid? StudyGroupId { get; set; }
    public StudyGroup? StudyGroup { get; set; }

    // сведения о студенте
    public List<ContactInfo> Contacts { get; set; } = new List<ContactInfo>();
    public List<IdentityDocument> IdentityDocuments { get; set; } = new List<IdentityDocument>();
    public List<PreviousEducation> PreviousEducations { get; set; } = new List<PreviousEducation>();
    public List<Representative> Representatives { get; set; } = new List<Representative>();
    public List<BenefitCategory> Benefits { get; set; } = new List<BenefitCategory>();
    public List<MovementEvent> MovementEvents { get; set; } = new List<MovementEvent>();

    // ФИО одной строкой, в базу не сохраняется
    public string FullName => string.IsNullOrWhiteSpace(MiddleName)
        ? $"{LastName} {FirstName}"
        : $"{LastName} {FirstName} {MiddleName}";

    public int ContactCount => Contacts.Count;

    // как AddPhone / RemoveAt / PhoneCount в примере с Person
    public void AddContact(ContactInfo contact)
    {
        Contacts.Add(contact);
    }

    public void RemoveContactAt(int index)
    {
        Contacts.RemoveAt(index);
    }

    // можно ли провести событие при текущем статусе
    public bool CanApply(MovementType type) => GetTargetStatus(Status, type) != null;

    // таблица допустимых переходов статуса
    // возвращает новый статус или null, если переход запрещён
    public static StudentStatus? GetTargetStatus(StudentStatus current, MovementType type) => (current, type) switch
    {
        (StudentStatus.NotEnrolled, MovementType.Enrollment) => StudentStatus.Studying,
        (StudentStatus.Studying, MovementType.CourseTransfer) => StudentStatus.Studying,
        (StudentStatus.Studying, MovementType.GroupTransfer) => StudentStatus.Studying,
        (StudentStatus.Studying, MovementType.AcademicLeave) => StudentStatus.AcademicLeave,
        (StudentStatus.AcademicLeave, MovementType.ReturnFromLeave) => StudentStatus.Studying,
        (StudentStatus.Studying, MovementType.Expulsion) => StudentStatus.Expelled,
        (StudentStatus.AcademicLeave, MovementType.Expulsion) => StudentStatus.Expelled,
        (StudentStatus.Expelled, MovementType.Reinstatement) => StudentStatus.Studying,
        (StudentStatus.Studying, MovementType.Graduation) => StudentStatus.Graduated,
        (StudentStatus.Studying, MovementType.FundingChange) => StudentStatus.Studying,
        (StudentStatus.AcademicLeave, MovementType.FundingChange) => StudentStatus.AcademicLeave,
        // всё остальное запрещено
        _ => null
    };

    // для каких событий нужно указать новую группу
    public static bool RequiresTargetGroup(MovementType type) =>
        type is MovementType.Enrollment
            or MovementType.CourseTransfer
            or MovementType.GroupTransfer
            or MovementType.ReturnFromLeave
            or MovementType.Reinstatement;

    // проведение события: проверка, запись в историю, смена статуса и группы
    public void Apply(MovementEvent movement, StudyGroup? targetGroup = null, DateTime? today = null)
    {
        ArgumentNullException.ThrowIfNull(movement);
        var effectiveDate = movement.EffectiveDate.Date;
        if (effectiveDate == DateTime.MinValue.Date || effectiveDate > (today ?? DateTime.Today).Date)
            throw new InvalidOperationException("Укажите дату события не позднее текущего дня.");
        if (effectiveDate < BirthDate.Date)
            throw new InvalidOperationException("Дата события не может предшествовать дате рождения студента.");
        if (LastMovementDate.HasValue && effectiveDate < LastMovementDate.Value.Date)
            throw new InvalidOperationException("Дата события не может предшествовать последнему проведённому событию.");

        // если переход недопустим - исключение, студент не меняется
        var target = GetTargetStatus(Status, movement.EventType)
            ?? throw new InvalidOperationException(
                $"Событие {movement.EventType} недопустимо для студента {FullName} со статусом {Status}.");

        // проверяем новую группу (нужна не для всех событий)
        Guid? newGroupId = movement.EventType is MovementType.AcademicLeave or MovementType.FundingChange
            ? StudyGroupId : null;
        if (RequiresTargetGroup(movement.EventType))
        {
            if (movement.ToGroupId is null)
            {
                throw new InvalidOperationException($"Для события {movement.EventType} нужно указать новую группу.");
            }
            if (movement.ToGroupId == StudyGroupId && movement.EventType != MovementType.ReturnFromLeave)
            {
                throw new InvalidOperationException("Новая группа совпадает с текущей.");
            }
            newGroupId = movement.ToGroupId;
        }

        if (movement.EventType == MovementType.CourseTransfer)
        {
            if (StudyGroup == null || targetGroup == null
                || targetGroup.Id != newGroupId
                || targetGroup.StudyProgramId != StudyGroup.StudyProgramId
                || targetGroup.Course != StudyGroup.Course + 1)
                throw new InvalidOperationException("Перевод на следующий курс требует группы той же программы на один курс выше.");
        }

        var newFunding = FundingBasis;
        var newTargeted = IsTargeted;
        if (movement.EventType == MovementType.FundingChange)
        {
            if (movement.NewFundingBasis == null || !Enum.IsDefined(movement.NewFundingBasis.Value)
                || movement.NewIsTargeted == null)
                throw new InvalidOperationException("Укажите новую основу финансирования и признак целевого обучения.");
            newFunding = movement.NewFundingBasis.Value;
            newTargeted = movement.NewIsTargeted.Value;
            if (newFunding == FundingBasis && newTargeted == IsTargeted)
                throw new InvalidOperationException("Новые условия финансирования совпадают с текущими.");
        }

        // запоминаем в событии, что было до и что стало после
        movement.StudentId = Id;
        movement.PreviousStatus = Status;
        movement.NewStatus = target;
        movement.FromGroupId = StudyGroupId;
        movement.ToGroupId = newGroupId;
        movement.EffectiveDate = effectiveDate;
        movement.PreviousFundingBasis = FundingBasis;
        movement.NewFundingBasis = newFunding;
        movement.PreviousIsTargeted = IsTargeted;
        movement.NewIsTargeted = newTargeted;
        movement.SequenceNumber = MovementSequence + 1;

        // меняем самого студента
        Status = target;
        StudyGroupId = newGroupId;
        StudyGroup = targetGroup != null && targetGroup.Id == newGroupId ? targetGroup
            : StudyGroup?.Id == newGroupId ? StudyGroup : null;
        FundingBasis = newFunding;
        IsTargeted = newTargeted;
        LastMovementDate = effectiveDate;
        MovementSequence = movement.SequenceNumber;
        MovementEvents.Add(movement);
    }
}
