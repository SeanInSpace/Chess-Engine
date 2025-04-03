using Godot;
public class Move {
  // Using Vector2 for compatibility with AI code, but Vector2I might be cleaner overall.
  public Vector2 From { get; }
  public Vector2 To { get; }
  public ChessPiece CapturedPiece { get; } // Stores the actual piece captured for undo

  public Move (Vector2 from, Vector2 to, ChessPiece capturedPiece = null) { From = from; To = to; CapturedPiece = capturedPiece; }

  public Move (Vector2I from, Vector2I to, ChessPiece capturedPiece = null) { From = new Vector2 (from.X, from.Y); To = new Vector2 (to.X, to.Y); CapturedPiece = capturedPiece; }

  // Override Equals and GetHashCode if using Moves in Dictionaries or HashSets
  public override bool Equals (object obj) => obj is Move other && From.Equals (other.From) && To.Equals (other.To);
  //public override int GetHashCode () => HashCode.Combine (From, To);
}