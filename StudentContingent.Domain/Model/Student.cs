namespace StudentContingent.Domain.Model;

//студент - главный класс модели
//изменение статуса и группы через приказ
public class Student : IEntity
{
    public Guid Id { get; set; }
    public string LastName { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string MiddleName { get; set; } = string.Empty;
    public DateTime BirthDate { get; set; }
    public string Gender { get; set; } = string.Empty;
    public string Citizenship { get; set; } = string.Empty;
    //номер зачётки, должен быть уникальным
    public string RecordBookNumber { get; set; } = string.Empty;
    //новая карточка всегда "не зачислен"
    public StudentStatus Status { get; set; } = StudentStatus.NotEnrolled;
    public FundingBasis FundingBasis { get; set; } = FundingBasis.Budget;
    public bool IsTargeted { get; set; }
    public DateTime? LastMovementDate { get; private set; }
    public int MovementSequence { get; private set; }

    //текущая группа студента
    public Guid? StudyGroupId { get; set; }
    public StudyGroup? StudyGroup { get; set; }

    //сведения о студенте
    public List<ContactInfo> Contacts { get; set; } = new List<ContactInfo>();
    public List<IdentityDocument> IdentityDocuments { get; set; } = new List<IdentityDocument>();
    public List<PreviousEducation> PreviousEducations { get; set; } = new List<PreviousEducation>();
    public List<Representative> Representatives { get; set; } = new List<Representative>();
    public List<BenefitCategory> Benefits { get; set; } = new List<BenefitCategory>();
    public List<MovementEvent> MovementEvents { get; set; } = new List<MovementEvent>();

    //фио одной строкой
    public string FullName => string.IsNullOrWhiteSpace(MiddleName)
        ? $"{LastName} {FirstName}"
        : $"{LastName} {FirstName} {MiddleName}";

    public int ContactCount => Contacts.Count;

    //добавление контакта
    public void AddContact(ContactInfo contact)
    {
        Contacts.Add(contact);
    }

    public void RemoveContactAt(int index)
    {
        Contacts.RemoveAt(index);
    }

    //можно ли провести событие при текущем статусе
    public bool CanApply(MovementType type) => GetTargetStatus(Status, type) != null;

    //таблица допустимых переходов статуса
    //возвращает новый статус или null, если переход запрещён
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
        //всё остальное запрещено
        _ => null
    };

    //для каких событий нужно указать новую группу
    public static bool RequiresTargetGroup(MovementType type) =>
        type is MovementType.Enrollment
            or MovementType.CourseTransfer
            or MovementType.GroupTransfer
            or MovementType.ReturnFromLeave
            or MovementType.Reinstatement;

    //проверка и проведение события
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

        //проверка перехода статуса
        var target = GetTargetStatus(Status, movement.EventType)
            ?? throw new InvalidOperationException(
                $"Событие {movement.EventType} недопустимо для студента {FullName} со статусом {Status}.");

        //проверяем новую группу (нужна не для всех событий)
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

        if (movement.EventType == MovementType.GroupTransfer)
        {
            if (StudyGroup == null || targetGroup == null
                || targetGroup.Id != newGroupId
                || targetGroup.StudyProgramId != StudyGroup.StudyProgramId
                || targetGroup.Course != StudyGroup.Course)
                throw new InvalidOperationException("Перевод в другую группу допускается только в пределах того же курса и образовательной программы.");
        }

        if (movement.EventType == MovementType.Graduation)
        {
            var program = StudyGroup?.StudyProgram;
            if (program == null || !double.IsFinite(program.DurationYears) || program.DurationYears <= 0
                || StudyGroup!.Course != Math.Ceiling(program.DurationYears))
                throw new InvalidOperationException("Выпуск допускается только с последнего курса образовательной программы.");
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

        //сохранение состояния до и после события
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

        //меняем самого студента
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
