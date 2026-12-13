namespace ZorkDotNet.Game;

/// <summary>
/// Writes to a TextWriter and, while there is one, to a second (the script file, which SCRIPT and UNSCRIPT open and
/// close in the middle of a turn).
/// </summary>
public sealed class TeeWriter : TextWriter
{
    private readonly TextWriter _first;
    private readonly Func<TextWriter?> _second;

    public override System.Text.Encoding Encoding => _first.Encoding;

    public TeeWriter(TextWriter first, Func<TextWriter?> second)
    {
        _first = first;
        _second = second;
    }

    public override void Write(char value)
    {
        _first.Write(value);
        _second()?.Write(value);
    }

    public override void Write(string? value)
    {
        _first.Write(value);
        _second()?.Write(value);
    }

    public override void WriteLine(string? value)
    {
        _first.WriteLine(value);
        _second()?.WriteLine(value);
    }

    public override void Flush()
    {
        _first.Flush();
        _second()?.Flush();
    }
}
