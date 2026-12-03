using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Pr00f;

public class Config
{
    public bool Enabled { get; set; } = false;
    public string PinHash { get; set; } = "";
    public List<string> Tasks { get; set; } = new();
    public bool AiCheck { get; set; } = true;
    public string ApiKey { get; set; } = "";
    public string Model { get; set; } = "gpt-4o-mini";
    public int FreeMinutes { get; set; } = 60;
    public DateTime UnlockedUntil { get; set; } = DateTime.MinValue;
    public bool Autostart { get; set; } = true;
    public int Port { get; set; } = 47800;
    /// "pc" = ganzer PC, "apps" = nur bestimmte Programme (DAWN0)
    public string Mode { get; set; } = "pc";
    public List<string> Apps { get; set; } = new() { "Cubase", "Ableton Live", "FL64", "Bitwig", "reaper", "Studio One" };

    static string Dir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PR00F");
    static string FilePath => Path.Combine(Dir, "config.json");

    public static Config Load()
    {
        try { if (File.Exists(FilePath)) return JsonSerializer.Deserialize<Config>(File.ReadAllText(FilePath)) ?? new(); }
        catch { }
        return new();
    }

    public void Save()
    {
        Directory.CreateDirectory(Dir);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
    }

    public static string Hash(string pin) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("pr00f:" + pin)));
    public bool CheckPin(string pin) => PinHash != "" && PinHash == Hash(pin);
    public bool Locked => Enabled && DateTime.Now >= UnlockedUntil;

    public void Unlock()
    {
        UnlockedUntil = FreeMinutes > 0 ? DateTime.Now.AddMinutes(FreeMinutes) : DateTime.Today.AddDays(1);
        Save();
    }

    public bool IsBlockedApp(string processName)
    {
        var n = processName.ToLowerInvariant();
        return Apps.Any(a =>
        {
            var p = a.Trim().ToLowerInvariant().Replace(".exe", "").TrimEnd('*');
            return p.Length > 0 && n.StartsWith(p);
        });
    }
}
