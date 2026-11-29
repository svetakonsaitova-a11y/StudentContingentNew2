using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using StudentContingent.Domain.Model;

namespace StudentContingent.Tests;

public class TestFieldValidation
{
    [Theory]
    [InlineData("79001234567", "79001234567")]
    [InlineData("89001234567", "89001234567")]
    [InlineData("+7 (900) 123-45-67", "79001234567")]
    public void PhonesAcceptElevenDigitsAndLegacyFormatting(string input, string expected)
    {
        var student = TestHelper.NewStudent("Иванов", "26-0001");
        student.Contacts.Add(new ContactInfo { Type = ContactType.Phone, Value = input });
        student.Representatives.Add(new Representative { FullName = "Иванова Анна", Relationship = "Мать", Phone = input });
        EntityValidation.ValidateStudent(student);
        Assert.Equal(expected, student.Contacts.Single().Value);
        Assert.Equal(expected, student.Representatives.Single().Phone);
    }

    [Theory]
    [InlineData("7900123456")]
    [InlineData("790012345678")]
    [InlineData("19001234567")]
    [InlineData("7900abc4567")]
    [InlineData("７９００１２３４５６７")]
    [InlineData("+7 900 123-45-67 доб. 12")]
    public void InvalidPhonesAreRejectedForStudentsAndRepresentatives(string value)
    {
        var student = TestHelper.NewStudent("Иванов", "26-0001");
        student.Contacts.Add(new ContactInfo { Type = ContactType.Phone, Value = value });
        Assert.Contains("Телефон", Assert.Throws<InvalidOperationException>(() => EntityValidation.ValidateStudent(student)).Message);
        student.Contacts.Clear();
        student.Representatives.Add(new Representative { FullName = "Иванова Анна", Relationship = "Мать", Phone = value });
        Assert.Contains("Телефон представителя", Assert.Throws<InvalidOperationException>(() => EntityValidation.ValidateStudent(student)).Message);
    }

    [Theory]
    [InlineData("260001")]
    [InlineData("26-001")]
    [InlineData("26-00001")]
    [InlineData("AB-0001")]
    [InlineData("26–0001")]
    public void RecordBookHasExactlyTwoDigitsHyphenFourDigits(string value)
    {
        var student = TestHelper.NewStudent("Иванов", value);
        Assert.Contains("зачётной", Assert.Throws<InvalidOperationException>(() => EntityValidation.ValidateStudent(student)).Message);
    }

    [Theory]
    [InlineData("123", "123456")]
    [InlineData("12345", "123456")]
    [InlineData("AB12", "123456")]
    [InlineData("1234", "12345")]
    [InlineData("1234", "1234567")]
    [InlineData("1234", "12345A")]
    public void RussianPassportRequiresFourAndSixDigits(string series, string number)
    {
        var student = TestHelper.NewStudent("Иванов", "26-0001");
        student.IdentityDocuments.Add(Passport(series, number));
        Assert.Contains("паспорта РФ", Assert.Throws<InvalidOperationException>(() => EntityValidation.ValidateStudent(student)).Message);
    }

    [Fact]
    public void PassportLeadingZerosAndForeignDocumentLettersArePreserved()
    {
        var student = TestHelper.NewStudent("Иванов", "26-0001");
        student.IdentityDocuments.Add(Passport("0012", "000123"));
        var foreign = Passport("I-МЮ", "AB-00123");
        foreign.DocumentType = "Иностранный паспорт";
        student.IdentityDocuments.Add(foreign);
        EntityValidation.ValidateStudent(student);
        Assert.Equal("0012", student.IdentityDocuments[0].Series);
        Assert.Equal("000123", student.IdentityDocuments[0].Number);
        Assert.Equal("AB-00123", student.IdentityDocuments[1].Number);
    }

    [Theory]
    [InlineData("м", "М")]
    [InlineData("ж", "Ж")]
    public void GenderUsesOnlyRussianMaleFemaleCodes(string input, string expected)
    {
        var student = TestHelper.NewStudent("Иванов", "26-0001");
        student.Gender = input;
        EntityValidation.ValidateStudent(student);
        Assert.Equal(expected, student.Gender);
    }

    [Theory]
    [InlineData("")]
    [InlineData("M")]
    [InlineData("другое")]
    public void UnknownOrMissingGenderIsRejected(string value)
    {
        var student = TestHelper.NewStudent("Иванов", "26-0001");
        student.Gender = value;
        Assert.Contains("пол", Assert.Throws<InvalidOperationException>(() => EntityValidation.ValidateStudent(student)).Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("О’Коннор", "Ирландия")]
    [InlineData("Салтыков-Щедрин", "Без гражданства")]
    [InlineData("李", "Китай")]
    public void NamesAndCitizenshipSupportOtherCountries(string name, string citizenship)
    {
        var student = TestHelper.NewStudent(name, "26-0001");
        student.MiddleName = "";
        student.Citizenship = citizenship;
        EntityValidation.ValidateStudent(student);
        Assert.Equal(name, student.LastName);
    }

    [Fact]
    public void DigitsInNamesAndCitizenshipAreRejected()
    {
        var student = TestHelper.NewStudent("Иванов123", "26-0001");
        Assert.Throws<InvalidOperationException>(() => EntityValidation.ValidateStudent(student));
        student.LastName = "Иванов";
        student.Citizenship = "123";
        Assert.Throws<InvalidOperationException>(() => EntityValidation.ValidateStudent(student));
    }

    [Fact]
    public void DocumentAndEducationCannotPredateBirth()
    {
        var student = TestHelper.NewStudent("Иванов", "26-0001");
        var document = Passport("1234", "123456");
        document.IssueDate = student.BirthDate.AddDays(-1);
        student.IdentityDocuments.Add(document);
        Assert.Throws<InvalidOperationException>(() => EntityValidation.ValidateStudent(student));
        student.IdentityDocuments.Clear();
        student.PreviousEducations.Add(new PreviousEducation { Level = "Среднее общее", Institution = "Школа",
            DocumentType = "Аттестат", DocumentNumber = "ABC-1", GraduationYear = student.BirthDate.Year - 1 });
        Assert.Throws<InvalidOperationException>(() => EntityValidation.ValidateStudent(student));
    }

    [Fact]
    public async Task InvalidUpdateDoesNotOverwriteStoredCard()
    {
        using var helper = new TestHelper();
        var student = (await helper.StudentRepository.GetByRecordBookNumberAsync("21-0001"))!;
        helper.Context.ChangeTracker.Clear();
        student.IdentityDocuments.Add(Passport("12", "123456"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => helper.StudentRepository.UpdateAsync(student));
        helper.Context.ChangeTracker.Clear();
        var stored = (await helper.StudentRepository.GetByIdAsync(student.Id))!;
        Assert.Empty(stored.IdentityDocuments);
        Assert.Equal(StudentStatus.Studying, stored.Status);
        Assert.Empty(await helper.StudentRepository.GetHistoryAsync(student.Id));
    }

    [Theory]
    [InlineData("Phone", "7900123456")]
    [InlineData("Phone", "790012345678")]
    [InlineData("Phone", "7900abc4567")]
    [InlineData("Email", "not-an-email")]
    public async Task ApiRejectsInvalidContactWithoutCreatingCard(string type, string value)
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/students", new
        {
            LastName = "Иванов", FirstName = "Иван", Gender = "М", BirthDate = "2007-01-01",
            RecordBookNumber = "26-0001", Contacts = new[] { new { Type = type, Value = value } }
        });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty((await client.GetFromJsonAsync<JsonElement[]>("/api/students"))!);
    }

    [Theory]
    [InlineData("26-001", "М", "1234")]
    [InlineData("26-0001", "M", "1234")]
    [InlineData("26-0001", "М", "123")]
    public async Task ApiAlsoEnforcesRecordBookGenderAndPassport(string record, string gender, string series)
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/students", new
        {
            LastName = "Иванов", FirstName = "Иван", Gender = gender, BirthDate = "2007-01-01", RecordBookNumber = record,
            IdentityDocuments = new[] { new { DocumentType = "Паспорт РФ", Series = series, Number = "123456", IssueDate = "2023-01-01", IssuedBy = "МВД" } }
        });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty((await client.GetFromJsonAsync<JsonElement[]>("/api/students"))!);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4.2)]
    [InlineData(10.5)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void ProgramDurationIsFiniteBoundedAndUsesHalfYearSteps(double duration)
    {
        var program = new StudyProgram { Code = "09.03.01", Name = "Информатика", Level = "Бакалавриат",
            StudyForm = "Очная", DurationYears = duration, DepartmentId = Guid.NewGuid() };
        Assert.Throws<InvalidOperationException>(() => EntityValidation.ValidateReference(program));
        program.DurationYears = 4;
        EntityValidation.ValidateReference(program);
    }

    [Fact]
    public void LengthAndOptionalFieldChecksAlsoRunOnServer()
    {
        var student = TestHelper.NewStudent(new string('А', 101), "26-0001");
        Assert.Throws<InvalidOperationException>(() => EntityValidation.ValidateStudent(student));
        student.LastName = "Иванов";
        student.MiddleName = "";
        student.Citizenship = "";
        EntityValidation.ValidateStudent(student);
        var benefit = new BenefitCategory { Name = "Категория", Description = new string('А', 1001) };
        Assert.Throws<InvalidOperationException>(() => EntityValidation.ValidateReference(benefit));
    }

    [Fact]
    public void ProgramCodeRequiresSixDigitsAndTwoDots()
    {
        var program = new StudyProgram { Code = "ABC", Name = "Информатика", Level = "Бакалавриат",
            StudyForm = "Очная", DurationYears = 4, DepartmentId = Guid.NewGuid() };
        Assert.Throws<InvalidOperationException>(() => EntityValidation.ValidateReference(program));
        program.Code = "09.03.01";
        EntityValidation.ValidateReference(program);
    }

    private static IdentityDocument Passport(string series, string number) => new()
    {
        DocumentType = "Паспорт РФ", Series = series, Number = number,
        IssueDate = new DateTime(2023, 1, 1), IssuedBy = "МВД"
    };
}
