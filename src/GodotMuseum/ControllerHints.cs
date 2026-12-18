using System.Collections.Generic;
using Godot;

namespace BCSVRMuseum;

public partial class ControllerHints : Node
{
	public XRController3D LeftController { get; set; }
	public XRController3D RightController { get; set; }

	private readonly List<Node3D> _hints = new();
	private bool _visible = true;
	private bool _wasPressed;

	public override void _Ready()
	{
		CollectHints(LeftController, "LeftControllerModel");
		CollectHints(RightController, "RightControllerModel");
		_wasPressed = LeftController.IsButtonPressed("ax_button");
	}

	private void CollectHints(XRController3D controller, string modelName)
	{
		var model = controller.GetNodeOrNull<Node3D>(modelName);
		if (model == null)
		{
			GD.PushWarning($"Controller hints unavailable for {modelName}.");
			return;
		}

		// Each hint contains its own line, marker and text. The pointer label stands alone.
		foreach (var child in model.GetChildren())
		{
			if (child.Name == "XButtonHint")
				continue;

			if (child is Node3D hint && (hint.Name.ToString().EndsWith("Hint") || hint is Label3D))
			{
				hint.Visible = _visible;
				_hints.Add(hint);
			}
		}
	}

	public override void _Process(double delta)
	{
		bool pressed = LeftController.IsButtonPressed("ax_button");
		if (pressed && !_wasPressed)
		{
			_visible = !_visible;
			foreach (var hint in _hints)
				hint.Visible = _visible;
		}

		_wasPressed = pressed;
	}
}
