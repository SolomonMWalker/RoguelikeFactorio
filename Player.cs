using Godot;
using System;

public partial class Player : CharacterBody2D
{
	[Export] public float Speed = 200.0f;

	public override void _PhysicsProcess(double delta)
	{
		Vector2 direction = Input.GetVector("left", "right", "up", "down");
		Velocity = direction * Speed;
		MoveAndSlide();

		// Up vector (-Y) faces the mouse; +PI/2 because rotation 0 points +X.
		Rotation = (GetGlobalMousePosition() - GlobalPosition).Angle() + Mathf.Pi / 2;
	}
}
