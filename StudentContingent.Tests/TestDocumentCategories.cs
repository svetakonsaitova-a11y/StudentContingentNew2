using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using StudentContingent.Domain.Model;

namespace StudentContingent.Tests;

public class TestDocumentCategories
{
    private static IdentityDocument Doc(string type, string series = "", string number = "123456789") => new()
    {
        DocumentType = type, Series = series, Number = number,
        IssueDate = new DateTime(2023, 1, 1), IssuedBy = "Учебное подразделение"
    };

    [Theory]
    [InlineData(DocumentRules.RussianPassport, DocumentCategory.Identity)]
    [InlineData(DocumentRules.TravelPassport, DocumentCategory.Identity)]
    [InlineData(DocumentRules.ForeignPassport, DocumentCategory.Identity)]
    [InlineData(DocumentRules.TemporaryRussianId, DocumentCategory.Identity)]
    [InlineData(DocumentRules.StatelessResidencePermit, DocumentCategory.Identity)]
    [InlineData(DocumentRules.TemporaryStatelessId, DocumentCategory.Identity)]
    [InlineData(DocumentRules.StatelessTemporaryResidence, DocumentCategory.Identity)]
    [InlineData(DocumentRules.BirthCertificate, DocumentCategory.Supporting)]
    [InlineData(DocumentRules.MarriageCertificate, DocumentCategory.Supporting)]
    [InlineData(DocumentRules.NameChangeCertificate, DocumentCategory.Supporting)]
    [InlineData(DocumentRules.BenefitDocument, DocumentCategory.Supporting)]
    [InlineData(DocumentRules.ForeignResidencePermit, DocumentCategory.Migration)]
    [InlineData(DocumentRules.ResidencePermit, DocumentCategory.Unspecified)]
    [InlineData("Неизвестный старый документ", DocumentCategory.Unspecified)]
    public void CategoryIsDerivedFromTheDocumentKind(string type, DocumentCategory expected)
        => Assert.Equal(expected, Doc(type).Category);

    [Fact]
    public void BirthCertificateStaysSupportingAtAnyAgeAndKeepsItsFormat()
    {
        var d = Doc("Свидетельство о рождении", "I-МЮ", "000123");
        var birthDate = new DateTime(2007, 1, 1);
        DocumentRules.NormalizeAndValidate(d, birthDate);
        Assert.Equal(DocumentCategory.Supporting, d.Category);
        Assert.Equal("000123", d.Number);
        // Учёт подтверждающего документа не запрещает карточки детей до 14 лет.
        d.IssueDate = DateTime.Today;
        DocumentRules.NormalizeAndValidate(d, DateTime.Today.AddYears(-12));
        Assert.Equal(DocumentCategory.Supporting, d.Category);
    }

    [Fact]
    public void LegacyResidencePermitMustExplicitlyIdentifyItsHolder()
    {
        var d = Doc(DocumentRules.ResidencePermit);
        Assert.Equal(DocumentCategory.Unspecified, d.Category);
        var errors = DocumentRules.GetErrors(d, new DateTime(2007, 1, 1));
        Assert.Contains("владельца", errors[nameof(IdentityDocument.DocumentType)]);
        Assert.Equal(DocumentRules.ResidencePermit, d.DocumentType);
        Assert.Throws<InvalidOperationException>(() => DocumentRules.NormalizeAndValidate(d, new DateTime(2007, 1, 1)));
        d.DocumentType = DocumentRules.StatelessResidencePermit;
        DocumentRules.NormalizeAndValidate(d, new DateTime(2007, 1, 1));
        Assert.Equal(DocumentCategory.Identity, d.Category);
        d.DocumentType = DocumentRules.ForeignResidencePermit;
        Assert.Equal(DocumentCategory.Migration, d.Category);
    }

    [Theory]
    [InlineData(DocumentCategory.Identity)]
    [InlineData(DocumentCategory.Supporting)]
    [InlineData(DocumentCategory.Migration)]
    public void CustomDocumentCategoryIsPersistedByItsExplicitKind(DocumentCategory category)
    {
        var d = Doc(DocumentRules.PrefixFor(category) + "Учебный документ");
        DocumentRules.NormalizeAndValidate(d, new DateTime(2007, 1, 1));
        Assert.Equal(category, d.Category);
        Assert.Equal("Учебный документ", DocumentRules.OtherName(d.DocumentType));
    }

    [Fact]
    public void LegacyOtherDocumentRequiresExplicitCategoryWithoutAutomaticRewrite()
    {
        var d = Doc(DocumentRules.OtherPrefix + "Учебный документ");
        Assert.Contains(nameof(IdentityDocument.DocumentType), DocumentRules.GetErrors(d, new DateTime(2007, 1, 1)).Keys);
        Assert.Equal(DocumentRules.OtherPrefix + "Учебный документ", d.DocumentType);
    }

    [Fact]
    public void ReclassifyingTheSamePhysicalDocumentCannotBypassDuplicates()
    {
        var docs = new[] { Doc(DocumentRules.OtherIdentityPrefix + "Документ А"), Doc(DocumentRules.OtherSupportingPrefix + "Документ А") };
        Assert.Throws<InvalidOperationException>(() => DocumentRules.ValidateNoDuplicates(docs));
        var permits = new[] { Doc(DocumentRules.ForeignResidencePermit), Doc(DocumentRules.StatelessResidencePermit) };
        Assert.Throws<InvalidOperationException>(() => DocumentRules.ValidateNoDuplicates(permits));
    }

    [Fact]
    public async Task ExistingTableNeedsNoCategoryColumnAndReturnsAllDocumentKinds()
    {
        using var helper = new TestHelper();
        Assert.Null(helper.Context.Model.FindEntityType(typeof(IdentityDocument))!.FindProperty(nameof(IdentityDocument.Category)));
        var student = (await helper.StudentRepository.GetByRecordBookNumberAsync("21-0001"))!;
        var id = student.Id;
        helper.Context.ChangeTracker.Clear();
        student.IdentityDocuments.Add(Doc(DocumentRules.BirthCertificate, "I-МЮ", "000123"));
        student.IdentityDocuments.Add(Doc(DocumentRules.ForeignResidencePermit));
        await helper.StudentRepository.UpdateAsync(student);
        helper.Context.ChangeTracker.Clear();
        var stored = (await helper.StudentRepository.GetByIdAsync(id))!;
        Assert.Contains(stored.IdentityDocuments, d => d.Category == DocumentCategory.Supporting);
        Assert.Contains(stored.IdentityDocuments, d => d.Category == DocumentCategory.Migration);
        Assert.Equal(StudentStatus.Studying, stored.Status);
    }

    [Fact]
    public async Task ApiReturnsDerivedCategoriesAndRejectsUnspecifiedResidencePermit()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        object Body(string type) => new
        {
            LastName = "Иванова", FirstName = "Анна", Gender = "Ж", BirthDate = "2007-01-01", RecordBookNumber = "26-0001",
            IdentityDocuments = new[] { new { DocumentType = type, Number = "123456789", IssueDate = "2023-01-01", IssuedBy = "Учебное подразделение" } }
        };
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/students", Body(DocumentRules.ResidencePermit))).StatusCode);
        var response = await client.PostAsJsonAsync("/api/students", Body(DocumentRules.StatelessResidencePermit));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var student = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Identity", student.GetProperty("identityDocuments")[0].GetProperty("category").GetString());
    }
}
