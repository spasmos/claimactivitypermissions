using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using System.Text.Json;

namespace ClaimActivityPermissions;

internal sealed class SignWritingProtectionStore
{
    private const string ModDataFolderName = "ModData";
    private const string ModFolderName = "claimactivitypermissions";
    private const string StateFileName = "signwriting.state.json";

    private readonly System.Func<ICoreServerAPI?> serverApi;
    private readonly JsonSerializerOptions jsonOptions = new() { WriteIndented = true };
    private readonly Dictionary<string, ProtectedSignRecord> protectedSigns = new(StringComparer.OrdinalIgnoreCase);
    private SignWritingProtectionData data = new();
    private string stateFilePath = string.Empty;

    public SignWritingProtectionStore(System.Func<ICoreServerAPI?> serverApi)
    {
        this.serverApi = serverApi;
    }

    public void Load()
    {
        ICoreServerAPI? sapi = serverApi();
        if (sapi == null)
        {
            return;
        }

        stateFilePath = GetStateFilePath(sapi);
        if (File.Exists(stateFilePath))
        {
            try
            {
                data = JsonSerializer.Deserialize<SignWritingProtectionData>(File.ReadAllText(stateFilePath), jsonOptions)
                    ?? new SignWritingProtectionData();
            }
            catch (Exception ex)
            {
                sapi.Logger.Warning(
                    "[ClaimActivityPermissions] Could not load SignWriting state from {0}: {1}. Starting with empty state.",
                    stateFilePath,
                    ex.Message);
                data = new SignWritingProtectionData();
            }
        }
        else
        {
            data = new SignWritingProtectionData();
        }

        RebuildIndex();
        Save();
    }

    public bool IsProtected(BlockPos pos)
    {
        return protectedSigns.ContainsKey(GetKey(pos));
    }

    public void Protect(BlockPos pos, IServerPlayer player, string blockCode, string ruleName)
    {
        string key = GetKey(pos);
        ProtectedSignRecord record = new()
        {
            Key = key,
            X = pos.X,
            Y = pos.Y,
            Z = pos.Z,
            OwnerUid = player.PlayerUID,
            OwnerName = player.PlayerName,
            BlockCode = blockCode,
            RuleName = ruleName,
            ProtectedAtUtc = DateTime.UtcNow.ToString("O")
        };

        protectedSigns[key] = record;
        data.ProtectedSigns = protectedSigns.Values
            .OrderBy(sign => sign.X)
            .ThenBy(sign => sign.Y)
            .ThenBy(sign => sign.Z)
            .ToList();
        Save();
    }

    public bool Unprotect(BlockPos pos)
    {
        if (!protectedSigns.Remove(GetKey(pos)))
        {
            return false;
        }

        data.ProtectedSigns = protectedSigns.Values
            .OrderBy(sign => sign.X)
            .ThenBy(sign => sign.Y)
            .ThenBy(sign => sign.Z)
            .ToList();
        Save();
        return true;
    }

    private void RebuildIndex()
    {
        protectedSigns.Clear();
        foreach (ProtectedSignRecord record in data.ProtectedSigns)
        {
            string key = string.IsNullOrWhiteSpace(record.Key)
                ? GetKey(record.X, record.Y, record.Z)
                : record.Key;

            record.Key = key;
            protectedSigns[key] = record;
        }

        data.ProtectedSigns = protectedSigns.Values.ToList();
    }

    private void Save()
    {
        ICoreServerAPI? sapi = serverApi();
        if (sapi == null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(stateFilePath))
        {
            stateFilePath = GetStateFilePath(sapi);
        }

        Directory.CreateDirectory(Path.GetDirectoryName(stateFilePath)!);
        File.WriteAllText(stateFilePath, JsonSerializer.Serialize(data, jsonOptions));
    }

    private static string GetKey(BlockPos pos)
    {
        return GetKey(pos.X, pos.InternalY, pos.Z);
    }

    private static string GetKey(int x, int y, int z)
    {
        return $"{x}:{y}:{z}";
    }

    private static string GetStateFilePath(ICoreServerAPI sapi)
    {
        string savegameIdentifier = sapi.WorldManager.SaveGame.SavegameIdentifier;
        if (string.IsNullOrWhiteSpace(savegameIdentifier))
        {
            savegameIdentifier = "unknown-world";
        }

        string modDataPath = sapi.GetOrCreateDataPath(ModDataFolderName);
        string folder = Path.Combine(modDataPath, savegameIdentifier, ModFolderName);
        Directory.CreateDirectory(folder);
        return Path.Combine(folder, StateFileName);
    }
}

public sealed class SignWritingProtectionData
{
    public List<ProtectedSignRecord> ProtectedSigns { get; set; } = new();
}

public sealed class ProtectedSignRecord
{
    public string Key { get; set; } = string.Empty;

    public int X { get; set; }

    public int Y { get; set; }

    public int Z { get; set; }

    public string OwnerUid { get; set; } = string.Empty;

    public string OwnerName { get; set; } = string.Empty;

    public string BlockCode { get; set; } = string.Empty;

    public string RuleName { get; set; } = string.Empty;

    public string ProtectedAtUtc { get; set; } = string.Empty;
}
