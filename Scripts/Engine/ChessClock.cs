using System;

// Self-contained chess clock with per-player countdown and Fischer increment.
// Pure C# (no Godot dependencies) so it can be unit-tested headlessly.
//
// The host is authoritative over time in network games: it periodically
// sends ClockSync messages and the client overwrites its local state via
// ForceState(). Between syncs both sides run locally for smooth display.
public class ChessClock {
	public double WhiteTimeRemaining { get; private set; }
	public double BlackTimeRemaining { get; private set; }
	public int IncrementSeconds { get; }
	public PieceColor ActiveSide { get; private set; }
	public bool IsRunning { get; private set; }

	public event Action<PieceColor> OnFlag;

	public ChessClock (int baseTimeSeconds, int incrementSeconds) {
		WhiteTimeRemaining = baseTimeSeconds;
		BlackTimeRemaining = baseTimeSeconds;
		IncrementSeconds = incrementSeconds;
		ActiveSide = PieceColor.White;
	}

	public void Start () => IsRunning = true;
	public void Stop () => IsRunning = false;

	private bool wasRunningBeforePause;
	public void Pause () { wasRunningBeforePause = IsRunning; IsRunning = false; }
	public void Resume () { if (wasRunningBeforePause) IsRunning = true; }

	// Called every frame with the frame delta.
	public void Update (double delta) {
		if (!IsRunning) return;

		if (ActiveSide == PieceColor.White) {
			WhiteTimeRemaining -= delta;
			if (WhiteTimeRemaining <= 0) {
				WhiteTimeRemaining = 0;
				IsRunning = false;
				OnFlag?.Invoke (PieceColor.White);
			}
		} else {
			BlackTimeRemaining -= delta;
			if (BlackTimeRemaining <= 0) {
				BlackTimeRemaining = 0;
				IsRunning = false;
				OnFlag?.Invoke (PieceColor.Black);
			}
		}
	}

	// Called after a move. Adds increment to the side that just moved,
	// then switches the active timer.
	public void SwitchSide (PieceColor sideJustMoved) {
		if (sideJustMoved == PieceColor.White) {
			WhiteTimeRemaining += IncrementSeconds;
		} else {
			BlackTimeRemaining += IncrementSeconds;
		}
		ActiveSide = sideJustMoved == PieceColor.White ? PieceColor.Black : PieceColor.White;
	}

	// Host-authoritative sync — client overwrites its local clock.
	public void ForceState (double whiteTime, double blackTime, PieceColor active) {
		WhiteTimeRemaining = whiteTime;
		BlackTimeRemaining = blackTime;
		ActiveSide = active;
	}

	// Convenience for flag-fall checking.
	public bool HasFlagged (out PieceColor flaggedSide) {
		if (WhiteTimeRemaining <= 0) { flaggedSide = PieceColor.White; return true; }
		if (BlackTimeRemaining <= 0) { flaggedSide = PieceColor.Black; return true; }
		flaggedSide = PieceColor.White;
		return false;
	}

	// Format a time value for display.
	public static string FormatTime (double seconds) {
		if (seconds <= 0) return "0:00";
		if (seconds < 10) return $"{seconds:F1}";
		int mins = (int) seconds / 60;
		int secs = (int) seconds % 60;
		return $"{mins}:{secs:D2}";
	}
}
