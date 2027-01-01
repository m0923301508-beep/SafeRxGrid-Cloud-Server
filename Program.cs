using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddCors(opt => opt.AddDefaultPolicy(p => p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));
var app = builder.Build();
app.UseCors();

string dataDir = Path.Combine(app.Environment.ContentRootPath, "CloudData");
Directory.CreateDirectory(dataDir);
string rulesFile = Path.Combine(dataDir, "cyp_rules_v3.json");
string patientsFile = Path.Combine(dataDir, "patients_cloud.json");

app.MapGet("/api/sync/rules", () =>
{
    if (!File.Exists(rulesFile))
    {
        var payload = new
        {
            Version = "2027.01-V3.5-Cloud",
            UpdatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            ExtraRules = new[]
            {
                new {
                    WesternDrug = "Rosuvastatin (冠脂妥降血脂藥)",
                    HerbName = "紅麴",
                    ActiveCompound = "Monacolin K",
                    Enzyme = "CYP3A4 / OATP1B1",
                    Mechanism = "藥效重複疊加與肝臟轉運蛋白抑制",
                    EvidenceLevel = "Level A（臨床指引禁忌）",
                    IsHighRisk = true,
                    ClinicalAdvice = "併用降血脂 Statin 類藥物極易誘發橫紋肌溶解症，應立即停用紅麴並監測 CK 值",
                    SafeAlternativeHerb = "麥門冬",
                    AlternativeReason = "心血管保養改用滋陰麥門冬，無 HMG-CoA 疊加毒性",
                    Pmid = "PMID: 22190234"
                },
                new {
                    WesternDrug = "Clopidogrel (保栓通抗血小板藥)",
                    HerbName = "銀杏葉",
                    ActiveCompound = "銀杏內酯 B (Ginkgolide B)",
                    Enzyme = "PAF 受體 / CYP2C19",
                    Mechanism = "抗血小板凝集藥效疊加",
                    EvidenceLevel = "Level A（系統性回顧實證）",
                    IsHighRisk = true,
                    ClinicalAdvice = "併用抗血小板藥顯著增加出血風險，建議停用銀杏葉保健品",
                    SafeAlternativeHerb = "天麻鉤藤飲",
                    AlternativeReason = "改由醫師評估平肝熄風方劑，避免出血傾向疊加",
                    Pmid = "PMID: 15990657"
                }
            }
        };
        File.WriteAllText(rulesFile, JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true }));
    }
    return Results.Content(File.ReadAllText(rulesFile), "application/json");
});

app.MapPost("/api/sync/patients", async (HttpRequest req) =>
{
    using var reader = new StreamReader(req.Body);
    string body = await reader.ReadToEndAsync();
    if (!string.IsNullOrWhiteSpace(body) && body != "[]")
        await File.WriteAllTextAsync(patientsFile, body);
    string latest = File.Exists(patientsFile) ? await File.ReadAllTextAsync(patientsFile) : "[]";
    return Results.Content(latest, "application/json");
});

var port = Environment.GetEnvironmentVariable("PORT") ?? "5280";
app.Run("http://0.0.0:" + port);