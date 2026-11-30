using Microsoft.EntityFrameworkCore;
using StudentContingent.Domain.Model;
using StudentContingent.Infrastructure.Data;

namespace StudentContingent.Infrastructure.Repository;

public class StudyGroupRepository
{
    private readonly Context _context;

    public StudyGroupRepository(Context context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public async Task<List<StudyGroup>> GetAllAsync()
    {
        return await _context.StudyGroups
            .Include(g => g.StudyProgram)
            .OrderBy(g => g.Number)
            .ToListAsync();
    }

    public async Task<StudyGroup?> GetByIdAsync(Guid id)
    {
        return await _context.StudyGroups
            .Include(g => g.StudyProgram)
            .FirstOrDefaultAsync(g => g.Id == id);
    }

    public async Task<List<StudyGroup>> GetByCuratorAsync(Guid curatorUserId)
    {
        return await _context.StudyGroups
            .Where(g => g.CuratorUserId == curatorUserId)
            .OrderBy(g => g.Number)
            .ToListAsync();
    }

    public async Task AddAsync(StudyGroup group)
    {
        ValidateGroup(group);
        await ValidateProgramAsync(group);
        await ValidateUniqueAsync(group);
        //состав группы меняется только приказами
        group.Students.Clear();
        _context.StudyGroups.Add(group);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> UpdateAsync(StudyGroup group)
    {
        ValidateGroup(group);
        await ValidateProgramAsync(group);
        var existGroup = await _context.StudyGroups.FindAsync(group.Id);
        if (existGroup == null)
        {
            return false;
        }
        await ValidateUniqueAsync(group);
        var used = await _context.Students.AnyAsync(s => s.StudyGroupId == group.Id)
            || await _context.MovementEvents.AnyAsync(m => m.FromGroupId == group.Id || m.ToGroupId == group.Id);
        if (used && (existGroup.Course != group.Course || existGroup.StudyProgramId != group.StudyProgramId
            || existGroup.EnrollmentYear != group.EnrollmentYear))
            throw new InvalidOperationException("У используемой группы нельзя менять курс, программу и год набора. Создайте целевую группу и проведите перевод.");
        _context.Entry(existGroup).CurrentValues.SetValues(group);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var group = await _context.StudyGroups.FindAsync(id);
        if (group == null)
        {
            return false;
        }

        //нельзя удалить группу, где есть студенты или история
        var isUsed = await _context.Students.AnyAsync(s => s.StudyGroupId == id)
            || await _context.MovementEvents.AnyAsync(m => m.FromGroupId == id || m.ToGroupId == id);
        if (isUsed)
        {
            throw new InvalidOperationException("Группу нельзя удалить: в ней есть студенты или на неё ссылается история движения.");
        }

        _context.Remove(group);
        await _context.SaveChangesAsync();
        return true;
    }

    public void ChangeTrackerClear()
    {
        _context.ChangeTracker.Clear();
    }

    private async Task ValidateProgramAsync(StudyGroup group)
    {
        var program = await _context.StudyPrograms.AsNoTracking().FirstOrDefaultAsync(p => p.Id == group.StudyProgramId)
            ?? throw new InvalidOperationException("Образовательная программа не найдена.");
        if (group.Course > Math.Ceiling(program.DurationYears))
            throw new InvalidOperationException("Курс группы превышает срок обучения по программе.");
    }

    private async Task ValidateUniqueAsync(StudyGroup group)
    {
        if (await _context.StudyGroups.AsNoTracking().AnyAsync(g => g.Id != group.Id
            && g.Number == group.Number && g.StudyProgramId == group.StudyProgramId
            && g.Course == group.Course && g.EnrollmentYear == group.EnrollmentYear))
            throw new InvalidOperationException("Группа с таким номером, программой, курсом и годом набора уже существует.");
    }

    private static void ValidateGroup(StudyGroup group)
    {
        group.Number = EntityValidation.Text(group.Number, "Номер группы", 20);
        if (group.Course < 1 || group.Course > 6 || group.EnrollmentYear < 1900
            || group.EnrollmentYear > DateTime.Today.Year || group.StudyProgramId == Guid.Empty
            || group.StudyProgram != null || group.Students.Count != 0)
            throw new InvalidOperationException("Проверьте курс (1–6), год набора и программу; вложенные объекты не принимаются.");
    }
}
