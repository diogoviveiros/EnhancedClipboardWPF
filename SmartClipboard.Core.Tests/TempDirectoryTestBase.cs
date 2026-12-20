namespace SmartClipboard.Core.Tests;

/// <summary>Base class providing an isolated temp directory per test.</summary>
public abstract class TempDirectoryTestBase : IDisposable
{
    protected string TempDirectory { get; }

    protected TempDirectoryTestBase()
    {
        TempDirectory = Path.Combine(Path.GetTempPath(), $"SmartClipboard.Tests.{Guid.NewGuid():N}");
        Directory.CreateDirectory(TempDirectory);
    }

    protected string TempFilePath(string name = "settings.json") => Path.Combine(TempDirectory, name);

    public void Dispose()
    {
        try
        {
            Directory.Delete(TempDirectory, recursive: true);
        }
        catch (IOException)
        {
            // Best effort cleanup.
        }
    }
}
