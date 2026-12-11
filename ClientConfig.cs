using System.Text.Json;

namespace _18._11._26_client_CrossPlatform;

public sealed class ClientConfig
{
    public string Host { get; set; } = "127.0.0.1";
    public int Port { get; set; } = 5000;

    /// <summary>Оформление: dark (чёрная), light (белая), accent (основной цвет).</summary>
    public string Theme { get; set; } = "dark";

    public static string ConfigPath => Path.Combine(Environment.CurrentDirectory, "client_config.json");

    public static ClientConfig Load()
    {
        try
        {
            if (File.Exists(ConfigPath))
            {
                string json = File.ReadAllText(ConfigPath);
                var cfg = JsonSerializer.Deserialize<ClientConfig>(json);
                if (cfg != null) return Normalize(cfg);
            }
        }
        catch { }

        var def = new ClientConfig();
        def.Save();
        return def;
    }

    public void Save()
    {
        try
        {
            var json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(ConfigPath, json);
        }
        catch
        {
            // В GUI-режиме не пишем в консоль: настройки просто останутся в памяти.
        }
    }

    private static ClientConfig Normalize(ClientConfig cfg)
    {
        if (string.IsNullOrWhiteSpace(cfg.Host)) cfg.Host = "127.0.0.1";
        if (cfg.Port <= 0 || cfg.Port > 65535) cfg.Port = 5000;
        return cfg;
    }
}
