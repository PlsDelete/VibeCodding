var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();
builder.Services.AddSingleton<RequestStore>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.MapPost("/api/requests", (ConsultationRequestCreate request, RequestStore store) =>
{
    var fullName = request.FullName?.Trim();
    var department = request.Department?.Trim();
    var topic = request.Topic?.Trim();
    var priority = request.Priority?.Trim();

    if (string.IsNullOrWhiteSpace(fullName))
    {
        return Results.BadRequest(new { message = "Поле «ФИО» обязательно" });
    }

    if (string.IsNullOrWhiteSpace(department))
    {
        return Results.BadRequest(new { message = "Поле «Отдел» обязательно" });
    }

    if (string.IsNullOrWhiteSpace(topic))
    {
        return Results.BadRequest(new { message = "Поле «Тема обращения» обязательно" });
    }

    if (string.IsNullOrWhiteSpace(priority))
    {
        return Results.BadRequest(new { message = "Поле «Приоритет» обязательно" });
    }

    var validPriorities = new[] { "низкий", "средний", "высокий" };
    if (!validPriorities.Contains(priority, StringComparer.OrdinalIgnoreCase))
    {
        return Results.BadRequest(new { message = "Некорректный приоритет" });
    }

    var created = store.Add(new ConsultationRequestCreate
    {
        FullName = fullName,
        Department = department,
        Topic = topic,
        Priority = priority
    });

    return Results.Created($"/api/requests/{created.Id}", created);
});

app.MapGet("/api/requests", (RequestStore store) => Results.Ok(store.GetAll()));

app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));

app.MapRazorPages();

app.Run();

public class ConsultationRequestCreate
{
    public string FullName { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string Topic { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
}

public class ConsultationRequest
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string Topic { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
}

public class RequestStore
{
    private readonly List<ConsultationRequest> _requests = [];
    private int _nextId = 1;
    private readonly object _sync = new();

    public ConsultationRequest Add(ConsultationRequestCreate request)
    {
        lock (_sync)
        {
            var item = new ConsultationRequest
            {
                Id = _nextId++,
                FullName = request.FullName.Trim(),
                Department = request.Department.Trim(),
                Topic = request.Topic.Trim(),
                Priority = request.Priority.Trim().ToLowerInvariant(),
                CreatedAtUtc = DateTime.UtcNow
            };

            _requests.Add(item);
            return item;
        }
    }

    public IReadOnlyList<ConsultationRequest> GetAll()
    {
        lock (_sync)
        {
            return _requests
                .OrderByDescending(x => x.CreatedAtUtc)
                .ToList();
        }
    }
}
