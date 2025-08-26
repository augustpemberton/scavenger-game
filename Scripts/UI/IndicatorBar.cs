using System;
using System.Diagnostics;
using Godot;

namespace solomission.Scripts.UI;

public partial class IndicatorBar : Control
{
    private ColorRect _thumb;
    private ColorRect _track;
    
    private float _value = 1.0f;

    public override void _Ready()
    {
        _thumb = GetNode<ColorRect>("Thumb");
        _track = GetNode<ColorRect>("Track");
        UpdateBar();
    }
    
    public void SetValue(float newValue)
    {
        _value = Mathf.Clamp(newValue, 0, 1);
        UpdateBar();
    }

    public float GetValue()
    {
        return _value;
    }

    private void UpdateBar()
    {
        _thumb.SetSize(new Vector2(_thumb.Size.X, _track.Size.Y * _value));
    }
}