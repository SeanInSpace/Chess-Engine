using System;

// ELO rating calculation. No persistence — ratings live in memory only.
// When a database is added, call CalculateNew after each game and store
// the updated ratings.
public static class EloRating {
	public const int DefaultRating = 1200;
	public const int KFactor = 32;

	public static double ExpectedScore (int ratingA, int ratingB) {
		return 1.0 / (1.0 + Math.Pow (10, (ratingB - ratingA) / 400.0));
	}

	// actualScore: 1.0 = win, 0.5 = draw, 0.0 = loss
	public static int CalculateNew (int currentRating, int opponentRating, double actualScore) {
		double expected = ExpectedScore (currentRating, opponentRating);
		return (int) Math.Round (currentRating + KFactor * (actualScore - expected));
	}

	public static (int newA, int newB) AfterGame (int ratingA, int ratingB, GameResult result) {
		double scoreA = result switch {
			GameResult.WinA => 1.0,
			GameResult.WinB => 0.0,
			GameResult.Draw => 0.5,
			_ => 0.5,
		};
		int newA = CalculateNew (ratingA, ratingB, scoreA);
		int newB = CalculateNew (ratingB, ratingA, 1.0 - scoreA);
		return (newA, newB);
	}
}

public enum GameResult { WinA, WinB, Draw }
