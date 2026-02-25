using System.Text.Json;
using System.Text.RegularExpressions;

var builder = WebApplication.CreateBuilder(args);
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.IncludeFields = true;
    options.SerializerOptions.PropertyNamingPolicy = null;
    options.SerializerOptions.DictionaryKeyPolicy = null;
});
builder.Services.AddSingleton<SaveStore>();

var app = builder.Build();

app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));

app.MapGet("/api/time", () =>
{
    return Results.Ok(new { utcUnixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds() });
});

app.MapPost("/api/save/{saveId}", async (string saveId, HttpRequest request, SaveStore store) =>
{
    saveId = SaveStore.SanitizeSaveId(saveId);
    if (string.IsNullOrWhiteSpace(saveId))
    {
        return Results.BadRequest(new { error = "invalid_save_id" });
    }

    SaveData? payload;
    try
    {
        payload = await JsonSerializer.DeserializeAsync<SaveData>(request.Body, SaveStore.JsonOptions);
    }
    catch (JsonException)
    {
        return Results.BadRequest(new { error = "invalid_json" });
    }

    if (payload == null)
    {
        return Results.BadRequest(new { error = "empty_payload" });
    }

    SaveLogic.EnsureDefaults(payload);

    var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    var record = await store.LoadAsync(saveId) ?? new SaveRecord { SaveId = saveId };
    record.ServerUtcUnixSeconds = now;
    if (record.LastCollectUnixSeconds <= 0)
    {
        record.LastCollectUnixSeconds = now;
    }

    record.Payload = SaveStore.SerializePayload(payload);
    await store.SaveAsync(record);

    var pending = SaveLogic.GetPendingInfo(now, SaveLogic.ResolveLastCollect(record, now));
    payload.idle.retreatSeconds = pending.PendingSeconds;
    payload.idle.lastUtcTicks = 0;

    var response = new SaveResponse
    {
        SaveId = record.SaveId,
        ServerUtcUnixSeconds = now,
        Payload = payload,
        PendingSeconds = pending.PendingSeconds
    };

    return Results.Ok(response);
});

app.MapGet("/api/save/{saveId}", async (string saveId, SaveStore store) =>
{
    saveId = SaveStore.SanitizeSaveId(saveId);
    if (string.IsNullOrWhiteSpace(saveId))
    {
        return Results.BadRequest(new { error = "invalid_save_id" });
    }

    var record = await store.LoadAsync(saveId);
    if (record == null)
    {
        return Results.NotFound();
    }

    var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    var payload = SaveStore.DeserializePayload(record.Payload);
    SaveLogic.EnsureDefaults(payload);

    var lastCollect = SaveLogic.ResolveLastCollect(record, now);
    var pending = SaveLogic.GetPendingInfo(now, lastCollect);
    payload.idle.retreatSeconds = pending.PendingSeconds;
    payload.idle.lastUtcTicks = 0;

    var response = new SaveResponse
    {
        SaveId = record.SaveId,
        ServerUtcUnixSeconds = now,
        Payload = payload,
        PendingSeconds = pending.PendingSeconds
    };

    return Results.Ok(response);
});

app.MapPost("/api/collect/{saveId}", async (string saveId, SaveStore store) =>
{
    saveId = SaveStore.SanitizeSaveId(saveId);
    if (string.IsNullOrWhiteSpace(saveId))
    {
        return Results.BadRequest(new { error = "invalid_save_id" });
    }

    var record = await store.LoadAsync(saveId);
    if (record == null)
    {
        return Results.NotFound();
    }

    var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    var payload = SaveStore.DeserializePayload(record.Payload);
    SaveLogic.EnsureDefaults(payload);

    var lastCollect = SaveLogic.ResolveLastCollect(record, now);
    var pending = SaveLogic.GetPendingInfo(now, lastCollect);
    if (pending.EffectiveSeconds > 0)
    {
        var qiGain = SaveLogic.CalculateQiGain(payload.progression, pending.EffectiveSeconds);
        var stoneGain = SaveLogic.CalculateStoneGain(payload.progression, pending.EffectiveSeconds);

        if (qiGain > 0)
        {
            payload.wallet.qi = (float)Math.Round(payload.wallet.qi + qiGain, 1, MidpointRounding.AwayFromZero);
        }

        if (stoneGain > 0)
        {
            payload.wallet.stone = (float)Math.Round(payload.wallet.stone + stoneGain, 1, MidpointRounding.AwayFromZero);
        }

        var days = pending.EffectiveSeconds / SaveLogic.TickSeconds;
        if (days > 0)
        {
            payload.progression.cultivationDays += days;
        }
    }

    record.LastCollectUnixSeconds = pending.NewLastCollectUnixSeconds;
    record.ServerUtcUnixSeconds = now;
    payload.idle.retreatSeconds = pending.RemainingSeconds;
    payload.idle.lastUtcTicks = 0;
    record.Payload = SaveStore.SerializePayload(payload);
    await store.SaveAsync(record);

    var response = new SaveResponse
    {
        SaveId = record.SaveId,
        ServerUtcUnixSeconds = now,
        Payload = payload,
        PendingSeconds = pending.RemainingSeconds
    };

    return Results.Ok(response);
});

app.Run();

public sealed class SaveStore
{
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        IncludeFields = true
    };

    private static readonly Regex SafePattern = new("[^a-zA-Z0-9_-]", RegexOptions.Compiled);
    private readonly string _basePath;

    public SaveStore(IHostEnvironment env)
    {
        _basePath = Path.Combine(env.ContentRootPath, "Data");
        Directory.CreateDirectory(_basePath);
    }

    public static string SanitizeSaveId(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return string.Empty;
        }

        return SafePattern.Replace(input.Trim(), "_");
    }

    public async Task SaveAsync(SaveRecord record)
    {
        var path = GetPath(record.SaveId);
        var json = JsonSerializer.Serialize(record, JsonOptions);
        await File.WriteAllTextAsync(path, json);
    }

    public async Task<SaveRecord?> LoadAsync(string saveId)
    {
        var path = GetPath(saveId);
        if (!File.Exists(path))
        {
            return null;
        }

        var json = await File.ReadAllTextAsync(path);
        try
        {
            return JsonSerializer.Deserialize<SaveRecord>(json, JsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static SaveData DeserializePayload(JsonElement payload)
    {
        if (payload.ValueKind == JsonValueKind.Undefined || payload.ValueKind == JsonValueKind.Null)
        {
            return new SaveData();
        }

        try
        {
            return JsonSerializer.Deserialize<SaveData>(payload.GetRawText(), JsonOptions) ?? new SaveData();
        }
        catch (JsonException)
        {
            return new SaveData();
        }
    }

    public static JsonElement SerializePayload(SaveData data)
    {
        var json = JsonSerializer.Serialize(data, JsonOptions);
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.Clone();
    }

    private string GetPath(string saveId)
    {
        return Path.Combine(_basePath, saveId + ".json");
    }
}

public sealed class SaveRecord
{
    public string SaveId { get; set; } = "";
    public long ServerUtcUnixSeconds { get; set; }
    public long LastCollectUnixSeconds { get; set; }
    public JsonElement Payload { get; set; }
}

public sealed class SaveResponse
{
    public string SaveId { get; set; } = "";
    public long ServerUtcUnixSeconds { get; set; }
    public SaveData Payload { get; set; } = new();
    public long PendingSeconds { get; set; }
}

public sealed class SaveData
{
    public int version = 1;
    public bool dirty;
    public WalletData wallet = new();
    public ProgressionData progression = new();
    public IdleData idle = new();
    public MartialData martial = new();
    public GongfaData gongfa = new();
}

public sealed class WalletData
{
    public float qi;
    public float stone;
}

public sealed class ProgressionData
{
    public int realmId = 1;
    public int stageIndex = 1;
    public int sublevel = 1;
    public long cultivationDays;
}

public sealed class IdleData
{
    public double retreatSeconds;
    public long lastUtcTicks;
}

public sealed class MartialData
{
    public int level;
}

public sealed class GongfaData
{
    public int[] levels = Array.Empty<int>();
}

public static class SaveLogic
{
    public const long TickSeconds = 5;
    public const long OfflineCapSeconds = 8 * 60 * 60;

    private static readonly long[,] QiBaseTable =
    {
        { 1, 1, 2, 2, 2, 3, 3, 3, 3, 4 },
        { 5, 5, 6, 6, 8, 9, 10, 12, 14, 18 },
        { 20, 24, 29, 35, 40, 45, 50, 55, 60, 68 },
        { 75, 80, 88, 96, 105, 115, 125, 135, 150, 175 },
        { 180, 186, 195, 205, 215, 228, 244, 260, 280, 315 },
        { 330, 350, 370, 390, 410, 435, 460, 485, 520, 580 },
        { 600, 630, 665, 700, 735, 775, 815, 855, 915, 1000 },
        { 1100, 1200, 1300, 1400, 1500, 1750, 1925, 2100, 2350, 2800 },
        { 3000, 3150, 3300, 3500, 3700, 4000, 4300, 4700, 5200, 6000 },
        { 6500, 6500, 6500, 7000, 7000, 7000, 8000, 8000, 8000, 10000 },
    };

    private static readonly long[,] StoneBaseTable =
    {
        { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 },
        { 13, 15, 17, 19, 21, 23, 25, 27, 29, 31 },
        { 39, 42, 45, 48, 51, 54, 57, 60, 63, 66 },
        { 83, 87, 91, 95, 99, 103, 107, 111, 115, 119 },
        { 149, 154, 159, 164, 169, 174, 179, 184, 189, 194 },
        { 243, 249, 255, 261, 267, 273, 279, 285, 291, 297 },
        { 372, 379, 386, 393, 400, 407, 414, 421, 428, 435 },
        { 544, 552, 560, 568, 576, 584, 592, 600, 608, 616 },
        { 770, 779, 788, 797, 806, 815, 824, 833, 842, 851 },
        { 1064, 1074, 1084, 1094, 1104, 1114, 1124, 1134, 1144, 1154 },
    };

    public static void EnsureDefaults(SaveData data)
    {
        data.wallet ??= new WalletData();
        data.progression ??= new ProgressionData();
        data.idle ??= new IdleData();
        data.martial ??= new MartialData();
        data.gongfa ??= new GongfaData();
        data.gongfa.levels ??= Array.Empty<int>();
    }

    public static long ResolveLastCollect(SaveRecord record, long nowSeconds)
    {
        if (record.LastCollectUnixSeconds > 0)
        {
            return record.LastCollectUnixSeconds;
        }

        if (record.ServerUtcUnixSeconds > 0)
        {
            return record.ServerUtcUnixSeconds;
        }

        return nowSeconds;
    }

    public static PendingInfo GetPendingInfo(long nowSeconds, long lastCollectSeconds)
    {
        if (nowSeconds <= 0 || lastCollectSeconds <= 0)
        {
            return new PendingInfo(0, 0, 0, nowSeconds);
        }

        var rawDelta = nowSeconds - lastCollectSeconds;
        if (rawDelta <= 0)
        {
            return new PendingInfo(0, 0, 0, nowSeconds);
        }

        var capped = Math.Min(rawDelta, OfflineCapSeconds);
        var effective = (capped / TickSeconds) * TickSeconds;
        var remaining = capped - effective;
        var newLastCollect = nowSeconds - remaining;
        return new PendingInfo(capped, effective, remaining, newLastCollect);
    }

    public static float CalculateQiGain(ProgressionData progression, long effectiveSeconds)
    {
        return RoundToOne(effectiveSeconds * GetQiPerSecond(progression));
    }

    public static float CalculateStoneGain(ProgressionData progression, long effectiveSeconds)
    {
        return RoundToOne(effectiveSeconds * GetStonePerSecond(progression));
    }

    private static double GetQiPerSecond(ProgressionData progression)
    {
        return GetTableValue(QiBaseTable, progression.stageIndex, progression.sublevel);
    }

    private static double GetStonePerSecond(ProgressionData progression)
    {
        return GetTableValue(StoneBaseTable, progression.stageIndex, progression.sublevel);
    }

    private static long GetTableValue(long[,] table, int stageIndex, int sublevel)
    {
        var stage = Math.Clamp(stageIndex, 1, 10) - 1;
        var level = Math.Clamp(sublevel, 1, 10) - 1;
        return table[stage, level];
    }

    private static float RoundToOne(double value)
    {
        return (float)Math.Round(value, 1, MidpointRounding.AwayFromZero);
    }
}

public readonly struct PendingInfo
{
    public PendingInfo(long pendingSeconds, long effectiveSeconds, long remainingSeconds, long newLastCollectUnixSeconds)
    {
        PendingSeconds = pendingSeconds;
        EffectiveSeconds = effectiveSeconds;
        RemainingSeconds = remainingSeconds;
        NewLastCollectUnixSeconds = newLastCollectUnixSeconds;
    }

    public long PendingSeconds { get; }
    public long EffectiveSeconds { get; }
    public long RemainingSeconds { get; }
    public long NewLastCollectUnixSeconds { get; }
}
