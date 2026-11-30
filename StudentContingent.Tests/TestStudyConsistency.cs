using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StudentContingent.Domain.Model;
using StudentContingent.Infrastructure.Data;

namespace StudentContingent.Tests;

public class TestStudyConsistency
{
    [Theory]
    [InlineData(MovementType.GroupTransfer, 3, false, false)]
    [InlineData(MovementType.GroupTransfer, 2, true, false)]
    [InlineData(MovementType.GroupTransfer, 2, false, true)]
    [InlineData(MovementType.Graduation, 2, false, false)]
    [InlineData(MovementType.Graduation, 4, false, true)]
    public async Task DirectApiEnforcesCourseAndProgramRules(
        MovementType type, int course, bool differentProgram, bool accepted)
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        Guid studentId, sourceId, targetId, orderId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<Context>();
            var department = new Department { Name = "Институт", ShortName = "И", Type = "Институт" };
            var program = new StudyProgram { Name = "ИВТ", Code = "09.03.01", DurationYears = 4, Department = department };
            var targetProgram = differentProgram
                ? new StudyProgram { Name = "ПИ", Code = "09.03.04", DurationYears = 4, Department = department }
                : program;
            var source = new StudyGroup { Number = "ИВТ-21", Course = type == MovementType.Graduation ? course : 2,
                EnrollmentYear = 2025, StudyProgram = program };
            var target = new StudyGroup { Number = "ИВТ-22", Course = course, EnrollmentYear = 2025, StudyProgram = targetProgram };
            var student = TestHelper.NewStudent("Петров", "26-0701");
            student.Status = StudentStatus.Studying;
            student.StudyGroup = source;
            var order = new Order { Number = "70-ст", Date = new DateTime(2026, 9, 1),
                OrderType = OrderRules.TypeFor(type), SignedBy = "Ректор" };
            db.AddRange(student, target, order);
            await db.SaveChangesAsync();
            studentId = student.Id; sourceId = source.Id; targetId = target.Id; orderId = order.Id;
        }

        using var response = await client.PostAsJsonAsync($"/api/students/{studentId}/movements", new
        { OrderId = orderId, EventType = type.ToString(), EffectiveDate = "2026-10-01", ToGroupId = targetId });
        Assert.Equal(accepted ? HttpStatusCode.NoContent : HttpStatusCode.BadRequest, response.StatusCode);
        using var verification = factory.Services.CreateScope();
        var saved = await verification.ServiceProvider.GetRequiredService<Context>().Students
            .Include(s => s.MovementEvents).SingleAsync(s => s.Id == studentId);
        Assert.Equal(accepted && type == MovementType.Graduation ? StudentStatus.Graduated : StudentStatus.Studying, saved.Status);
        Assert.Equal(accepted ? type == MovementType.Graduation ? (Guid?)null : targetId : sourceId, saved.StudyGroupId);
        Assert.Equal(accepted ? 1 : 0, saved.MovementEvents.Count);
    }

    [Theory]
    [InlineData(4, 4.5, false)]
    [InlineData(5, 4.5, true)]
    [InlineData(3, 2, false)]
    public void GraduationRequiresExactlyTheFinalCourse(int course, double duration, bool accepted)
    {
        var group = new StudyGroup { Id = Guid.NewGuid(), Course = course,
            StudyProgram = new StudyProgram { DurationYears = duration } };
        var student = new Student { Status = StudentStatus.Studying, StudyGroup = group, StudyGroupId = group.Id };
        var movement = new MovementEvent { EventType = MovementType.Graduation, EffectiveDate = new DateTime(2026, 10, 1) };
        if (accepted)
        {
            student.Apply(movement);
            Assert.Equal(StudentStatus.Graduated, student.Status);
            Assert.Null(student.StudyGroupId);
            Assert.Single(student.MovementEvents);
        }
        else
        {
            Assert.Throws<InvalidOperationException>(() => student.Apply(movement));
            Assert.Equal(StudentStatus.Studying, student.Status);
            Assert.Equal(group.Id, student.StudyGroupId);
            Assert.Empty(student.MovementEvents);
        }
    }

    [Fact]
    public void GraduationWithoutProgramCannotBypassTheRule()
    {
        var group = new StudyGroup { Id = Guid.NewGuid(), Course = 4 };
        var student = new Student { Status = StudentStatus.Studying, StudyGroup = group, StudyGroupId = group.Id };
        Assert.Throws<InvalidOperationException>(() => student.Apply(new MovementEvent
        { EventType = MovementType.Graduation, EffectiveDate = new DateTime(2026, 10, 1) }));
        Assert.Empty(student.MovementEvents);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void GroupTransferRequiresBothGroups(bool missingCurrentGroup)
    {
        var source = new StudyGroup { Id = Guid.NewGuid(), StudyProgramId = Guid.NewGuid(), Course = 2 };
        var target = new StudyGroup { Id = Guid.NewGuid(), StudyProgramId = source.StudyProgramId, Course = 2 };
        var student = new Student { Status = StudentStatus.Studying, StudyGroupId = source.Id,
            StudyGroup = missingCurrentGroup ? null : source };
        Assert.Throws<InvalidOperationException>(() => student.Apply(new MovementEvent
        { EventType = MovementType.GroupTransfer, ToGroupId = target.Id, EffectiveDate = new DateTime(2026, 10, 1) },
            missingCurrentGroup ? target : null));
        Assert.Equal(source.Id, student.StudyGroupId);
        Assert.Empty(student.MovementEvents);
    }

    [Fact]
    public async Task InvalidGraduationRollsBackOtherwiseValidEnrollmentInThePacket()
    {
        using var h = new TestHelper();
        var studying = (await h.StudentRepository.GetAllAsync()).Single();
        var draft = TestHelper.NewStudent("Сидоров", "26-0702");
        await h.StudentRepository.AddAsync(draft);
        await Assert.ThrowsAsync<InvalidOperationException>(() => h.StudentRepository.ApplyMovementsAsync([
            h.Movement(draft.Id, MovementType.Enrollment, h.GroupAId),
            h.Movement(studying.Id, MovementType.Graduation)]));
        Assert.Equal(StudentStatus.NotEnrolled, (await h.StudentRepository.GetByIdAsync(draft.Id))!.Status);
        Assert.Equal(StudentStatus.Studying, (await h.StudentRepository.GetByIdAsync(studying.Id))!.Status);
        Assert.Empty(await h.Context.MovementEvents.ToListAsync());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ApiRejectsDuplicateGroupsOnCreateAndUpdate(bool update)
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        Guid programId, secondId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<Context>();
            var program = new StudyProgram { Name = "ИВТ", Code = "09.03.01", DurationYears = 4,
                Department = new Department { Name = "Институт", ShortName = "И", Type = "Институт" } };
            var first = new StudyGroup { Number = "ИВТ-21", Course = 2, EnrollmentYear = 2025, StudyProgram = program };
            var second = new StudyGroup { Number = "ИВТ-22", Course = 2, EnrollmentYear = 2025, StudyProgram = program };
            db.AddRange(first, second); await db.SaveChangesAsync();
            programId = program.Id; secondId = second.Id;
        }
        var body = new { Id = update ? secondId : Guid.Empty, Number = " ИВТ-21 ", Course = 2,
            EnrollmentYear = 2025, StudyProgramId = programId };
        using var response = update ? await client.PutAsJsonAsync($"/api/groups/{secondId}", body)
            : await client.PostAsJsonAsync("/api/groups", body);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var verification = factory.Services.CreateScope();
        var groups = await verification.ServiceProvider.GetRequiredService<Context>().StudyGroups.OrderBy(g => g.Number).ToListAsync();
        Assert.Equal(new[] { "ИВТ-21", "ИВТ-22" }, groups.Select(g => g.Number));
    }

    [Fact]
    public async Task SavingTheSameGroupIsAllowed()
    {
        using var h = new TestHelper();
        var group = await h.Context.StudyGroups.AsNoTracking().SingleAsync(g => g.Id == h.GroupAId);
        Assert.True(await h.StudyGroupRepository.UpdateAsync(group));
        Assert.Equal(2, await h.Context.StudyGroups.CountAsync());
    }

    [Theory]
    [InlineData(1, 2025, false)]
    [InlineData(2, 2024, false)]
    [InlineData(2, 2025, true)]
    public async Task SameNumberWithDifferentCourseCohortOrProgramIsAllowed(int course, int year, bool otherProgram)
    {
        using var h = new TestHelper();
        var source = await h.Context.StudyGroups.AsNoTracking().SingleAsync(g => g.Id == h.GroupAId);
        var programId = source.StudyProgramId;
        if (otherProgram)
        {
            var original = await h.Context.StudyPrograms.AsNoTracking().SingleAsync(p => p.Id == programId);
            var program = new StudyProgram { Code = "09.03.04", Name = "Программная инженерия", DurationYears = 4,
                DepartmentId = original.DepartmentId };
            h.Context.Add(program); await h.Context.SaveChangesAsync(); programId = program.Id;
        }
        await h.StudyGroupRepository.AddAsync(new StudyGroup { Number = source.Number, Course = course,
            EnrollmentYear = year, StudyProgramId = programId });
        Assert.Equal(3, await h.Context.StudyGroups.CountAsync());
    }
}
