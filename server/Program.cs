var builder = WebApplication.CreateBuilder(args);
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy.AllowAnyHeader().AllowAnyMethod().AllowAnyOrigin()));
var app = builder.Build();
app.UseCors();

var roles = new[]
{
    new Role("role-owner", "Owner", new[] { "settings:update", "billing:update", "members:invite" }),
    new Role("role-viewer", "Viewer", new[] { "settings:read" })
};
var settings = new List<AppSetting>
{
    new("sso_required", false, 1),
    new("invoice_email", "billing@example.com", 3),
    new("data_retention_days", 365, 2)
};
var audit = new List<AuditEvent>();

app.MapGet("/api/roles", () => Results.Ok(roles));
app.MapGet("/api/settings", () => Results.Ok(settings));
app.MapPatch("/api/settings/{key}", (string key, UpdateSetting input, HttpRequest request) =>
{
    if (!IsAllowed(request, "settings:update")) return Results.Forbid();
    var setting = settings.FirstOrDefault(item => item.Key == key);
    if (setting is null) return Results.NotFound();
    var previous = setting.Value;
    setting.Value = input.Value;
    setting.Version += 1;
    audit.Add(new("aud-" + Guid.NewGuid().ToString("N"), "user-owner", "setting.updated", new { key, previous, next = input.Value }, DateTimeOffset.UtcNow));
    return Results.Ok(setting);
});

app.MapGet("/api/permissions/check", (string action, HttpRequest request) => Results.Ok(new { action, allowed = IsAllowed(request, action) }));
app.MapGet("/api/audit", () => Results.Ok(audit));
app.Run();

bool IsAllowed(HttpRequest request, string action)
{
    var roleName = request.Headers["x-role"].FirstOrDefault() ?? "Owner";
    return roles.Any(role => role.Name == roleName && role.Permissions.Contains(action));
}

record Role(string Id, string Name, string[] Permissions);
class AppSetting(string key, object? value, int version)
{
    public string Key { get; } = key;
    public object? Value { get; set; } = value;
    public int Version { get; set; } = version;
}
record UpdateSetting(object? Value);
record AuditEvent(string Id, string ActorId, string Action, object Payload, DateTimeOffset CreatedAt);
