using System;

public enum PhotoRoomState { Title, Searching, Escaped, Caught }

public sealed class PhotoPuzzleRound
{
    private readonly string exitCode;

    public PhotoRoomState State { get; private set; }
    public int CaptureCount { get; private set; }

    public PhotoPuzzleRound(string exitCode)
    {
        this.exitCode = exitCode;
    }

    public void Begin()
    {
        CaptureCount = 0;
        State = PhotoRoomState.Searching;
    }

    public bool RecordCapture()
    {
        if (State != PhotoRoomState.Searching)
            return false;
        CaptureCount++;
        return true;
    }

    public bool TryUnlock(string entered)
    {
        if (State != PhotoRoomState.Searching || CaptureCount == 0 ||
            !string.Equals(entered, exitCode, StringComparison.Ordinal))
            return false;
        State = PhotoRoomState.Escaped;
        return true;
    }

    public void Catch()
    {
        if (State == PhotoRoomState.Searching)
            State = PhotoRoomState.Caught;
    }

    public void ReturnToTitle()
    {
        CaptureCount = 0;
        State = PhotoRoomState.Title;
    }
}
