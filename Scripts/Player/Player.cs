using Godot;
using System;

public partial class Player : CharacterBody2D
{
	[Export] public float Speed = 500.0f;

	const float MinZoom = 0.5f;
	const float MaxZoom = 2.5f;
	const float ZoomStep = 1.1f;   // per wheel notch
	const float ZoomLerp = 10f;    // higher = snappier easing

	Camera2D _camera;
	float _targetZoom = 1f;

	public override void _Ready() => _camera = GetNode<Camera2D>("Camera2D");

	public override void _UnhandledInput(InputEvent @event)
	{
		if (@event.IsActionPressed("zoom_in"))
			_targetZoom = Mathf.Min(_targetZoom * ZoomStep, MaxZoom);
		else if (@event.IsActionPressed("zoom_out"))
			_targetZoom = Mathf.Max(_targetZoom / ZoomStep, MinZoom);
	}

	public override void _PhysicsProcess(double delta)
	{
		Vector2 direction = Input.GetVector("left", "right", "up", "down");
		Velocity = direction * Speed;
		MoveAndSlide();

		// Face the movement direction; keep last facing when idle.
		// +PI/2 because rotation 0 points +X but the sprite's up is -Y.
		if (direction != Vector2.Zero)
			Rotation = direction.Angle() + Mathf.Pi / 2;

		// Ease the camera zoom toward the target set by the mouse wheel.
		float z = Mathf.Lerp(_camera.Zoom.X, _targetZoom, (float)delta * ZoomLerp);
		_camera.Zoom = new Vector2(z, z);
	}
}
