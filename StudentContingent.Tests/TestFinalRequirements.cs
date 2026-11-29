using Microsoft.EntityFrameworkCore;
using StudentContingent.Domain.Model;
using StudentContingent.Infrastructure.Repository;

namespace StudentContingent.Tests;

public class TestFinalRequirements
{
    [Theory]
    [InlineData("ив", 1)]
    [InlineData(" ИВ ", 1)]
    [InlineData("пет", 0)]
    public async Task CyrillicSearchIgnoresCase(string prefix, int count)
    {
        using var h = new TestHelper();
        Assert.Equal(count, (await h.StudentRepository.SearchAsync(new StudentFilter { LastName = prefix })).Count);
    }

    [Fact]
    public async Task EventBeforeBirthCannotChangeStateOrHistory()
    {
        using var h = new TestHelper();
        var student = TestHelper.NewStudent("Петров", "26-0520");
        await h.StudentRepository.AddAsync(student);
        var order = new Order { Number = "старый", Date = new DateTime(2000, 1, 1), OrderType = "Зачисление", SignedBy = "Ректор" };
        h.Context.Orders.Add(order);
        await h.Context.SaveChangesAsync();
        var movement = h.Movement(student.Id, MovementType.Enrollment, h.GroupAId);
        movement.OrderId = order.Id;
        movement.EffectiveDate = order.Date;
        await Assert.ThrowsAsync<InvalidOperationException>(() => h.StudentRepository.ApplyMovementAsync(movement));
        Assert.Equal(StudentStatus.NotEnrolled, (await h.StudentRepository.GetByIdAsync(student.Id))!.Status);
        Assert.Empty(await h.StudentRepository.GetHistoryAsync(student.Id));
    }

    [Fact]
    public async Task BirthDateEditCannotInvalidateExistingHistory()
    {
        using var h = new TestHelper();
        var student = (await h.StudentRepository.GetAllAsync()).Single();
        await h.StudentRepository.ApplyMovementAsync(h.Movement(student.Id, MovementType.GroupTransfer, h.GroupBId));
        h.Context.ChangeTracker.Clear();
        student = (await h.StudentRepository.GetByIdAsync(student.Id))!;
        student.BirthDate = new DateTime(2026, 10, 2);
        h.Context.ChangeTracker.Clear();
        await Assert.ThrowsAsync<InvalidOperationException>(() => h.StudentRepository.UpdateAsync(student));
        h.Context.ChangeTracker.Clear();
        Assert.Equal(2006, (await h.StudentRepository.GetByIdAsync(student.Id))!.BirthDate.Year);
    }

    [Fact]
    public async Task CourseCannotExceedProgramDurationOnCreateOrUpdate()
    {
        using var h = new TestHelper();
        var group = (await h.StudyGroupRepository.GetAllAsync()).First();
        var invalid = new StudyGroup { Number = "ИВТ-61", Course = 6, EnrollmentYear = 2026, StudyProgramId = group.StudyProgramId };
        await Assert.ThrowsAsync<InvalidOperationException>(() => h.StudyGroupRepository.AddAsync(invalid));
        invalid.Course = 4;
        await h.StudyGroupRepository.AddAsync(invalid);
        h.Context.ChangeTracker.Clear();
        invalid.Course = 5;
        await Assert.ThrowsAsync<InvalidOperationException>(() => h.StudyGroupRepository.UpdateAsync(invalid));
        h.Context.ChangeTracker.Clear();
        Assert.Equal(4, (await h.StudyGroupRepository.GetByIdAsync(invalid.Id))!.Course);
    }

    [Fact]
    public async Task ProgramCannotBeShortenedBelowExistingCourse()
    {
        using var h = new TestHelper();
        var program = await h.Context.StudyPrograms.AsNoTracking().SingleAsync();
        program.DurationYears = 1;
        await Assert.ThrowsAsync<InvalidOperationException>(() => new ReferenceRepository<StudyProgram>(h.Context).UpdateAsync(program));
        h.Context.ChangeTracker.Clear();
        Assert.Equal(4, (await h.Context.StudyPrograms.SingleAsync()).DurationYears);
    }
}
