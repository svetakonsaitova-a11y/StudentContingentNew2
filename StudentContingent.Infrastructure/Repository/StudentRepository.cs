using Microsoft.EntityFrameworkCore;
using StudentContingent.Domain.Model;
using StudentContingent.Infrastructure.Data;

namespace StudentContingent.Infrastructure.Repository;

// репозиторий студентов (по образцу PersonRepository из лекции)
public class StudentRepository
{
    private readonly Context _context;

    public Context UnitOfWork
    {
        get
        {
            return _context;
        }
    }

    public StudentRepository(Context context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public async Task<List<Student>> GetAllAsync()
    {
        return await _context.Students
            .OrderBy(s => s.LastName)
            .ThenBy(s => s.FirstName)
            .ToListAsync();
    }

    // студент со всеми сведениями
    public async Task<Student?> GetByIdAsync(Guid id)
    {
        return await WithDetails().FirstOrDefaultAsync(s => s.Id == id);
    }

    public async Task<Student?> GetByRecordBookNumberAsync(string recordBookNumber)
    {
        return await WithDetails().FirstOrDefaultAsync(s => s.RecordBookNumber == recordBookNumber);
    }

    // поиск: условие добавляем только для заполненных полей фильтра
    public async Task<List<Student>> SearchAsync(StudentFilter filter)
    {
        IQueryable<Student> query = _context.Students.Include(s => s.StudyGroup);

        if (!string.IsNullOrWhiteSpace(filter.RecordBookNumber))
        {
            query = query.Where(s => s.RecordBookNumber == filter.RecordBookNumber);
        }
        if (filter.StudyGroupId is not null)
        {
            query = query.Where(s => s.StudyGroupId == filter.StudyGroupId);
        }
        if (filter.StudyProgramId is not null)
        {
            query = query.Where(s => s.StudyGroup != null && s.StudyGroup.StudyProgramId == filter.StudyProgramId);
        }
        if (filter.Course is not null)
        {
            query = query.Where(s => s.StudyGroup != null && s.StudyGroup.Course == filter.Course);
        }
        if (filter.Status is not null)
        {
            query = query.Where(s => s.Status == filter.Status);
        }
        if (filter.FundingBasis is not null)
        {
            query = query.Where(s => s.FundingBasis == filter.FundingBasis);
        }

        var candidates = await query.OrderBy(s => s.LastName).ThenBy(s => s.FirstName).ToListAsync();
        // SQLite NOCASE не обрабатывает кириллицу. Остальные фильтры выполняются
        // в БД, а префикс фамилии — в .NET; для небольшого учебного модуля этого достаточно.
        return string.IsNullOrWhiteSpace(filter.LastName) ? candidates
            : candidates.Where(s => s.LastName.StartsWith(filter.LastName.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
    }

    // состав группы (для куратора)
    public async Task<List<Student>> GetByGroupAsync(Guid studyGroupId)
    {
        return await _context.Students
            .Where(s => s.StudyGroupId == studyGroupId)
            .Include(s => s.Contacts)
            .OrderBy(s => s.LastName)
            .ThenBy(s => s.FirstName)
            .ToListAsync();
    }

    // история движения по дате
    public async Task<List<MovementEvent>> GetHistoryAsync(Guid studentId)
    {
        return await _context.MovementEvents
            .Where(m => m.StudentId == studentId)
            .Include(m => m.Order)
            .Include(m => m.FromGroup)
            .Include(m => m.ToGroup)
            .OrderBy(m => m.EffectiveDate)
            .ThenBy(m => m.SequenceNumber)
            .AsNoTracking()
            .ToListAsync();
    }

    // сводка: количество студентов по курсу, статусу и основе обучения
    public async Task<List<ContingentSummaryRow>> GetSummaryAsync(Guid? studyProgramId = null)
    {
        IQueryable<Student> query = _context.Students;
        if (studyProgramId is not null)
        {
            query = query.Where(s => s.StudyGroup != null && s.StudyGroup.StudyProgramId == studyProgramId);
        }

        var rows = await query
            .GroupBy(s => new
            {
                Course = s.StudyGroup == null ? (int?)null : s.StudyGroup.Course,
                s.Status,
                s.FundingBasis
            })
            .Select(g => new ContingentSummaryRow
            {
                Course = g.Key.Course,
                Status = g.Key.Status,
                FundingBasis = g.Key.FundingBasis,
                Count = g.Count()
            })
            .ToListAsync();

        return rows
            .OrderBy(r => r.Course)
            .ThenBy(r => r.Status)
            .ThenBy(r => r.FundingBasis)
            .ToList();
    }

    // новая карточка: только "не зачислен" и без группы, зачисление - через приказ
    public async Task AddAsync(Student student)
    {
        EntityValidation.ValidateStudent(student);
        PrepareChildren(student);
        if (student.Status != StudentStatus.NotEnrolled || student.StudyGroupId != null)
        {
            throw new InvalidOperationException(
                "Новая карточка создаётся со статусом «не зачислен» и без группы. Зачисление проводится приказом.");
        }
        if (await _context.Students.AnyAsync(s => s.RecordBookNumber == student.RecordBookNumber))
        {
            throw new InvalidOperationException($"Номер зачётной книжки {student.RecordBookNumber} уже занят.");
        }

        student.StudyGroup = null;
        student.MovementEvents.Clear();
        // льготы берём из справочника по Id, а не создаём заново
        student.Benefits = await LoadBenefitsAsync(student.Benefits.Select(b => b.Id).ToList());

        _context.Students.Add(student);
        await _context.SaveChangesAsync();
    }

    // обновление как в лекции: SetValues + синхронизация коллекций
    // статус и группу здесь не меняем, только через приказ
    public async Task<bool> UpdateAsync(Student student)
    {
        EntityValidation.ValidateStudent(student);
        PrepareChildren(student);
        var existStudent = await GetByIdAsync(student.Id);
        if (existStudent == null)
        {
            return false;
        }

        var firstMovement = await _context.MovementEvents.Where(m => m.StudentId == student.Id)
            .MinAsync(m => (DateTime?)m.EffectiveDate);
        if (firstMovement.HasValue && student.BirthDate.Date > firstMovement.Value.Date)
            throw new InvalidOperationException("Дата рождения не может быть позже первого проведённого события.");

        var original = _context.Entry(existStudent).OriginalValues;
        if (student.FundingBasis != original.GetValue<FundingBasis>(nameof(Student.FundingBasis))
            || student.IsTargeted != original.GetValue<bool>(nameof(Student.IsTargeted)))
            throw new InvalidOperationException("Условия финансирования меняются только событием по приказу.");
        if (await _context.Students.AnyAsync(s => s.Id != student.Id && s.RecordBookNumber == student.RecordBookNumber))
            throw new InvalidOperationException("Номер зачётной книжки уже занят.");
        // Белый список полей: учебное состояние, финансирование и счётчик истории сюда не входят.
        _context.Entry(existStudent).CurrentValues.SetValues(new
        {
            student.LastName, student.FirstName, student.MiddleName, student.BirthDate,
            student.Gender, student.Citizenship, student.RecordBookNumber
        });

        SyncChildren(existStudent.Contacts, student.Contacts,
            c => { c.StudentId = existStudent.Id; c.Student = existStudent; });
        SyncChildren(existStudent.IdentityDocuments, student.IdentityDocuments,
            d => { d.StudentId = existStudent.Id; d.Student = existStudent; });
        SyncChildren(existStudent.PreviousEducations, student.PreviousEducations,
            p => { p.StudentId = existStudent.Id; p.Student = existStudent; });
        SyncChildren(existStudent.Representatives, student.Representatives,
            r => { r.StudentId = existStudent.Id; r.Student = existStudent; });

        var benefitIds = student.Benefits.Select(b => b.Id).ToHashSet();
        existStudent.Benefits.RemoveAll(b => !benefitIds.Contains(b.Id));
        var missingIds = benefitIds.Except(existStudent.Benefits.Select(b => b.Id)).ToList();
        existStudent.Benefits.AddRange(await LoadBenefitsAsync(missingIds));

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        Student? student = await _context.Students.FindAsync(id);
        if (student == null)
        {
            return false;
        }
        if (student.Status != StudentStatus.NotEnrolled
            || await _context.MovementEvents.AnyAsync(m => m.StudentId == id))
            throw new InvalidOperationException("Можно удалить только незачисленную карточку без истории движения.");
        _context.Remove(student);
        await _context.SaveChangesAsync();
        return true;
    }

    public Task ApplyMovementAsync(MovementEvent movement)
    {
        return ApplyMovementsAsync(new[] { movement });
    }

    // проведение событий приказа по принципу "всё или ничего"
    // если хоть одно событие недопустимо, не сохраняется ни одно
    public async Task ApplyMovementsAsync(IReadOnlyCollection<MovementEvent> movements)
    {
        if (movements.Count == 0)
        {
            throw new InvalidOperationException("Приказ должен содержать хотя бы одно событие.");
        }

        try
        {
            // проверяем, что приказы и группы существуют
            var orderIds = movements.Select(m => m.OrderId).Distinct().ToList();
            var orders = await _context.Orders.Where(o => orderIds.Contains(o.Id)).ToDictionaryAsync(o => o.Id);
            if (orders.Count != orderIds.Count)
            {
                throw new KeyNotFoundException("Приказ-основание не найден.");
            }

            var groupIds = movements
                .Where(m => m.ToGroupId.HasValue)
                .Select(m => m.ToGroupId!.Value)
                .Distinct()
                .ToList();
            var groups = await _context.StudyGroups.Where(g => groupIds.Contains(g.Id)).ToDictionaryAsync(g => g.Id);
            if (groups.Count != groupIds.Count) throw new KeyNotFoundException("Группа не найдена.");

            // загружаем всех студентов одним запросом
            var studentIds = movements.Select(m => m.StudentId).Distinct().ToList();
            var students = await _context.Students
                .Include(s => s.StudyGroup)
                .Where(s => studentIds.Contains(s.Id))
                .ToDictionaryAsync(s => s.Id);

            // правила проверяет сам Student.Apply
            foreach (var movement in movements.OrderBy(m => m.EffectiveDate))
            {
                if (!students.TryGetValue(movement.StudentId, out var student))
                {
                    throw new KeyNotFoundException($"Студент {movement.StudentId} не найден.");
                }
                if (movement.EffectiveDate.Date < orders[movement.OrderId].Date.Date)
                    throw new InvalidOperationException("В учебной версии дата события не может предшествовать дате приказа.");
                groups.TryGetValue(movement.ToGroupId ?? Guid.Empty, out var targetGroup);
                // Навигационные объекты из входных данных никогда не присоединяем к контексту.
                movement.Student = student;
                movement.Order = orders[movement.OrderId];
                movement.FromGroup = null;
                movement.ToGroup = null;
                student.Apply(movement, targetGroup);
                _context.MovementEvents.Add(movement);
            }

            await _context.SaveChangesAsync();
        }
        // при ошибке сбрасываем изменения, чтобы они не сохранились позже
        catch
        {
            _context.ChangeTracker.Clear();
            throw;
        }
    }

    public void ChangeTrackerClear()
    {
        _context.ChangeTracker.Clear();
    }

    // подгрузка всех сведений студента
    private IQueryable<Student> WithDetails()
    {
        return _context.Students
            .Include(s => s.StudyGroup)
            .Include(s => s.Contacts)
            .Include(s => s.IdentityDocuments)
            .Include(s => s.PreviousEducations)
            .Include(s => s.Representatives)
            .Include(s => s.Benefits)
            .AsSplitQuery();
    }

    private async Task<List<BenefitCategory>> LoadBenefitsAsync(List<Guid> ids)
    {
        if (ids.Count == 0)
        {
            return new List<BenefitCategory>();
        }
        var benefits = await _context.BenefitCategories.Where(b => ids.Contains(b.Id)).ToListAsync();
        if (benefits.Count != ids.Distinct().Count())
            throw new InvalidOperationException("Льготная категория не найдена.");
        return benefits;
    }

    private static void PrepareChildren(Student student)
    {
        void Prepare<T>(List<T> items, Action<T> bind) where T : class, IEntity
        {
            foreach (var item in items)
            {
                if (item == null) throw new InvalidOperationException("Список сведений содержит пустой элемент.");
                if (item.Id == Guid.Empty) item.Id = Guid.NewGuid();
                bind(item);
            }
            if (items.Select(i => i.Id).Distinct().Count() != items.Count)
                throw new InvalidOperationException("Повторяются идентификаторы сведений студента.");
        }
        Prepare(student.Contacts, c => { c.StudentId = student.Id; c.Student = student; });
        Prepare(student.IdentityDocuments, d => { d.StudentId = student.Id; d.Student = student; });
        Prepare(student.PreviousEducations, p => { p.StudentId = student.Id; p.Student = student; });
        Prepare(student.Representatives, r => { r.StudentId = student.Id; r.Student = student; });
    }

    // синхронизация коллекции по Id: новые добавляем, старые обновляем, лишние удаляем
    // (те же циклы, что в UpdateAsync у Person, только один общий метод)
    private void SyncChildren<T>(List<T> existing, List<T> incoming, Action<T> attachToParent)
        where T : class, IEntity
    {
        foreach (var item in incoming)
        {
            var current = existing.FirstOrDefault(e => e.Id == item.Id);
            if (current == null)
            {
                attachToParent(item);
                existing.Add(item);
                _context.Entry(item).State = EntityState.Added;
            }
            else
            {
                _context.Entry(current).CurrentValues.SetValues(item);
                attachToParent(current);
            }
        }

        foreach (var current in existing.Where(e => incoming.All(i => i.Id != e.Id)).ToList())
        {
            _context.Remove(current);
        }
    }
}
