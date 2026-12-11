using System.Net.Sockets;
using System.Text;

namespace _18._11._26_client_CrossPlatform;

/// <summary>
/// TCP-клиент чата. Знает только про протокол (построчный обмен UTF-8)
/// и не зависит от пользовательского интерфейса.
/// </summary>
public sealed class ChatClient
{
    private readonly SemaphoreSlim _sendLock = new(1, 1);
    private TcpClient? _tcp;
    private NetworkStream? _stream;
    private CancellationTokenSource? _cts;
    private bool _closing;

    public event Action<string>? LineReceived;
    public event Action<string>? StatusChanged;
    public event Action? Disconnected;

    public bool IsConnected
    {
        get
        {
            try { return _tcp?.Connected == true && _stream is not null; }
            catch { return false; }
        }
    }

    /// <summary>Подключается к первому доступному хосту из списка (host1;host2;...).</summary>
    public async Task<bool> ConnectAsync(string hostInput, int port, CancellationToken token = default)
    {
        Disconnect();

        var hosts = (hostInput ?? string.Empty)
            .Split(new[] { ',', ';', ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (hosts.Length == 0)
        {
            StatusChanged?.Invoke("Не указан адрес сервера");
            return false;
        }

        foreach (var host in hosts)
        {
            if (token.IsCancellationRequested) return false;

            StatusChanged?.Invoke($"Подключение к {host}:{port}…");
            AppLog.Info("net", $"Connecting to {host}:{port}");
            var tcp = new TcpClient();
            try
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
                timeout.CancelAfter(TimeSpan.FromSeconds(8));

                await tcp.ConnectAsync(host, port, timeout.Token);

                _tcp = tcp;
                _stream = tcp.GetStream();
                _cts = new CancellationTokenSource();
                _closing = false;

                StatusChanged?.Invoke($"Подключено · {host}:{port}");
                AppLog.Info("net", $"Connected to {host}:{port}");
                var stream = _stream;
                var tcpRef = _tcp;
                var ct = _cts.Token;
                _ = Task.Run(() => ReceiveLoopAsync(tcpRef!, stream, ct));
                return true;
            }
            catch (Exception ex)
            {
                tcp.Dispose();
                StatusChanged?.Invoke($"Не удалось подключиться к {host}:{port}");
                AppLog.Error("net", $"Connection failed: {host}:{port}", ex);
            }
        }

        return false;
    }

    public async Task SendAsync(string text)
    {
        var stream = _stream ?? throw new InvalidOperationException("Нет активного соединения");
        string safe = text.Replace('\r', ' ').Replace('\n', ' ').Trim();
        if (safe.Length == 0) return;

        AppLog.Debug("net", "OUT " + safe);
        byte[] data = Encoding.UTF8.GetBytes(safe + "\n");
        await _sendLock.WaitAsync();
        try
        {
            await stream.WriteAsync(data);
            await stream.FlushAsync();
        }
        finally
        {
            _sendLock.Release();
        }
    }

    public void Disconnect()
    {
        if (_tcp is not null) AppLog.Info("net", "Disconnect requested");
        _closing = true;
        try { _cts?.Cancel(); } catch { }
        try { _stream?.Close(); } catch { }
        try { _tcp?.Close(); } catch { }
        _stream = null;
        _tcp = null;
    }

    private async Task ReceiveLoopAsync(TcpClient tcp, NetworkStream stream, CancellationToken token)
    {
        var decoder = Encoding.UTF8.GetDecoder();
        var buffer = new byte[4096];
        var pending = new StringBuilder();
        bool remoteClosed = false;

        try
        {
            while (!token.IsCancellationRequested)
            {
                int read = await stream.ReadAsync(buffer.AsMemory(0, buffer.Length), token);
                if (read == 0)
                {
                    remoteClosed = true;
                    break;
                }

                int charCount = decoder.GetCharCount(buffer, 0, read);
                var chars = new char[charCount];
                decoder.GetChars(buffer, 0, read, chars, 0, false);
                pending.Append(chars);

                string content = pending.ToString();
                int start = 0;
                int idx;
                while ((idx = content.IndexOf('\n', start)) >= 0)
                {
                    string line = content.Substring(start, idx - start).TrimEnd('\r');
                    if (line.Length > 0)
                    {
                        AppLog.Debug("net", "IN " + line);
                        LineReceived?.Invoke(line);
                    }
                    start = idx + 1;
                }
                if (start > 0) pending.Remove(0, start);
            }
        }
        catch (OperationCanceledException) { }
        catch (IOException ex) { remoteClosed = true; AppLog.Warn("net", "IO channel closed: " + ex.Message); }
        catch (ObjectDisposedException) { }
        catch (Exception ex) { remoteClosed = true; AppLog.Error("net", "Receive loop failed", ex); }
        finally
        {
            bool isActive = ReferenceEquals(_stream, stream);
            if (!_closing && remoteClosed && isActive)
            {
                _closing = true;
                try { _cts?.Cancel(); } catch { }
                try { stream.Close(); } catch { }
                try { tcp.Close(); } catch { }
                if (ReferenceEquals(_stream, stream)) _stream = null;
                if (ReferenceEquals(_tcp, tcp)) _tcp = null;
                Disconnected?.Invoke();
            }
        }
    }
}
