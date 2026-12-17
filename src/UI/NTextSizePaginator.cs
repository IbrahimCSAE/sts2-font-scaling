using System;
using System.Collections.Generic;
using System.Linq;
using FontScalerMod.Settings;
using Godot;
using MegaCrit.Sts2.Core.ControllerInput;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.Settings;

namespace FontScalerMod.UI;

/// <summary>
/// The "left arrow, value, right arrow" control of a settings row. Unlike the game's own ones it
/// stops at both ends, because going from 300% to 100% with one press would be confusing.
/// It stays out of "Reset to Default" on purpose, like the language: losing the text size can make
/// the game unreadable for the player.
/// </summary>
internal sealed partial class NTextSizePaginator : NPaginator
{
    private const string Scene = "res://scenes/screens/paginator.tscn";

    private Func<FontSettings, IEnumerable<Choice>> _listChoices = _ => [];
    private Choice[] _choices = [];
    private NClickableControl _leftArrow = null!;
    private NClickableControl _rightArrow = null!;

    public static NTextSizePaginator Create(SettingsRow row)
    {
        Control scene = ResourceLoader.Load<PackedScene>(Scene).Instantiate<Control>();
        NTextSizePaginator paginator = new()
        {
            Name = "Paginator",
            CustomMinimumSize = new Vector2(324f, 64f), // As in settings_screen.tscn.
            SizeFlagsHorizontal = scene.SizeFlagsHorizontal,
            FocusMode = scene.FocusMode,
            MouseFilter = scene.MouseFilter,
            _listChoices = row.Choices
        };
        paginator.TakeChildrenOf(scene);
        scene.Free();
        return paginator;
    }

    /// <summary>
    /// The scene's root has no script. The game attaches one in every scene that uses it. Here the
    /// content moves below a node of this class instead.
    /// </summary>
    private void TakeChildrenOf(Node scene)
    {
        // Names like %Label are looked up through the owner.
        List<Node> owned = scene.FindChildren("*").Where(node => node.Owner == scene).ToList();
        owned.ForEach(node => node.Owner = null);
        foreach (Node child in scene.GetChildren())
        {
            scene.RemoveChild(child);
            AddChild(child);
        }

        owned.ForEach(node => node.Owner = this);
    }

    public override void _Ready()
    {
        ConnectSignals();
        _leftArrow = GetNode<NClickableControl>("LeftArrow");
        _rightArrow = GetNode<NClickableControl>("RightArrow");
    }

    // Every row follows every change, its own included: the mode decides what the size row offers,
    // and Refresh is what updates the shown value.
    public override void _EnterTree() => SettingsStore.Changed += OnSettingsChanged;

    public override void _ExitTree() => SettingsStore.Changed -= OnSettingsChanged;

    private void OnSettingsChanged() => Hook.Run(Refresh);

    public void Refresh()
    {
        _choices = _listChoices(SettingsStore.Current).ToArray();
        _options.Clear();
        _options.AddRange(_choices.Select(choice => choice.Text));
        _currentIndex = Array.FindIndex(_choices, choice => choice.Settings == SettingsStore.Current);
        _label.SetTextAutoSize(_options[_currentIndex]);
        _leftArrow.SetEnabled(_currentIndex > 0);
        _rightArrow.SetEnabled(_currentIndex < _choices.Length - 1);
    }

    public override void _GuiInput(InputEvent input)
    {
        bool leavesRange = (input.IsActionPressed(MegaInput.left) && !_leftArrow.IsEnabled)
                           || (input.IsActionPressed(MegaInput.right) && !_rightArrow.IsEnabled);
        if (!leavesRange)
        {
            base._GuiInput(input);
        }
    }

    protected override void OnIndexChanged(int index) =>
        Hook.Run(() => SettingsStore.Update(_choices[index].Settings));
}
