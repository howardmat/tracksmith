namespace Tracksmith.App.ViewModels;

/// <summary>Where the main screen is in its flow. Commands enable and disable from this one value.</summary>
public enum MainWindowState
{
    /// <summary>Nothing scanned yet, or the last scan failed or was cancelled.</summary>
    Idle,

    /// <summary>A scan is running.</summary>
    Scanning,

    /// <summary>The scan found no audio files.</summary>
    NoFiles,

    /// <summary>Audio files are loaded and no up-to-date preview exists.</summary>
    Scanned,

    /// <summary>A preview of the plan is showing and is current.</summary>
    Previewed,

    /// <summary>The user is confirming the rename. Used from Phase 6.</summary>
    Confirming,

    /// <summary>The rename is running. Used from Phase 6.</summary>
    Renaming,

    /// <summary>The rename has finished and results are showing. Used from Phase 6.</summary>
    Completed,
}
