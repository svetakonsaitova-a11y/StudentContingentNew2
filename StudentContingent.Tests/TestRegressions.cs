using Microsoft.EntityFrameworkCore;
using StudentContingent.Domain.Model;
using StudentContingent.Infrastructure.Repository;

namespace StudentContingent.Tests;

public class TestRegressions
{
    [Fact]
    public async Task UsedBenefitCannotBeDeletedAndStudentLinkIsPreserved()
    {
        using var helper = new TestHelper();
        var student = await helper.Context.Students.Include(s => s.Benefits).SingleAsync();
        var benefit = (await helper.Context.BenefitCategories.FindAsync(helper.BenefitId))!;
        student.Benefits.Add(benefit);
        await helper.Context.SaveChangesAsync();
        helper.Context.ChangeTracker.Clear();
        var repository = new ReferenceRepository<BenefitCategory>(helper.Context);
        await Assert.ThrowsAsync<InvalidOperationException>(() => repository.DeleteAsync(helper.BenefitId));
        helper.Context.ChangeTracker.Clear();
        Assert.Single((await helper.Context.Students.Include(s => s.Benefits).SingleAsync()).Benefits);
        Assert.NotNull(await helper.Context.BenefitCategories.FindAsync(helper.BenefitId));
    }

    [Fact]
    public async Task UnusedBenefitCanBeDeleted()
    {
        using var helper = new TestHelper();
        var repository = new ReferenceRepository<BenefitCategory>(helper.Context);
        Assert.True(await repository.DeleteAsync(helper.BenefitId));
        helper.Context.ChangeTracker.Clear();
        Assert.Null(await helper.Context.BenefitCategories.FindAsync(helper.BenefitId));
        Assert.Single(await helper.Context.Students.ToListAsync());
    }

    [Fact]
    public async Task DeleteWithHistoryIsRejected()
    {
        using var helper = new TestHelper();
        var repo = helper.StudentRepository;
        var student = (await repo.GetAllAsync()).Single();
        repo.ChangeTrackerClear();
        await repo.ApplyMovementAsync(helper.Movement(student.Id, MovementType.GroupTransfer, helper.GroupBId));
        repo.ChangeTrackerClear();
        await Assert.ThrowsAsync<InvalidOperationException>(() => repo.DeleteAsync(student.Id));
        Assert.Single(await repo.GetHistoryAsync(student.Id));
    }

    [Fact]
    public async Task DatabaseAlsoProtectsHistoryFromCascadeDeletion()
    {
        using var helper = new TestHelper();
        var repo = helper.StudentRepository;
        var student = (await repo.GetAllAsync()).Single();
        repo.ChangeTrackerClear();
        await repo.ApplyMovementAsync(helper.Movement(student.Id, MovementType.GroupTransfer, helper.GroupBId));
        repo.ChangeTrackerClear();
        var entity = await helper.Context.Students.FindAsync(student.Id);
        helper.Context.Remove(entity!);
        await Assert.ThrowsAsync<DbUpdateException>(() => helper.Context.SaveChangesAsync());
    }

    [Fact]
    public async Task ReferenceGraphCannotCreateStudent()
    {
        using var helper = new TestHelper();
        var repository = new ReferenceRepository<BenefitCategory>(helper.Context);
        var category = new BenefitCategory { Name = "Категория", Students = new() { TestHelper.NewStudent("Вложенный", "NESTED") } };
        await Assert.ThrowsAsync<InvalidOperationException>(() => repository.AddAsync(category));
        Assert.Single(await helper.StudentRepository.GetAllAsync());
    }

    [Fact]
    public void FutureMovementDoesNotChangeStudent()
    {
        var student = new Student { Status = StudentStatus.Studying, StudyGroupId = Guid.NewGuid() };
        Assert.Throws<InvalidOperationException>(() => student.Apply(new MovementEvent
            { EventType = MovementType.Expulsion, EffectiveDate = DateTime.Today.AddDays(1) }));
        Assert.Equal(StudentStatus.Studying, student.Status);
        Assert.Empty(student.MovementEvents);
    }

    [Fact]
    public void BackdatedMovementIsRejected()
    {
        var student = new Student();
        var today = new DateTime(2026, 11, 15);
        student.Apply(new MovementEvent { EventType = MovementType.Enrollment, EffectiveDate = today.AddDays(-2), ToGroupId = Guid.NewGuid() }, today: today);
        Assert.Throws<InvalidOperationException>(() => student.Apply(new MovementEvent
            { EventType = MovementType.Expulsion, EffectiveDate = today.AddDays(-3) }, today: today));
        Assert.Equal(StudentStatus.Studying, student.Status);
    }

    [Fact]
    public async Task ChronologyIsPreservedAfterReload()
    {
        using var helper = new TestHelper();
        var repo = helper.StudentRepository;
        var student = (await repo.GetAllAsync()).Single();
        repo.ChangeTrackerClear();
        await repo.ApplyMovementAsync(helper.Movement(student.Id, MovementType.GroupTransfer, helper.GroupBId));
        repo.ChangeTrackerClear();
        var earlier = helper.Movement(student.Id, MovementType.Expulsion);
        earlier.EffectiveDate = new DateTime(2026, 9, 30);
        await Assert.ThrowsAsync<InvalidOperationException>(() => repo.ApplyMovementAsync(earlier));
        Assert.Single(await repo.GetHistoryAsync(student.Id));
    }

    [Fact]
    public async Task CourseTransferToSameCourseIsRejected()
    {
        using var helper = new TestHelper();
        var student = (await helper.StudentRepository.GetAllAsync()).Single();
        helper.Context.ChangeTracker.Clear();
        await Assert.ThrowsAsync<InvalidOperationException>(() => helper.StudentRepository.ApplyMovementAsync(
            helper.Movement(student.Id, MovementType.CourseTransfer, helper.GroupBId)));
    }

    [Fact]
    public async Task CourseTransferToNextCourseIsAccepted()
    {
        using var helper = new TestHelper();
        var existing = (await helper.Context.StudyGroups.FindAsync(helper.GroupAId))!;
        var next = new StudyGroup { Number = "ИВТ-31", Course = existing.Course + 1, EnrollmentYear = existing.EnrollmentYear, StudyProgramId = existing.StudyProgramId };
        await helper.StudyGroupRepository.AddAsync(next);
        var student = (await helper.StudentRepository.GetAllAsync()).Single();
        helper.Context.ChangeTracker.Clear();
        await helper.StudentRepository.ApplyMovementAsync(helper.Movement(student.Id, MovementType.CourseTransfer, next.Id));
        helper.Context.ChangeTracker.Clear();
        Assert.Equal(next.Id, (await helper.StudentRepository.GetByIdAsync(student.Id))!.StudyGroupId);
    }

    [Fact]
    public async Task OrdinaryUpdateCannotChangeFunding()
    {
        using var helper = new TestHelper();
        var repo = helper.StudentRepository;
        var student = (await repo.GetByRecordBookNumberAsync("21-0001"))!;
        repo.ChangeTrackerClear();
        student.FundingBasis = FundingBasis.Contract;
        await Assert.ThrowsAsync<InvalidOperationException>(() => repo.UpdateAsync(student));
        repo.ChangeTrackerClear();
        Assert.Equal(FundingBasis.Budget, (await repo.GetByIdAsync(student.Id))!.FundingBasis);
    }

    [Fact]
    public async Task FundingMovementKeepsBeforeAndAfterValues()
    {
        using var helper = new TestHelper();
        var repo = helper.StudentRepository;
        var student = (await repo.GetAllAsync()).Single();
        repo.ChangeTrackerClear();
        var movement = helper.Movement(student.Id, MovementType.FundingChange);
        movement.NewFundingBasis = FundingBasis.Contract;
        movement.NewIsTargeted = true;
        await repo.ApplyMovementAsync(movement);
        repo.ChangeTrackerClear();
        var saved = (await repo.GetByIdAsync(student.Id))!;
        var history = Assert.Single(await repo.GetHistoryAsync(student.Id));
        Assert.Equal(FundingBasis.Contract, saved.FundingBasis);
        Assert.True(saved.IsTargeted);
        Assert.Equal(helper.GroupAId, saved.StudyGroupId);
        Assert.Equal(FundingBasis.Budget, history.PreviousFundingBasis);
        Assert.Equal(FundingBasis.Contract, history.NewFundingBasis);
        Assert.False(history.PreviousIsTargeted);
        Assert.True(history.NewIsTargeted);
    }

    [Fact]
    public async Task AcademicLeaveRetainsProgramAndAllowsReturnToSameGroup()
    {
        using var helper = new TestHelper();
        var repo = helper.StudentRepository;
        var student = (await repo.GetAllAsync()).Single();
        var programId = (await helper.Context.StudyGroups.FindAsync(helper.GroupAId))!.StudyProgramId;
        repo.ChangeTrackerClear();
        await repo.ApplyMovementAsync(helper.Movement(student.Id, MovementType.AcademicLeave));
        repo.ChangeTrackerClear();
        Assert.Single(await repo.SearchAsync(new StudentFilter { StudyProgramId = programId, Status = StudentStatus.AcademicLeave }));
        await repo.ApplyMovementAsync(helper.Movement(student.Id, MovementType.ReturnFromLeave, helper.GroupAId));
        repo.ChangeTrackerClear();
        var history = await repo.GetHistoryAsync(student.Id);
        Assert.Equal(new[] { 1, 2 }, history.Select(m => m.SequenceNumber).ToArray());
        Assert.Equal(StudentStatus.Studying, (await repo.GetByIdAsync(student.Id))!.Status);
    }

    [Fact]
    public async Task EmptyStudentIsRejected()
    {
        using var helper = new TestHelper();
        await Assert.ThrowsAsync<InvalidOperationException>(() => helper.StudentRepository.AddAsync(new Student()));
    }

    [Fact]
    public async Task InvalidEmailIsRejected()
    {
        using var helper = new TestHelper();
        var student = TestHelper.NewStudent("Контакт", "26-0002");
        student.Contacts.Add(new ContactInfo { Type = ContactType.Email, Value = "bad-email" });
        await Assert.ThrowsAsync<InvalidOperationException>(() => helper.StudentRepository.AddAsync(student));
    }

    [Fact]
    public async Task DuplicateOrderUpdateIsRejected()
    {
        using var helper = new TestHelper();
        var original = (await helper.Context.Orders.FindAsync(helper.OrderId))!;
        var second = new Order { Number = "Другой", Date = original.Date, OrderType = "О зачислении", SignedBy = "Ректор" };
        await helper.OrderRepository.AddAsync(second);
        helper.Context.ChangeTracker.Clear();
        second.Number = original.Number;
        await Assert.ThrowsAsync<InvalidOperationException>(() => helper.OrderRepository.UpdateAsync(second));
    }

    [Fact]
    public async Task DuplicateOrderIsAlsoRejectedByDatabase()
    {
        using var helper = new TestHelper();
        var original = (await helper.Context.Orders.FindAsync(helper.OrderId))!;
        helper.Context.Orders.Add(new Order { Number = original.Number, Date = original.Date, OrderType = "О зачислении", SignedBy = "Ректор" });
        await Assert.ThrowsAsync<DbUpdateException>(() => helper.Context.SaveChangesAsync());
    }

    [Fact]
    public async Task MultipleNewContactsGetDistinctIds()
    {
        using var helper = new TestHelper();
        var repo = helper.StudentRepository;
        var student = (await repo.GetByRecordBookNumberAsync("21-0001"))!;
        repo.ChangeTrackerClear();
        student.Contacts.Add(new ContactInfo { Type = ContactType.Address, Value = "Адрес 1" });
        student.Contacts.Add(new ContactInfo { Type = ContactType.Address, Value = "Адрес 2" });
        await repo.UpdateAsync(student);
        repo.ChangeTrackerClear();
        Assert.Equal(4, (await repo.GetByIdAsync(student.Id))!.Contacts.Count);
    }
}
