using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using StudentContingent.API.Filters;
using StudentContingent.Infrastructure.Data;
using StudentContingent.Infrastructure.Repository;

var builder = WebApplication.CreateBuilder(args);

//контроллеры и обработка ошибок
builder.Services.AddControllers(options =>
    {
        options.Filters.Add<DomainExceptionFilter>();
        //чтобы навигационные свойства не считались обязательными в JSON
        options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
    })
    .AddJsonOptions(options =>
    {
        //не зацикливаться на ссылках группа -> студент -> группа
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
        //enum в JSON словами
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
    });

//swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

//подключение к бд, строка database из appsettings.json
builder.Services.AddDbContext<Context>((services, options) =>
{
    var config = services.GetRequiredService<IConfiguration>();
    var databaseProvider = config["DatabaseProvider"] ?? "SqlServer";
    var connection = config.GetConnectionString("Database");
    if (databaseProvider.Equals("Sqlite", StringComparison.OrdinalIgnoreCase))
        options.UseSqlite(connection);
    else
        options.UseSqlServer(connection);
});

//репозитории
builder.Services.AddScoped<StudentRepository>();
builder.Services.AddScoped<StudyGroupRepository>();
builder.Services.AddScoped<OrderRepository>();
builder.Services.AddScoped(typeof(ReferenceRepository<>));

//cors для адресов интерфейса
var clientOrigins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? Array.Empty<string>();
builder.Services.AddCors(options =>
    options.AddPolicy("Client", policy => policy
        .WithOrigins(clientOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseCors("Client");

//создание sqlite-базы по настройке
if (app.Configuration["DatabaseProvider"]?.Equals("Sqlite", StringComparison.OrdinalIgnoreCase) == true
    && app.Configuration.GetValue<bool>("InitializeDatabase"))
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<Context>().Database.EnsureCreated();
}

app.MapControllers();

app.Run();

public partial class Program { }
