using System;
using Godot;

public partial class ToggleWhiteAI : CheckButton {
  private bool isToggled;

  public bool IsToggled {
    get { return isToggled; }
  }
  public void OnToggled (bool buttonState) {
    isToggled = buttonState;
    GD.Print ("White AI Toggled: " + buttonState);
  }
}