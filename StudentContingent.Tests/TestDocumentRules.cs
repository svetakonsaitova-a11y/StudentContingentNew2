using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using StudentContingent.Domain.Model;

namespace StudentContingent.Tests;

public class TestDocumentRules
{
    private static IdentityDocument Doc(string type, string series, string number) => new()
    {
        DocumentType = type, Series = series, Number = number,
        IssueDate = new DateTime(2023, 1, 1), IssuedBy = "Учебное подразделение"
    };

    [Theory]
    [InlineData("Заграничный паспорт РФ", "75", "0012345")]
    [InlineData("Загранпаспорт РФ", "75", "0012345")]
    [InlineData("Свидетельство о рождении РФ", "I-МЮ", "000123")]
    [InlineData("Иностранный паспорт", "", "AB00123")]
    [InlineData("Вид на жительство иностранного гражданина", "", "123456789")]
    [InlineData("Иной документ, удостоверяющий личность: Удостоверение беженца", "", "Б-123")]
    public void ValidTypesAcceptTheirOwnFormats(string type, string series, string number)
    {
        var d = Doc(type, series, number);
        DocumentRules.NormalizeAndValidate(d, new DateTime(2007, 1, 1));
        Assert.Equal(series, d.Series);
        Assert.Equal(number, d.Number);
    }

    [Theory]
    [InlineData("7", "1234567")]
    [InlineData("750", "1234567")]
    [InlineData("AB", "1234567")]
    [InlineData("75", "123456")]
    [InlineData("75", "12345678")]
    public void TravelPassportUsesTwoAndSevenDigits(string series, string number)
    {
        var d = Doc(DocumentRules.TravelPassport, series, number);
        Assert.Throws<InvalidOperationException>(() => DocumentRules.NormalizeAndValidate(d, new DateTime(2007, 1, 1)));
    }

    [Theory]
    [InlineData("1234", "123456")]
    [InlineData("I-MY", "123456")]
    [InlineData("I-МЮ", "12345")]
    public void RussianBirthCertificateHasItsOwnSeries(string series, string number)
    {
        var d = Doc(DocumentRules.BirthCertificate, series, number);
        Assert.Throws<InvalidOperationException>(() => DocumentRules.NormalizeAndValidate(d, new DateTime(2007, 1, 1)));
    }

    [Theory]
    [InlineData("Паспарт РФ")]
    [InlineData("Неизвестный")]
    [InlineData("Другой документ: ")]
    [InlineData("Другой документ: Паспорт РФ")]
    [InlineData("Другой документ: Загранпаспорт РФ")]
    public void UnknownTypeAndKnownTypeDisguisedAsOtherAreRejected(string type)
    {
        var d = Doc(type, "", "ABC");
        var errors = DocumentRules.GetErrors(d, new DateTime(2007, 1, 1));
        Assert.Contains(nameof(IdentityDocument.DocumentType), errors.Keys);
        Assert.Throws<InvalidOperationException>(() => DocumentRules.NormalizeAndValidate(d, new DateTime(2007, 1, 1)));
    }

    [Fact]
    public void DuplicateDetectionIncludesLegacyAliasesSpacesAndCase()
    {
        var student = TestHelper.NewStudent("Иванов", "26-0001");
        student.IdentityDocuments.Add(Doc("Паспорт", "00 12", "000 123"));
        student.IdentityDocuments.Add(Doc("паспорт рф", "0012", "000123"));
        Assert.True(DocumentRules.IsDuplicate(student.IdentityDocuments[1], student.IdentityDocuments));
        Assert.Contains(nameof(IdentityDocument.Number), DocumentRules.GetErrors(student.IdentityDocuments[1], student.BirthDate, student.IdentityDocuments).Keys);
        Assert.Contains("повторную", Assert.Throws<InvalidOperationException>(() => EntityValidation.ValidateStudent(student)).Message);
    }

    [Fact]
    public void DifferentDocumentKindsAndDifferentNumbersAreNotDuplicates()
    {
        var student = TestHelper.NewStudent("Иванов", "26-0001");
        student.IdentityDocuments.Add(Doc(DocumentRules.ForeignPassport, "", "AB123"));
        student.IdentityDocuments.Add(Doc(DocumentRules.ForeignPassport, "", "AB124"));
        student.IdentityDocuments.Add(Doc(DocumentRules.ForeignResidencePermit, "", "AB123"));
        EntityValidation.ValidateStudent(student);
        Assert.All(student.IdentityDocuments, d => Assert.False(DocumentRules.IsDuplicate(d, student.IdentityDocuments)));
    }

    [Fact]
    public void FieldErrorsDoNotMutateTheDocumentDuringRendering()
    {
        var d = Doc("Паспорт", "00 12", "000 123");
        Assert.Empty(DocumentRules.GetErrors(d, new DateTime(2007, 1, 1)));
        Assert.Equal("Паспорт", d.DocumentType);
        Assert.Equal("00 12", d.Series);
        Assert.Equal("000 123", d.Number);
    }

    [Theory]
    [InlineData("Паспарт РФ", "1234", "123456", false)]
    [InlineData("Заграничный паспорт РФ", "7", "1234567", false)]
    [InlineData("Паспорт РФ", "1234", "123456", true)]
    public async Task ApiRejectsInvalidAndDuplicateDocuments(string type, string series, string number, bool duplicate)
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var document = new { DocumentType = type, Series = series, Number = number, IssueDate = "2023-01-01", IssuedBy = "Учебное МВД" };
        var response = await client.PostAsJsonAsync("/api/students", new
        {
            LastName = "Иванов", FirstName = "Иван", Gender = "М", BirthDate = "2007-01-01", RecordBookNumber = "26-0001",
            IdentityDocuments = duplicate ? new[] { document, document } : new[] { document }
        });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty((await client.GetFromJsonAsync<JsonElement[]>("/api/students"))!);
    }

    [Fact]
    public async Task SurnameCanChangeAfterExpulsionAndHistorySupportsReinstatement()
    {
        using var helper = new TestHelper();
        var repo = helper.StudentRepository;
        var student = (await repo.GetByRecordBookNumberAsync("21-0001"))!;
        var id = student.Id;
        repo.ChangeTrackerClear();
        await repo.ApplyMovementAsync(helper.Movement(id, MovementType.Expulsion));
        repo.ChangeTrackerClear();
        student = (await repo.GetByIdAsync(id))!;
        repo.ChangeTrackerClear();
        student.LastName = "Петров";
        await repo.UpdateAsync(student);
        repo.ChangeTrackerClear();
        var stored = (await repo.GetByIdAsync(id))!;
        Assert.Equal("Петров", stored.LastName);
        Assert.Equal("21-0001", stored.RecordBookNumber);
        Assert.Equal(StudentStatus.Expelled, stored.Status);
        Assert.Single(await repo.GetHistoryAsync(id));
        await Assert.ThrowsAsync<InvalidOperationException>(() => repo.DeleteAsync(id));
        repo.ChangeTrackerClear();
        await repo.ApplyMovementAsync(helper.Movement(id, MovementType.Reinstatement, helper.GroupAId));
        repo.ChangeTrackerClear();
        Assert.Equal(StudentStatus.Studying, (await repo.GetByIdAsync(id))!.Status);
        Assert.Equal(2, (await repo.GetHistoryAsync(id)).Count);
    }
}
