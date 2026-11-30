using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StudentContingent.Domain.Model;
using StudentContingent.Infrastructure.Data;
using StudentContingent.Infrastructure.Repository;

namespace StudentContingent.Tests;

public class TestOrderCompatibility
{
    [Theory]
    [InlineData("О выходе из академического отпуска", MovementType.Enrollment, false)]
    [InlineData("Об отчислении", MovementType.Enrollment, false)]
    [InlineData("О зачислении", MovementType.Expulsion, false)]
    [InlineData("  о   ЗАЧИСЛЕНИИ ", MovementType.Enrollment, true)]
    [InlineData("Зачисление", MovementType.Enrollment, true)]
    [InlineData("О переводе", MovementType.CourseTransfer, true)]
    [InlineData("О переводе", MovementType.GroupTransfer, true)]
    [InlineData("О переводе", MovementType.Enrollment, false)]
    [InlineData("О движении контингента", MovementType.Enrollment, false)]
    [InlineData("О зачислении и отчислении", MovementType.Enrollment, false)]
    public void PurposeMustMatchEventIncludingOldNames(string type, MovementType movement, bool expected)
        => Assert.Equal(expected, OrderRules.CanApply(type, movement));

    [Fact]
    public async Task ReturnFromLeaveOrderCannotEnrollStudent()
    {
        using var h = new TestHelper();
        var student = TestHelper.NewStudent("Петров", "26-0601");
        await h.StudentRepository.AddAsync(student);
        var movement = h.Movement(student.Id, MovementType.Enrollment, h.GroupAId);
        movement.OrderId = h.Movement(student.Id, MovementType.ReturnFromLeave).OrderId;
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => h.StudentRepository.ApplyMovementAsync(movement));
        Assert.Contains("О зачислении", error.Message);
        Assert.Equal(StudentStatus.NotEnrolled, (await h.StudentRepository.GetByIdAsync(student.Id))!.Status);
        Assert.Empty(await h.StudentRepository.GetHistoryAsync(student.Id));
    }

    [Fact]
    public async Task WrongBasisInPacketPreventsEveryOtherwiseValidTransition()
    {
        using var h = new TestHelper();
        var studying = (await h.StudentRepository.GetAllAsync()).Single();
        var draft = TestHelper.NewStudent("Петров", "26-0602");
        await h.StudentRepository.AddAsync(draft);
        var enrollment = h.Movement(draft.Id, MovementType.Enrollment, h.GroupAId);
        var funding = h.Movement(studying.Id, MovementType.FundingChange);
        funding.OrderId = enrollment.OrderId;
        funding.NewFundingBasis = FundingBasis.Contract;
        funding.NewIsTargeted = false;
        await Assert.ThrowsAsync<InvalidOperationException>(() => h.StudentRepository.ApplyMovementsAsync([enrollment, funding]));
        Assert.Equal(StudentStatus.NotEnrolled, (await h.StudentRepository.GetByIdAsync(draft.Id))!.Status);
        Assert.Equal(FundingBasis.Budget, (await h.StudentRepository.GetByIdAsync(studying.Id))!.FundingBasis);
        Assert.Empty(await h.Context.MovementEvents.ToListAsync());
    }

    [Fact]
    public async Task UnknownOldPurposeRemainsReadableButCannotBeUsed()
    {
        using var h = new TestHelper();
        var order = new Order { Number = "старый-тип", Date = new DateTime(2026,9,1), OrderType = "Учебный приказ произвольного вида", SignedBy = "Ректор" };
        h.Context.Orders.Add(order);
        await h.Context.SaveChangesAsync();
        var student = TestHelper.NewStudent("Петров", "26-0603");
        await h.StudentRepository.AddAsync(student);
        var movement = h.Movement(student.Id, MovementType.Enrollment, h.GroupAId);
        movement.OrderId = order.Id;
        await Assert.ThrowsAsync<InvalidOperationException>(() => h.StudentRepository.ApplyMovementAsync(movement));
        Assert.Equal(order.OrderType, (await h.OrderRepository.GetByIdAsync(order.Id))!.OrderType);
        Assert.Empty(await h.StudentRepository.GetHistoryAsync(student.Id));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DirectHttpRequestCannotBypassPurposeCheck(bool packet)
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        Guid studentId, groupId, orderId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<Context>();
            var department = new Department { Name = "ИИТ", ShortName = "ИИТ", Type = "Институт" };
            var program = new StudyProgram { Code = "09.03.01", Name = "ИВТ", Level = "Бакалавриат", StudyForm = "Очная", DurationYears = 4, Department = department };
            var group = new StudyGroup { Number = "ИВТ-11", Course = 1, EnrollmentYear = 2026, StudyProgram = program };
            var student = TestHelper.NewStudent("Петров", "26-0604");
            var order = new Order { Number = "3-ст", Date = new DateTime(2026,9,1), OrderType = "О выходе из академического отпуска", SignedBy = "Ректор" };
            db.AddRange(group, student, order);await db.SaveChangesAsync();
            studentId=student.Id;groupId=group.Id;orderId=order.Id;
        }
        var row = new { StudentId = studentId, OrderId = orderId, EventType = "Enrollment", EffectiveDate = "2026-10-01", ToGroupId = groupId };
        var result = packet
            ? await client.PostAsJsonAsync($"/api/orders/{orderId}/movements", new[] { row })
            : await client.PostAsJsonAsync($"/api/students/{studentId}/movements", row);
        Assert.Equal(HttpStatusCode.BadRequest, result.StatusCode);
        var problem = await result.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Contains("О зачислении", problem!.Detail);
        var saved = await client.GetFromJsonAsync<JsonElement>($"/api/students/{studentId}");
        Assert.Equal("NotEnrolled", saved.GetProperty("status").GetString());
        Assert.Null(saved.GetProperty("studyGroupId").GetString());
        Assert.Empty((await client.GetFromJsonAsync<JsonElement[]>($"/api/students/{studentId}/history"))!);
    }

    [Fact]
    public async Task ApiRejectsArbitraryPurposeOnOrderCreation()
    {
        using var factory = new ApiFactory();using var client = factory.CreateClient();
        var result = await client.PostAsJsonAsync("/api/orders",new { Number="произвольный",Date="2026-09-01",OrderType="Какой-нибудь приказ",SignedBy="Ректор" });
        Assert.Equal(HttpStatusCode.BadRequest,result.StatusCode);
        Assert.Empty((await client.GetFromJsonAsync<JsonElement[]>("/api/orders"))!);
    }
}
