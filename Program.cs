using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddCors(opt => opt.AddDefaultPolicy(p => p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));
var app = builder.Build();
app.UseCors();

string dataDir = Path.Combine(app.Environment.ContentRootPath, "CloudData");
Directory.CreateDirectory(dataDir);
string rulesFile = Path.Combine(dataDir, "cyp_rules_v2.json");
string patientsFile = Path.Combine(dataDir, "patients_cloud.json");

app.MapGet("/api/sync/rules", () =>
{
    if (!File.Exists(rulesFile))
    {
        var defaultPayload = new
        {
            Version = "2027.01.01-Cloud-v2.1",
            UpdatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            ExtraRules = new[]
            {
                new {
                    WesternDrug = "Rosuvastatin (冠脂妥降血脂藥)",
                    HerbName = "紅麴 / 丹參",
                    ActiveCompound = "Monacolin K / 丹參酮",
                    Enzyme = "CYP3A4 / OATP1B1",
                    Mechanism = "肝臟代謝競爭抑制與肌病變風險疊加",
                    IsHighRisk = true,
                    ClinicalAdvice = "併用降血脂 Statin 類藥物可能增加肌肉痠痛與肝指數上升風險，建議停用或監測 CK 值",
                    SafeAlternativeHerb = "山楂",
                    AlternativeReason = "消食化積需求可改用單味山楂，避免與 Statin 類藥物產生協同肝肌毒性",
                    Pmid = "PMID: 22190234"
                }
            }
        };
        File.WriteAllText(rulesFile, JsonSerializer.Serialize(defaultPayload, new JsonSerializerOptions { WriteIndented = true }));
    }
    return Results.Content(File.ReadAllText(rulesFile), "application/json");
});

app.MapPost("/api/sync/patients", async (HttpRequest req) =>
{
    using var reader = new StreamReader(req.Body);
    string body = await reader.ReadToEndAsync();
    if (!string.IsNullOrWhiteSpace(body) && body != "[]")
    {
        await File.WriteAllTextAsync(patientsFile, body);
    }
    string latest = File.Exists(patientsFile) ? await File.ReadAllTextAsync(patientsFile) : "[]";
    return Results.Content(latest, "application/json");
});

app.Run("http://127.0.0.1:5280");