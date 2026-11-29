using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace StudentContingent.Tests;

public class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _database = Path.Combine(Path.GetTempPath(), $"student-api-{Guid.NewGuid():N}.db");
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["DatabaseProvider"] = "Sqlite", ["InitializeDatabase"] = "true",
            ["ConnectionStrings:Database"] = $"Data Source={_database};Pooling=False"
        }));
    }
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && File.Exists(_database)) File.Delete(_database);
    }
}

public class TestApi
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    { Converters = { new JsonStringEnumConverter() } };

    [Fact]
    public async Task NullChildReturnsBadRequestInsteadOfServerError()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/students", new
        {
            LastName = "Иванов", FirstName = "Иван", BirthDate = "2007-01-01",
            RecordBookNumber = "26-0003", Contacts = new object?[] { null }
        });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task NestedStudentInBenefitRequestIsRejected()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/benefits", new
        { Name = "Категория", Description = "", Students = new[] { new { LastName = "Вложенный", Status = "Studying" } } });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty((await client.GetFromJsonAsync<JsonElement[]>("/api/students"))!);
    }

    [Fact]
    public async Task MissingStudentNamesAreRejected()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/students", new { RecordBookNumber = "EMPTY", BirthDate = "2007-01-01" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task FullCardRoundTripKeepsEducationDocumentsAndRepresentatives()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/students", new
        {
            LastName = "Иванова", FirstName = "Анна", MiddleName = "", BirthDate = "2007-01-01",
            Gender = "Ж", Citizenship = "РФ", RecordBookNumber = "26-0002", FundingBasis = "Budget", IsTargeted = true,
            Contacts = new[] { new { Type = "Email", Value = "anna@example.org", IsPrimary = true } },
            IdentityDocuments = new[] { new { DocumentType = "Паспорт", Series = "1234", Number = "123456", IssueDate = "2023-01-01", IssuedBy = "МВД" } },
            PreviousEducations = new[] { new { Level = "Среднее общее", Institution = "Школа № 1", GraduationYear = 2025, DocumentType = "Аттестат", DocumentNumber = "ABC-1" } },
            Representatives = new[] { new { FullName = "Иванова Елена", Relationship = "Мать", Phone = "+7 900 111-22-33" } },
            BenefitIds = Array.Empty<Guid>()
        }, Json);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<JsonElement>();
        var card = await client.GetFromJsonAsync<JsonElement>($"/api/students/{created.GetProperty("id").GetGuid()}");
        Assert.Equal("Школа № 1", card.GetProperty("previousEducations")[0].GetProperty("institution").GetString());
        Assert.Equal("123456", card.GetProperty("identityDocuments")[0].GetProperty("number").GetString());
        Assert.Equal("Мать", card.GetProperty("representatives")[0].GetProperty("relationship").GetString());
        Assert.True(card.GetProperty("isTargeted").GetBoolean());
    }

    [Fact]
    public async Task DirectStatusAssignmentInRequestIsRejected()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/students", new
        { LastName = "Иванов", FirstName = "Иван", RecordBookNumber = "26-0004", BirthDate = "2007-01-01", Status = "Studying" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
