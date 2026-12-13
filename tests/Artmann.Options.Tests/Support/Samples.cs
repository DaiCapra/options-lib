namespace Artmann.Options.Tests.Support;

public enum Mode
{
    Small,
    Large,
}

public sealed class Inner
{
    public int depth = 1;
}

public sealed class Sample
{
    public int volume = 5;
    public string name = "a";
    public Mode mode = Mode.Small;
    public List<int> numbers = [];
    public Inner inner = new();
}

public sealed class Renamed
{
    public int loudness = 1;
}

public sealed class FailingFile : IOptionsFile<Sample>
{
    public Sample Load() => new();

    public void Save(Sample value) => throw new IOException("disk full");
}
