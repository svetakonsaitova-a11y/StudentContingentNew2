using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using StudentContingent.Domain.Model;
using StudentContingent.Infrastructure.Data;
using StudentContingent.Infrastructure.Repository;

// При явно выбранном SQL Server тесты используют одну отдельную тестовую БД,
// поэтому выполняются по очереди. По умолчанию каждый TestHelper создаёт свою SQLite в памяти.
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace StudentContingent.Tests;

public class TestHelper : IDisposable
{
    private readonly Context _context;

    public Guid GroupAId { get; }
    public Guid GroupBId { get; }
    public Guid OrderId { get; }
    public Guid BenefitId { get; }

    public TestHelper()
    {
        // По умолчанию каждый тест использует отдельную SQLite в памяти.
        // SQL Server включается только явной строкой отдельной тестовой БД.
        var connectionString = Environment.GetEnvironmentVariable("STUDENTCONTINGENT_TEST_SQLSERVER");
        var builder = new DbContextOptionsBuilder<Context>();
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            _sqlite = new SqliteConnection("Data Source=:memory:");
            _sqlite.Open();
            builder.UseSqlite(_sqlite);
        }
        else builder.UseSqlServer(connectionString);
        var contextOptions = builder.Options;

        _context = new Context(contextOptions);

        // пересоздаём базу перед каждым тестом
        _context.Database.EnsureDeleted();
        _context.Database.EnsureCreated();

        var department = new Department
        {
            Name = "Институт информационных технологий",
            ShortName = "ИИТ",
            Type = "Институт"
        };
        var program = new StudyProgram
        {
            Code = "09.03.01",
            Name = "Информатика и вычислительная техника",
            Profile = "Программное обеспечение",
            Level = "Бакалавриат",
            StudyForm = "Очная",
            DurationYears = 4,
            Department = department
        };
        var groupA = new StudyGroup { Number = "ИВТ-21", Course = 2, EnrollmentYear = 2025, StudyProgram = program };
        var groupB = new StudyGroup { Number = "ИВТ-22", Course = 2, EnrollmentYear = 2025, StudyProgram = program };
        var order = new Order
        {
            Number = "15-ст",
            Date = new DateTime(2026, 9, 1),
            OrderType = "О движении контингента",
            SignedBy = "Ректор"
        };
        var benefit = new BenefitCategory { Name = "Сирота", Description = "Дети-сироты и оставшиеся без попечения родителей" };

        //значение идентификатора явно не задаем
        //используем для идентификации уникальный номер зачётной книжки
        var student = new Student
        {
            LastName = "Иванов",
            FirstName = "Иван",
            MiddleName = "Иванович",
            BirthDate = new DateTime(2006, 5, 14),
            Gender = "М",
            Citizenship = "РФ",
            RecordBookNumber = "21-0001",
            Status = StudentStatus.Studying,
            FundingBasis = FundingBasis.Budget,
            StudyGroup = groupA
        };
        student.AddContact(new ContactInfo { Type = ContactType.Phone, Value = "+7 900 111-11-11", IsPrimary = true });
        student.AddContact(new ContactInfo { Type = ContactType.Email, Value = "ivanov@example.ru" });

        _context.AddRange(student, groupB, order, benefit);
        _context.SaveChanges();

        GroupAId = groupA.Id;
        GroupBId = groupB.Id;
        OrderId = order.Id;
        BenefitId = benefit.Id;

        //Запрещаем отслеживание (разрываем связи с БД)
        _context.ChangeTracker.Clear();
    }

    private readonly SqliteConnection? _sqlite;
    public Context Context => _context;
    public void Dispose() { _context.Dispose(); _sqlite?.Dispose(); }

    public StudentRepository StudentRepository
    {
        get
        {
            return new StudentRepository(_context);
        }
    }

    public StudyGroupRepository StudyGroupRepository
    {
        get
        {
            return new StudyGroupRepository(_context);
        }
    }

    public OrderRepository OrderRepository
    {
        get
        {
            return new OrderRepository(_context);
        }
    }

    // заготовка новой карточки
    public static Student NewStudent(string lastName, string recordBookNumber)
    {
        return new Student
        {
            LastName = lastName,
            FirstName = "Пётр",
            BirthDate = new DateTime(2007, 1, 20),
            Gender = "М",
            Citizenship = "РФ",
            RecordBookNumber = recordBookNumber,
            FundingBasis = FundingBasis.Contract
        };
    }

    // заготовка события по тестовому приказу
    public MovementEvent Movement(Guid studentId, MovementType type, Guid? toGroupId = null)
    {
        return new MovementEvent
        {
            StudentId = studentId,
            OrderId = OrderId,
            EventType = type,
            EffectiveDate = new DateTime(2026, 10, 1),
            ToGroupId = toGroupId
        };
    }
}
