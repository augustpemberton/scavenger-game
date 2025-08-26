using Godot;

namespace solomission.Scripts.UI;

public partial class PlayerUIManager : CanvasLayer
{
    private IndicatorBar _hoverBar;
    private Player _player;

    public override void _Ready()
    {
        _hoverBar = GetNode<IndicatorBar>("PlayerUIContainer/HoverTankIndicator");
        _player = GetTree().GetFirstNodeInGroup("Player") as Player;
        if (_player != null)
        {
            _player.HoverTankChanged += HoverTankChanged;
        }
    }

    private void HoverTankChanged(float _value)
    {
        _hoverBar.SetValue(_value);
    }
}