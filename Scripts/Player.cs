using System;
using System.Diagnostics;
using Godot;

namespace solomission.Scripts;

public partial class Player : CharacterBody3D
{
    
    [Export] public float runSpeed = 7;
    [Export] public float dashThrust = 18;
    [Export] public float airStrafeSpeed = 7;
    [Export] public float jumpThrust = 4.5f;
    [Export] public float mouseSensitivity = 0.2f;
    [Export] public float hoverThrust = 0.34f;
    
    // Air movement parameters
    [Export] public float airAcceleration = 50f;
    [Export] public float airDeceleration = 30f;
    [Export] public float airDragCoefficient = 0.95f;
    
    private Node3D _cameraRig;

    private float _hoverTank = 1.0f;
    [Export] public float hoverTankRechargeSpeedAirborne = 0.5f;
    [Export] public float hoverTankRechargeSpeedGrounded = 1.5f;
    
    [Export] public float hoverTankHoverCost = 1.0f;
    [Export] public float hoverTankDashCost = 0.4f;

    [Signal] public delegate void HoverTankChangedEventHandler(float value);

    enum MovementState
    {
        Idle,
        Running,
        Jumping,
        Dashing,
        Hovering
    }

    private MovementState _movementState = MovementState.Idle;

    public override void _Ready()
    {
        _cameraRig = GetNode<Node3D>("CameraRig");
        Input.MouseMode = Input.MouseModeEnum.Captured;
    }

    public override void _Input(InputEvent e)
    {
        if (e is InputEventMouseMotion motionEvent)
        {
            var rotation = motionEvent.Relative * mouseSensitivity;
            RotateY(float.DegreesToRadians(-rotation.X));
            _cameraRig.RotateX(float.DegreesToRadians(-rotation.Y));

            // clamp Y rotation
            var rigRotation = _cameraRig.GetRotation();
            rigRotation.X = float.Clamp(rigRotation.X, -float.Pi/2, float.Pi/2);
            _cameraRig.SetRotation(rigRotation);
        }
    }

    private bool CanJump(MovementState state)
    {
        return (state == MovementState.Running || _movementState == MovementState.Idle) 
               && IsOnFloor();
    }
    
    private bool CanRun(MovementState state)
    {
        return true;
    }

    private bool CanDash(MovementState state)
    {
        return state != MovementState.Dashing && _hoverTank > hoverTankDashCost;
    }
    
    private bool CanHover(MovementState state)
    {
        return _hoverTank > 0;
    }

    private bool CanIdle()
    {
        return IsOnFloor();
    }

    private void SetMovementState(MovementState movementState)
    {
        if (movementState == _movementState) return;
        _movementState = movementState;
    }

    private void SetHoverTankValue(float value)
    {
        if (Math.Abs(value - _hoverTank) < 0.001) return;
       
        _hoverTank = value;
        
        EmitSignalHoverTankChanged(_hoverTank); 
    }

    private Vector3 ApplyGroundMovement(Vector3 velocity, Vector3 direction, MovementState state, double delta)
    {
        if (direction != Vector3.Zero && CanRun(state))
        {
            // if we are travelling faster than normal run speed, slow down gradually to run speed
            // e.g. landing from a fast dash
            // otherwise it feels horrible when you hit the ground
            
            float currentSpeed = GetVelocity().Length();
            var speed = float.Max(runSpeed, currentSpeed * (1 - 0.5f * (float)delta));
            
            velocity.X = direction.X * speed;
            velocity.Z = direction.Z * speed;
            
            // Handle dashing on ground
            if (Input.IsActionJustPressed("dash") && CanDash(state))
            {
                velocity.X = direction.X * dashThrust;
                velocity.Z = direction.Z * dashThrust;
                SetMovementState(MovementState.Dashing);
                SetHoverTankValue(_hoverTank - hoverTankDashCost);
            }
            else
            {
                SetMovementState(MovementState.Running);
            }
        }
        else if (CanIdle())
        {
            velocity.X = 0;
            velocity.Z = 0;
            SetMovementState(MovementState.Idle);
        }
        
        return velocity;
    }

    private Vector3 ApplyAirStrafing(Vector3 velocity, Vector3 direction, double delta)
    {
        if (direction == Vector3.Zero)
        {
            // Apply air drag when no input
            velocity.X *= airDragCoefficient;
            velocity.Z *= airDragCoefficient;
            return velocity;
        }

        // Get current horizontal velocity
        Vector3 horizontalVelocity = new Vector3(velocity.X, 0, velocity.Z);
        float currentSpeed = horizontalVelocity.Length();

        var targetSpeed = float.Max(currentSpeed, airStrafeSpeed);
        
        // Calculate desired velocity change
        Vector3 targetVelocity = direction * targetSpeed;
        Vector3 velocityDiff = targetVelocity - horizontalVelocity;
        
        // Determine if we're accelerating or decelerating
        bool isAccelerating = velocityDiff.Normalized().Dot(direction) > 0;
        
        float accelRate = isAccelerating ? airAcceleration : airDeceleration;
        
        // Apply acceleration with speed limiting
        Vector3 accelVector = velocityDiff.Normalized() * accelRate * (float)delta;
        
        // Limit acceleration magnitude to prevent overshooting
        if (accelVector.Length() > velocityDiff.Length())
        {
            accelVector = velocityDiff;
        }
        
        Vector3 newHorizontalVelocity = horizontalVelocity + accelVector;
        
        return new Vector3(newHorizontalVelocity.X, velocity.Y, newHorizontalVelocity.Z);
    }

    public override void _PhysicsProcess(double delta)
    {
        Vector3 velocity = GetVelocity();

        Vector2 inputDir = Input.GetVector("move_left", "move_right", 
            "move_forward", "move_back").Normalized();
        
        Vector3 direction = Transform.Basis * new Vector3(inputDir.X, 0, inputDir.Y);

        // Handle ground vs air movement
        if (IsOnFloor())
        {
            velocity = ApplyGroundMovement(velocity, direction, _movementState, delta);
        }
        else
        {
            // Apply air strafing
            velocity = ApplyAirStrafing(velocity, direction, delta);
            
            // Apply gravity
            velocity += GetGravity() * (float)delta;
            SetMovementState(MovementState.Jumping);
            
            if (Input.IsActionJustPressed("dash") && CanDash(_movementState) && direction != Vector3.Zero)
            {
                Vector3 directionWithCameraY = direction;
                directionWithCameraY.Y = _cameraRig.Rotation.X;
                velocity = directionWithCameraY * dashThrust;
                SetMovementState(MovementState.Dashing);
                SetHoverTankValue(_hoverTank - hoverTankDashCost);
            }
        }
        
        // Jumping
        if (Input.IsActionJustPressed("jump") && CanJump(_movementState))
        {
            velocity.Y = jumpThrust;
            SetMovementState(MovementState.Jumping);
        }

        // Hovering
        if (Input.IsActionPressed("hover") && CanHover(_movementState))
        {
            velocity.Y += hoverThrust;
            SetMovementState(MovementState.Hovering);
            SetHoverTankValue(_hoverTank - (float)delta * hoverTankHoverCost);
        }

        SetVelocity(velocity);
        MoveAndSlide();

        // Recharge hover tank
        if (_hoverTank < 1)
        {
            var rechargeSpeed = IsOnFloor() ? hoverTankRechargeSpeedGrounded : hoverTankRechargeSpeedAirborne;
            SetHoverTankValue(float.Min(_hoverTank + rechargeSpeed * (float)delta, 1));
        }

        // Reset position if fallen
        if (GlobalPosition.Y < -20)
        {
            SetGlobalPosition(new Vector3(0, 2, 0));
        }
    }
    
    public float GetHoverTank() { return _hoverTank; }
}