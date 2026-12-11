using System.Diagnostics;
using System.Text.RegularExpressions;

namespace _18._11._26_client_CrossPlatform;

/// <summary>
/// Единая точка служебного логирования. В интерфейс ничего не выводится:
/// события уходят в Debug-консоль и в файл журнала. Секреты маскируются.
/// </summary>
public static class AppLog
{
    private static readonly object Gate = new();
    private static readonly string LogDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PulseChat",
        "logs");

    private static readonly Regex SecretPattern = new(
        @"(?i)(/(?:login|register|passwd|useradd|adduser)\s+\S+)\s+\S+",
        RegexOptions.Compiled);

    public static void Info(string area, string message) => Write("INFO", area, message, null);
    public static void Warn(string area, string message) => Write("WARN", area, message, null);
    public static void Error(string area, string message, Exception? error = null) => Write("ERROR", area, message, error);
    public static void Debug(string area, string message) => Write("DEBUG", area, message, null);

    private static void Write(string level, string area, string message, Exception? error)
    {
        string clean = SecretPattern.Replace(message ?? "", "$1 ****");
        string line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [{level}] [{area}] {clean}";
        if (error is not null) line += Environment.NewLine + error;

        // Debug-консоль видна в IDE / DebugView даже у WinExe.
        System.Diagnostics.Debug.WriteLine(line);
        // При запуске из терминала или после AllocConsole строка попадёт в stdout.
        Console.WriteLine(line);

        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(LogDir);
                File.AppendAllText(Path.Combine(LogDir, $"client-{DateTime.Now:yyyyMMdd}.log"), line + Environment.NewLine);
            }
        }
        catch
        {
            // Логирование не должно ронять клиент.
        }
    }
}
