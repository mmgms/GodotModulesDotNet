using System;
using Godot;

public class EditorCamera
{

	public Node3D pitch;
	public Node3D yaw;
	public Camera3D camera;

	public FPSCameraController3D fpsCameraController;
	public Func<Vector2> getSpeed;

	public EditorCamera(Node3D parent, Transform3D transform, Func<Vector2> getSpeed)
	{
		this.getSpeed = getSpeed;
		this.yaw = new Node3D();
		yaw.Transform = transform;
		this.pitch = new Node3D();
		this.camera = new Camera3D();

		parent.AddChild(yaw);
		yaw.AddChild(pitch);
		pitch.AddChild(camera);
		fpsCameraController = new FPSCameraController3D(camera, pitch, yaw);
		fpsCameraController.SetMouseInputCallback();
	}

	public void process(float delta)
	{

		var speed2D  = getSpeed();
		var vel = camera.GlobalBasis.Z * speed2D.Y + camera.GlobalBasis.X * speed2D.X;
		yaw.GlobalPosition += delta * vel;
		fpsCameraController.updateCamera(delta);
	}

	public void handleEvent(InputEvent e)
	{
		fpsCameraController.handleInput(e);
	}

}