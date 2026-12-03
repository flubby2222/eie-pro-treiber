namespace EiePro.WinUsbTest;

/// <summary>Writes every line to the console and to a local log file (logs stay local).</summary>
internal sealed class Log : IDisposable
{
    private readonly object gate = new();
    private readonly StreamWriter file;

    public Log(string path)
    {
        Path = path;
        file = new StreamWriter(path, append: false) { AutoFlush = true };
    }

    public string Path { get; }

    public void Line(string text)
    {
        string line = $"{DateTime.Now:HH:mm:ss.fff} {text}";
        lock (gate)
        {
            Console.WriteLine(line);
            file.WriteLine(line);
        }
    }

    public void Dispose() => file.Dispose();
}
