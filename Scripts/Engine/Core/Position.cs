using System;

// Logical board coordinate. Pure data, no Godot dependency, so it can live
// inside BoardState clones used for legality / check detection.
public readonly struct Position : IEquatable<Position> {
	public readonly int X;
	public readonly int Y;

	public Position (int x, int y) {
		X = x;
		Y = y;
	}

	public Position Offset (int dx, int dy) => new Position (X + dx, Y + dy);

	public bool Equals (Position other) => X == other.X && Y == other.Y;
	public override bool Equals (object obj) => obj is Position p && Equals (p);
	public override int GetHashCode () => (X * 397) ^ Y;
	public override string ToString () => $"({X},{Y})";

	public static bool operator == (Position a, Position b) => a.Equals (b);
	public static bool operator != (Position a, Position b) => !a.Equals (b);
}
