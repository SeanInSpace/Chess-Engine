using Godot;
public class Move {
  public Vector2 From { get; private set; }
  public Vector2 To { get; private set; }
  public ChessPiece CapturedPiece { get; private set; }

  public Move (Vector2 from, Vector2 to, ChessPiece capturedPiece = null) {
    From = from;
    To = to;
    CapturedPiece = capturedPiece;
  }
}