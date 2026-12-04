using System;

internal static class PhotoPuzzleRoundChecks
{
    private static void Main()
    {
        var game = new PhotoPuzzleRound("316");
        Check(game.State == PhotoRoomState.Title, "Title on launch");
        Check(!game.RecordCapture(), "Cannot capture from the title");
        game.Begin();
        Check(!game.TryUnlock("316"), "Must take at least one photo");
        Check(game.RecordCapture() && game.CaptureCount == 1, "First photograph");
        Check(game.RecordCapture() && game.CaptureCount == 2, "Replacement photograph counts");
        Check(!game.TryUnlock("319") && game.State == PhotoRoomState.Searching, "Wrong code remains recoverable");
        Check(game.TryUnlock("316") && game.State == PhotoRoomState.Escaped, "Correct code opens the exit");
        Check(!game.RecordCapture(), "Captured image does not change after escape");
        game.Begin();
        Check(game.CaptureCount == 0, "Restart resets photo state");
        game.Catch();
        Check(game.State == PhotoRoomState.Caught && !game.TryUnlock("316"), "Caught ends the round");
        game.ReturnToTitle();
        Check(game.State == PhotoRoomState.Title && game.CaptureCount == 0, "Return to title clears the round");
        Console.WriteLine("Photo room rules passed.");
    }

    private static void Check(bool condition, string label)
    {
        if (!condition)
            throw new InvalidOperationException(label);
    }
}
