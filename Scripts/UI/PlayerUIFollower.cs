using Godot;
using System;
using solomission.Scripts;

public partial class PlayerUIFollower : Control
{
    [Export] public Vector2 baseOffset = new(80, -40);
    [Export] public bool smoothFollow = true;
    [Export] public float followSpeed = 10.0f;
    
    private Node3D _playerPosition;

    public override void _Ready()
    {
        var player = GetTree().GetFirstNodeInGroup("Player") as Player;
        if (player == null) return;
        
        _playerPosition = player.GetNode<Node3D>("UIPosition");
    }

    public override void _Process(double delta)
    {
        if (_playerPosition == null) return;

        Camera3D camera = GetViewport().GetCamera3D();
        if (camera == null) return;

        // Convert 3D world position to 2D screen position
        Vector2 screenPos = camera.UnprojectPosition(_playerPosition.GlobalPosition);
        Vector2 targetPosition = screenPos + baseOffset;

        if (smoothFollow)
        {
            GlobalPosition = GlobalPosition.Lerp(targetPosition, followSpeed * (float)delta);
        }
        else
        {
            GlobalPosition = targetPosition;
        }
    }
}