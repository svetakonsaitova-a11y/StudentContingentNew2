using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using StudentContingent.Front.Models;
using StudentContingent.Domain.Model;

namespace StudentContingent.Front.Services;

// ошибка от API с текстом из ответа сервера
public class ApiException : Exception
{
    public ApiException(string message) : base(message)
    {
    }
}

// все запросы к API собраны здесь
public class ContingentApi
{
    private static readonly JsonSerializerOptions Options = CreateOptions();
    private readonly HttpClient _http;

    public ContingentApi(HttpClient http)
    {
        _http = http;
    }

    // студенты
    public Task<List<Student>> GetStudentsAsync(string? lastName, Guid? studyGroupId, StudentStatus? status, string? recordBookNumber = null, Guid? studyProgramId = null, int? course = null, FundingBasis? fundingBasis = null)
    {
        var query = new List<string>();
        if (!string.IsNullOrWhiteSpace(lastName))
        {
            query.Add($"lastName={Uri.EscapeDataString(lastName.Trim())}");
        }
        if (studyGroupId is not null)
        {
            query.Add($"studyGroupId={studyGroupId}");
        }
        if (status is not null)
        {
            query.Add($"status={status}");
        }
        if (!string.IsNullOrWhiteSpace(recordBookNumber)) query.Add($"recordBookNumber={Uri.EscapeDataString(recordBookNumber.Trim())}");
        if (studyProgramId is not null) query.Add($"studyProgramId={studyProgramId}");
        if (course is not null) query.Add($"course={course}");
        if (fundingBasis is not null) query.Add($"fundingBasis={fundingBasis}");
        var url = query.Count == 0 ? "api/students" : "api/students?" + string.Join("&", query);
        return GetAsync<List<Student>>(url);
    }

    public Task<Student> GetStudentByRecordBookAsync(string number) => GetAsync<Student>($"api/students/by-record-book/{Uri.EscapeDataString(number)}");

    public Task<Student> GetStudentAsync(Guid id) => GetAsync<Student>($"api/students/{id}");

    public Task<List<MovementEvent>> GetHistoryAsync(Guid id) => GetAsync<List<MovementEvent>>($"api/students/{id}/history");

    public Task<List<SummaryRow>> GetSummaryAsync(Guid? studyProgramId = null) => GetAsync<List<SummaryRow>>("api/students/summary" + (studyProgramId is null ? "" : $"?studyProgramId={studyProgramId}"));

    public Task<Student> CreateStudentAsync(Student student) => PostAsync<object, Student>("api/students", StudentBody(student));

    public Task UpdateStudentAsync(Student student) => SendAsync(HttpMethod.Put, $"api/students/{student.Id}", StudentBody(student));

    public Task DeleteStudentAsync(Guid id) => SendAsync(HttpMethod.Delete, $"api/students/{id}", null);

    public Task ApplyMovementAsync(Guid studentId, MovementRequest request) =>
        SendAsync(HttpMethod.Post, $"api/students/{studentId}/movements", request);

    // группы
    public Task<List<StudyGroup>> GetGroupsAsync() => GetAsync<List<StudyGroup>>("api/groups");

    public Task<StudyGroup> GetGroupAsync(Guid id) => GetAsync<StudyGroup>($"api/groups/{id}");

    public Task<List<Student>> GetGroupStudentsAsync(Guid id) => GetAsync<List<Student>>($"api/groups/{id}/students");

    public Task<StudyGroup> CreateGroupAsync(StudyGroup group) => PostAsync<object, StudyGroup>("api/groups", new { group.Id, group.Number, group.Course, group.EnrollmentYear, group.StudyProgramId, group.CuratorUserId });

    public Task DeleteGroupAsync(Guid id) => SendAsync(HttpMethod.Delete, $"api/groups/{id}", null);

    public Task UpdateGroupAsync(StudyGroup group) => SendAsync(HttpMethod.Put, $"api/groups/{group.Id}",
        new { group.Id, group.Number, group.Course, group.EnrollmentYear, group.StudyProgramId, group.CuratorUserId });

    // приказы
    public Task<List<Order>> GetOrdersAsync() => GetAsync<List<Order>>("api/orders");

    public Task<Order> GetOrderAsync(Guid id) => GetAsync<Order>($"api/orders/{id}");

    public Task<Order> CreateOrderAsync(Order order) => PostAsync<object, Order>("api/orders", new { order.Id, order.Number, order.Date, order.OrderType, order.SignedBy });

    public Task UpdateOrderAsync(Order order) => SendAsync(HttpMethod.Put, $"api/orders/{order.Id}",
        new { order.Id, order.Number, order.Date, order.OrderType, order.SignedBy });

    public Task DeleteOrderAsync(Guid id) => SendAsync(HttpMethod.Delete, $"api/orders/{id}", null);

    // справочники
    public Task<Department> GetDepartmentAsync(Guid id) => GetAsync<Department>($"api/departments/{id}");

    public Task<List<Department>> GetDepartmentsAsync() => GetAsync<List<Department>>("api/departments");

    public Task<Department> CreateDepartmentAsync(Department department) =>
        PostAsync<object, Department>("api/departments", new { department.Id, department.Name, department.ShortName, department.Type });

    public Task UpdateDepartmentAsync(Department d) => SendAsync(HttpMethod.Put, $"api/departments/{d.Id}",
        new { d.Id, d.Name, d.ShortName, d.Type });

    public Task DeleteDepartmentAsync(Guid id) => SendAsync(HttpMethod.Delete, $"api/departments/{id}", null);

    public Task<StudyProgram> GetProgramAsync(Guid id) => GetAsync<StudyProgram>($"api/programs/{id}");

    public Task<List<StudyProgram>> GetProgramsAsync() => GetAsync<List<StudyProgram>>("api/programs");

    public Task<StudyProgram> CreateProgramAsync(StudyProgram program) =>
        PostAsync<object, StudyProgram>("api/programs", new { program.Id, program.Code, program.Name, program.Profile, program.Level, program.StudyForm, program.DurationYears, program.DepartmentId });

    public Task UpdateProgramAsync(StudyProgram p) => SendAsync(HttpMethod.Put, $"api/programs/{p.Id}",
        new { p.Id, p.Code, p.Name, p.Profile, p.Level, p.StudyForm, p.DurationYears, p.DepartmentId });

    public Task DeleteProgramAsync(Guid id) => SendAsync(HttpMethod.Delete, $"api/programs/{id}", null);

    public Task<BenefitCategory> GetBenefitAsync(Guid id) => GetAsync<BenefitCategory>($"api/benefits/{id}");

    public Task<List<BenefitCategory>> GetBenefitsAsync() => GetAsync<List<BenefitCategory>>("api/benefits");
    public Task<BenefitCategory> CreateBenefitAsync(BenefitCategory b) =>
        PostAsync<object, BenefitCategory>("api/benefits", new { b.Id, b.Name, b.Description });
    public Task UpdateBenefitAsync(BenefitCategory b) => SendAsync(HttpMethod.Put, $"api/benefits/{b.Id}",
        new { b.Id, b.Name, b.Description });
    public Task DeleteBenefitAsync(Guid id) => SendAsync(HttpMethod.Delete, $"api/benefits/{id}", null);
    public Task ApplyOrderMovementsAsync(Guid orderId, object rows) =>
        SendAsync(HttpMethod.Post, $"api/orders/{orderId}/movements", rows);

    private static object StudentBody(Student s)
    {
        // Те же правила выполняются на сервере; локальная проверка даёт быстрый
        // ответ пользователю и не зависит от HTML-ограничений формы.
        EntityValidation.ValidateStudent(s);
        return new
        {
        s.Id, s.LastName, s.FirstName, s.MiddleName, s.BirthDate, s.Gender, s.Citizenship,
        s.RecordBookNumber, s.FundingBasis, s.IsTargeted,
        Contacts = s.Contacts.Select(c => new { c.Id, c.Type, c.Value, c.IsPrimary }),
        IdentityDocuments = s.IdentityDocuments.Select(d => new { d.Id, d.DocumentType, d.Series, d.Number, d.IssueDate, d.IssuedBy }),
        PreviousEducations = s.PreviousEducations.Select(e => new { e.Id, e.Level, e.Institution, e.GraduationYear, e.DocumentType, e.DocumentNumber }),
        Representatives = s.Representatives.Select(r => new { r.Id, r.FullName, r.Relationship, r.Phone }),
            BenefitIds = s.Benefits.Select(b => b.Id)
        };
    }

    // общие методы для GET / POST / PUT / DELETE
    private async Task<T> GetAsync<T>(string url)
    {
        var response = await _http.GetAsync(url);
        await EnsureSuccessAsync(response);
        return (await response.Content.ReadFromJsonAsync<T>(Options))!;
    }

    private async Task<TResult> PostAsync<TBody, TResult>(string url, TBody body)
    {
        var response = await _http.PostAsJsonAsync(url, body, Options);
        await EnsureSuccessAsync(response);
        return (await response.Content.ReadFromJsonAsync<TResult>(Options))!;
    }

    private async Task SendAsync(HttpMethod method, string url, object? body)
    {
        using var request = new HttpRequestMessage(method, url);
        if (body != null)
        {
            request.Content = JsonContent.Create(body, body.GetType(), options: Options);
        }
        var response = await _http.SendAsync(request);
        await EnsureSuccessAsync(response);
    }

    // если сервер вернул ошибку - достаём текст из ProblemDetails
    private static async Task EnsureSuccessAsync(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var message = $"Ошибка {(int)response.StatusCode}";
        try
        {
            var problem = await response.Content.ReadFromJsonAsync<ProblemInfo>(Options);
            if (!string.IsNullOrWhiteSpace(problem?.Detail))
            {
                message = problem.Detail;
            }
            else if (!string.IsNullOrWhiteSpace(problem?.Title))
            {
                message = problem.Title;
            }
        }
        catch (JsonException)
        {
        }
        catch (NotSupportedException)
        {
        }
        throw new ApiException(message);
    }

    // настройки JSON как на сервере (enum словами)
    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }
}
