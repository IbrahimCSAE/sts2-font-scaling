using System;
using System.Collections.Generic;
using System.Linq;
using FontScalerMod.Scaling;
using FontScalerMod.Settings;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.HoverTips;

namespace FontScalerMod.Patches;

/// <summary>
/// Tooltips have a fixed width, so larger text would make them tall and narrow. This widens them
/// along with the text and repeats the game's height calculation, before the tip is positioned.
/// </summary>
[HarmonyPatch(typeof(NHoverTipSet), "Init")]
internal static class HoverTipPatch
{
    // Measures from hover_tip.tscn and NHoverTipSet.Init.
    private const int TextSize = 22;
    private const float TextWidth = 300f;
    private const float SetWidth = 360f;
    private const float Spacing = 5f;
    private const float ScreenMargin = 50f;

    /// <summary>The frame of a tip is drawn this far outside its rectangle.</summary>
    private const float FrameWidth = 8f;

    private const float MaxWidthFactor = 1.6f;

    /// <summary>How much larger than normal the text of a tip is.</summary>
    public static float TextScale =>
        SizeRule.Scale(TextSize, SettingsStore.Current, new TextPlace(TextGroup.General)) / (float)TextSize;

    private static void Postfix(VFlowContainer ____textHoverTipContainer, Control ____owner) =>
        Hook.Run(() => Widen(____textHoverTipContainer, ____owner));

    private static void Widen(VFlowContainer container, Control owner)
    {
        float extraWidth = TextWidth * (Math.Min(TextScale, MaxWidthFactor) - 1f);
        if (extraWidth <= 0f)
        {
            return;
        }

        float available = container.GetViewportRect().Size.Y - ScreenMargin;
        float width = SetWidth + extraWidth;
        float height = 0f;
        bool oneColumn = true;
        foreach ((Control tip, RichTextLabel description) in TipsIn(container))
        {
            // The text reports the height of its old, narrow layout until it is laid out again.
            description.CustomMinimumSize = new Vector2(TextWidth + extraWidth, description.CustomMinimumSize.Y);
            description.Size = new Vector2(TextWidth + extraWidth, 0f);
            _ = description.GetContentHeight();
            tip.ResetSize();
            width = Math.Max(width, tip.Size.X);
            if (height + tip.Size.Y + Spacing < available)
            {
                height += tip.Size.Y + Spacing;
            }
            else
            {
                oneColumn = false;
            }
        }

        // Callers read the container's size right after this, but it still has the columns of the
        // narrow tips. Only a change of alignment makes it arrange its content at once.
        container.Size = new Vector2(width, height);
        container.Alignment = oneColumn ? FlowContainer.AlignmentMode.Center : FlowContainer.AlignmentMode.Begin;
        container.Alignment = oneColumn ? FlowContainer.AlignmentMode.Begin : FlowContainer.AlignmentMode.Center;
        container.UpdateMinimumSize();
        container.Size = new Vector2(width, height);

        KeepInView(container, owner);
    }

    /// <summary>
    /// Most callers position the tips with the normal size in mind. Once they have done so, this
    /// moves enlarged tips off the thing they describe and back onto the screen.
    /// </summary>
    public static void KeepInView(Control container, Control owner) => FontScaler.RunAfterLayout(() =>
    {
        if (GodotObject.IsInstanceValid(container) && container.IsInsideTree())
        {
            Move(container, GodotObject.IsInstanceValid(owner) ? owner.GetGlobalRect() : default);
        }
    });

    private static void Move(Control container, Rect2 owner)
    {
        Rect2[] tips = container.GetChildren().OfType<Control>().Select(tip => tip.GetGlobalRect()).ToArray();
        if (tips.Length > 0)
        {
            // Where there is not enough room, the top left corner wins.
            Rect2 area = tips.Aggregate((a, b) => a.Merge(b));
            Rect2 screen = container.GetViewportRect();
            Vector2 target = (area.Position - Overlap(area, owner)).Min(screen.End - area.Size - new Vector2(FrameWidth, FrameWidth)).Max(screen.Position);
            container.GlobalPosition += target - area.Position;
        }
    }

    /// <summary>How far tips that start above or left of their owner have grown into it.</summary>
    private static Vector2 Overlap(Rect2 tips, Rect2 owner)
    {
        if (!tips.Intersects(owner))
        {
            return Vector2.Zero;
        }

        Vector2 middle = tips.GetCenter();
        Vector2 overlap = tips.End + new Vector2(FrameWidth, FrameWidth) - owner.Position;
        bool above = middle.Y < owner.Position.Y;
        bool left = middle.X < owner.Position.X;
        if (above && (!left || overlap.Y <= overlap.X))
        {
            return new Vector2(0f, overlap.Y);
        }

        return left ? new Vector2(overlap.X, 0f) : Vector2.Zero;
    }

    private static IEnumerable<(Control Tip, RichTextLabel Description)> TipsIn(Node container) =>
        from tip in container.GetChildren().OfType<Control>()
        let description = tip.GetNodeOrNull<RichTextLabel>("%Description")
        where description != null
        select (tip, description);
}

/// <summary>The summary of a visited room grows on its own, but it also has to stay on the screen.</summary>
[HarmonyPatch(typeof(NHoverTipSet), nameof(NHoverTipSet.CreateAndShowMapPointHistory))]
internal static class MapHistoryTipPatch
{
    private static void Postfix(NHoverTipSet __result, Control owner) => Hook.Run(() =>
    {
        if (HoverTipPatch.TextScale > 1f)
        {
            // The set keeps a fixed size. Only its first child follows the content.
            HoverTipPatch.KeepInView(__result.GetChild<Control>(0), owner);
        }
    });
}
