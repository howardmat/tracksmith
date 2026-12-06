using Tracksmith.Core;

namespace Tracksmith.App.Tests;

/// <summary>A settings store that keeps everything in memory, so tests never touch the user's app data folder.</summary>
internal sealed class InMemorySettingsStore(AppSettings? initial = null) : ISettingsStore
{
    public AppSettings Current { get; private set; } = initial ?? AppSettings.Default;

    public int SaveCount { get; private set; }

    public AppSettings Load() => Current;

    public void Save(AppSettings settings)
    {
        Current = settings;
        SaveCount++;
    }
}
