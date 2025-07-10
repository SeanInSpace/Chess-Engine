using System;
using System.Collections.Generic;
using Godot;

//================================================================================
// BASE CLASS FOR SLIDING MOVES
//================================================================================

/// <summary>
/// Provides a base for all sliding moves (Rook, Bishop, Queen) to handle distance logic.
/// </summary>
public abstract class BaseSlidingMove {
  protected readonly int _maxDistance;

  protected BaseSlidingMove (int distance) {
    // A distance of 0 or less signifies an infinite movement range.
    _maxDistance = (distance <= 0) ? int.MaxValue : distance;
  }
}