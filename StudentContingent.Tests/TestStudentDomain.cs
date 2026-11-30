using StudentContingent.Domain.Model;

namespace StudentContingent.Tests;

//проверка правил модели, без базы данных
public class TestStudentDomain
{
    //статус + событие -> можно или нельзя
    [Theory]
    [InlineData(StudentStatus.NotEnrolled, MovementType.Enrollment, true)]
    [InlineData(StudentStatus.NotEnrolled, MovementType.GroupTransfer, false)]
    [InlineData(StudentStatus.Studying, MovementType.GroupTransfer, true)]
    [InlineData(StudentStatus.Studying, MovementType.AcademicLeave, true)]
    [InlineData(StudentStatus.Studying, MovementType.Reinstatement, false)]
    [InlineData(StudentStatus.AcademicLeave, MovementType.ReturnFromLeave, true)]
    [InlineData(StudentStatus.AcademicLeave, MovementType.GroupTransfer, false)]
    [InlineData(StudentStatus.Expelled, MovementType.Reinstatement, true)]
    [InlineData(StudentStatus.Expelled, MovementType.GroupTransfer, false)]
    [InlineData(StudentStatus.Graduated, MovementType.Reinstatement, false)]
    public void TestCanApply(StudentStatus status, MovementType type, bool expected)
    {
        var student = new Student { Status = status };

        Assert.Equal(expected, student.CanApply(type));
    }

    [Fact]
    public void TestApplyGroupTransfer()
    {
        var programId = Guid.NewGuid();
        var groupA = new StudyGroup { Id = Guid.NewGuid(), Course = 2, StudyProgramId = programId };
        var groupB = new StudyGroup { Id = Guid.NewGuid(), Course = 2, StudyProgramId = programId };
        var student = new Student { Id = Guid.NewGuid(), Status = StudentStatus.Studying, StudyGroupId = groupA.Id, StudyGroup = groupA };
        var movement = new MovementEvent { EffectiveDate = new DateTime(2026, 10, 1), EventType = MovementType.GroupTransfer, ToGroupId = groupB.Id };

        student.Apply(movement, groupB);

        Assert.Equal(groupB.Id, student.StudyGroupId);
        Assert.Equal(groupA.Id, movement.FromGroupId);
        Assert.Equal(student.Id, movement.StudentId);
        Assert.Single(student.MovementEvents);
    }

    [Fact]
    public void TestTransferToSameGroupIsRejected()
    {
        var groupA = Guid.NewGuid();
        var student = new Student { Status = StudentStatus.Studying, StudyGroupId = groupA };

        Assert.Throws<InvalidOperationException>(() =>
            student.Apply(new MovementEvent { EffectiveDate = new DateTime(2026, 10, 1), EventType = MovementType.GroupTransfer, ToGroupId = groupA }));
    }

    [Fact]
    public void TestEnrollmentWithoutGroupIsRejected()
    {
        var student = new Student();

        Assert.Throws<InvalidOperationException>(() =>
            student.Apply(new MovementEvent { EffectiveDate = new DateTime(2026, 10, 1), EventType = MovementType.Enrollment }));
        Assert.Equal(StudentStatus.NotEnrolled, student.Status);
        Assert.Empty(student.MovementEvents);
    }

    [Fact]
    public void TestExpulsionClearsGroup()
    {
        var groupA = Guid.NewGuid();
        var student = new Student { Status = StudentStatus.Studying, StudyGroupId = groupA };
        var movement = new MovementEvent { EffectiveDate = new DateTime(2026, 10, 1), EventType = MovementType.Expulsion, ToGroupId = Guid.NewGuid() };

        student.Apply(movement);

        Assert.Equal(StudentStatus.Expelled, student.Status);
        Assert.Null(student.StudyGroupId);
        Assert.Null(movement.ToGroupId);
        Assert.Equal(StudentStatus.Studying, movement.PreviousStatus);
    }
}
