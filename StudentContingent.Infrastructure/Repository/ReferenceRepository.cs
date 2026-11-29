using Microsoft.EntityFrameworkCore;
using StudentContingent.Domain.Model;
using StudentContingent.Infrastructure.Data;

namespace StudentContingent.Infrastructure.Repository;

// общий репозиторий для простых справочников (подразделения, программы, льготы)
public class ReferenceRepository<T> where T : class, IEntity
{
    private readonly Context _context;

    public ReferenceRepository(Context context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public async Task<List<T>> GetAllAsync()
    {
        return await _context.Set<T>().AsNoTracking().ToListAsync();
    }

    public async Task<T?> GetByIdAsync(Guid id)
    {
        return await _context.Set<T>().FindAsync(id);
    }

    public async Task AddAsync(T entity)
    {
        EntityValidation.ValidateReference(entity);
        _context.Set<T>().Add(entity);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> UpdateAsync(T entity)
    {
        EntityValidation.ValidateReference(entity);
        var existEntity = await _context.Set<T>().FindAsync(entity.Id);
        if (existEntity == null)
        {
            return false;
        }
        if (entity is StudyProgram program && await _context.StudyGroups
            .AnyAsync(g => g.StudyProgramId == program.Id && g.Course > Math.Ceiling(program.DurationYears)))
            throw new InvalidOperationException("Нельзя уменьшить срок обучения: существуют группы с более высоким курсом.");
        _context.Entry(existEntity).CurrentValues.SetValues(entity);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var entity = await _context.Set<T>().FindAsync(id);
        if (entity == null)
        {
            return false;
        }

        // Связующая таблица многие-ко-многим имеет каскадные FK.
        // Не допускаем незаметного снятия льготы со студентов при удалении категории.
        if (entity is BenefitCategory && await _context.Students.AnyAsync(s => s.Benefits.Any(b => b.Id == id)))
            throw new InvalidOperationException("Категория используется в карточках студентов. Сначала уберите её из карточек; удалить используемую категорию нельзя.");

        _context.Remove(entity);
        try
        {
            await _context.SaveChangesAsync();
        }
        // на запись ссылаются другие таблицы
        catch (DbUpdateException)
        {
            _context.ChangeTracker.Clear();
            throw new InvalidOperationException("Запись нельзя удалить: на неё ссылаются другие данные.");
        }
        return true;
    }

    public void ChangeTrackerClear()
    {
        _context.ChangeTracker.Clear();
    }
}
