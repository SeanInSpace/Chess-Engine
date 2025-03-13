using System;
using Godot;

public partial class ToggleBlackAI : CheckButton {
  private bool isToggled;

  public bool IsToggled {
    get { return isToggled; }
  }
  public void OnToggled (bool buttonState) {
    isToggled = buttonState;
    GD.Print ("Black AI Toggled: " + buttonState);
  }
}