using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using FontScalerMod.Settings;
using Godot;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Nodes.Cards;

namespace FontScalerMod.Scaling;

/// <summary>
/// Scales the game's text. There are two kinds of text node and each needs its own treatment:
/// <list type="bullet">
/// <item><b>Fitted</b> labels (AutoSizeEnabled) search for the largest size that fits their box.
/// The limits of that search are scaled and its result is left alone. Scaling the result instead
/// would push text out of its box, and the box of some labels would then grow along with it.</item>
/// <item><b>Fixed</b> labels have one size from their scene or theme. They get a scaled override,
/// and the raw size is kept on the node.</item>
/// </list>
/// Everything here runs on the main thread, like all theme code in Godot.
/// </summary>
internal static class FontScaler
{
    private static readonly StringName AdjustFontSize = "AdjustFontSize";
    private static readonly StringName UpdateTypePlaque = "UpdateTypePlaqueSizeAndPosition";

    /// <summary>Containers settle through a chain of deferred calls. This many outlast it within one frame.</summary>
    private const int DeferralsUntilLayoutSettles = 4;

    /// <summary>Every label seen so far. Entries disappear together with their label.</summary>
    private static readonly ConditionalWeakTable<Control, LabelState> States = new();

    private static bool _writing;

    // ---- Fitted labels ----

    /// <summary>Remembers a fitted label's own limits while a size search runs with scaled ones.</summary>
    internal readonly record struct Fit(Control? Label, int RawMin, int RawMax);

    /// <summary>
    /// Gives the label scaled limits for one size search. <see cref="EndFit"/> puts its own limits
    /// back, so that everything else, such as Node.Duplicate, only ever sees the original values.
    /// </summary>
    public static Fit BeginFit(Control label)
    {
        if (!IsFitted(label))
        {
            return default;
        }

        // Setting a size can resize the label and start a nested search, whose limits are scaled already.
        LabelState state = StateOf(label);
        if (state.IsFitting)
        {
            return default;
        }

        (int rawMin, int rawMax) = GetLimits(label);
        (int min, int max) = state.IsCollapsed
            ? SizeRule.Exactly(1)
            : SizeRule.FitLimits(rawMin, rawMax, GrowsWithItsText(label), SettingsStore.Current, PlaceOf(label, state));
        if (min == rawMin && max == rawMax)
        {
            return default;
        }

        SetLimits(label, min, max);
        state.IsFitting = true;
        return new Fit(label, rawMin, rawMax);
    }

    public static void EndFit(Fit fit)
    {
        if (fit.Label is { } label)
        {
            SetLimits(label, fit.RawMin, fit.RawMax);
            StateOf(label).IsFitting = false;
        }
    }

    // ---- Fixed labels ----

    /// <summary>Starts managing a label whose scene values are in place.</summary>
    public static void Adopt(Control label)
    {
        if (IsFitted(label))
        {
            return;
        }

        WriteSizes(label, StateOf(label));
        if (label is MegaRichTextLabel { ClipContents: true, FitContent: false } text)
        {
            Constrain(text, () => text.GetContentHeight() <= text.Size.Y);
        }
    }

    /// <summary>Called when code sets a size. Keeps it as the new raw size and returns the scaled one.</summary>
    public static int OnSizeOverride(Control control, StringName name, int rawSize)
    {
        if (_writing || rawSize <= 0 || IsFitted(control) || RawSize.Find(control, name) is not { } slot)
        {
            return rawSize;
        }

        int size = SizeFor(control, StateOf(control), rawSize);
        slot.Remember(control, rawSize, size);
        return size;
    }

    public static void OnSizeOverrideRemoved(Control control, StringName name) =>
        RawSize.Find(control, name)?.Forget(control);

    private static void WriteSizes(Control label, LabelState state)
    {
        bool outer = _writing;
        _writing = true;
        label.BeginBulkThemeOverride();
        try
        {
            foreach (RawSize slot in RawSize.SlotsOf(label))
            {
                int current = label.GetThemeFontSize(slot.Name);
                int raw = slot.Recall(label) ?? current;
                int size = SizeFor(label, state, raw);
                if (size != current)
                {
                    slot.Remember(label, raw, size);
                    label.AddThemeFontSizeOverride(slot.Name, size);
                }
            }
        }
        finally
        {
            label.EndBulkThemeOverride();
            _writing = outer;
        }
    }

    private static int SizeFor(Control label, LabelState state, int rawSize)
    {
        int size = SizeRule.Scale(rawSize, SettingsStore.Current, PlaceOf(label, state));
        return state.Ceiling is { } ceiling ? Math.Min(size, Math.Max(rawSize, ceiling)) : size;
    }

    /// <summary>
    /// Keeps a fixed label only as large as its surroundings allow, now and after every change of
    /// its text or the settings. It never becomes smaller than without the mod.
    /// </summary>
    /// <param name="fits">Tells whether the surroundings are fine with the label's current size.</param>
    /// <param name="minor">Another constrained label that only gets the room this one leaves.</param>
    public static void Constrain(Control label, Func<bool> fits, Control? minor = null)
    {
        LabelState state = StateOf(label);
        state.Fits = fits;
        state.Minor = minor;
        RunAfterLayout(() => ApplyConstraint(label));
    }

    private static void ApplyConstraint(Control label)
    {
        if (!GodotObject.IsInstanceValid(label) || !label.IsInsideTree() || StateOf(label) is not { Fits: { } fits } state)
        {
            return;
        }

        if (state.Minor is { } minor && GodotObject.IsInstanceValid(minor))
        {
            LimitTo(1, minor, StateOf(minor));
            FindCeiling(label, state, fits);
            ApplyConstraint(minor);
        }
        else
        {
            FindCeiling(label, state, fits);
        }
    }

    private static void FindCeiling(Control label, LabelState state, Func<bool> fits)
    {
        LimitTo(null, label, state);
        if (fits())
        {
            return;
        }

        int low = 1;
        int high = RawSize.SlotsOf(label).Max(slot => label.GetThemeFontSize(slot.Name)) - 1;
        while (low < high)
        {
            int middle = (low + high + 1) / 2;
            LimitTo(middle, label, state);
            if (fits())
            {
                low = middle;
            }
            else
            {
                high = middle - 1;
            }
        }

        LimitTo(low, label, state);
    }

    private static void LimitTo(int? ceiling, Control label, LabelState state)
    {
        state.Ceiling = ceiling;
        WriteSizes(label, state);
    }

    // ---- Sizes inside the text ----

    /// <summary>Scales [font_size=N] tags. The original text is kept for later setting changes.</summary>
    public static string OnTextSet(MegaRichTextLabel label, string text)
    {
        // The size search measures tagged text at one size, so enlarged tags would leave a fitted box.
        if (!SizeRule.HasInlineSizes(text) || IsFitted(label))
        {
            if (States.TryGetValue(label, out LabelState? known))
            {
                known.RawText = null;
            }

            return text;
        }

        LabelState state = StateOf(label);
        state.RawText = text;
        return SizeRule.ScaleInlineSizes(text, SettingsStore.Current, PlaceOf(label, state));
    }

    /// <summary>A new text may need a different size to fit its surroundings.</summary>
    public static void OnTextChanged(MegaRichTextLabel label)
    {
        if (States.TryGetValue(label, out LabelState? state) && state.Fits is { } fits)
        {
            Constrain(label, fits, state.Minor);
        }
    }

    // ---- Applying changed settings ----

    public static void RefreshAll()
    {
        List<Control> fitted = new();
        List<Control> constrained = new();
        foreach ((Control label, LabelState state) in States.ToArray())
        {
            // One label that fails must not leave the others shrunk.
            Hook.Run(() => Refresh(label, state, fitted, constrained));
        }

        RunAfterLayout(() =>
        {
            Refit(fitted);
            constrained.ForEach(ApplyConstraint);
        });
    }

    private static void Refresh(Control label, LabelState state, List<Control> fitted, List<Control> constrained)
    {
        if (!GodotObject.IsInstanceValid(label) || label.IsQueuedForDeletion())
        {
            return;
        }

        if (IsFitted(label))
        {
            fitted.Add(label);
            Collapse(label, state);
            return;
        }

        if (state.Fits != null)
        {
            constrained.Add(label);
        }

        WriteSizes(label, state);
        if (label.Name == "TypeLabel" && label.Owner is NCard card)
        {
            RunAfterLayout(() => MeasureTypePlaque(card));
        }

        if (state.RawText is { } rawText && label is MegaRichTextLabel richText)
        {
            richText.SetTextAutoSize(rawText);
        }
    }

    /// <summary>A card measures the plaque behind its type only when it starts to show another card.</summary>
    private static void MeasureTypePlaque(NCard card)
    {
        if (GodotObject.IsInstanceValid(card) && card.IsNodeReady())
        {
            card.Call(UpdateTypePlaque);
        }
    }

    /// <summary>
    /// A label without line breaks widens its own box. Shrinking the text first lets the box
    /// return to its real size, otherwise a smaller setting would be fitted into the old, larger box.
    /// </summary>
    private static void Collapse(Control label, LabelState state)
    {
        if (label is not MegaLabel)
        {
            return;
        }

        state.IsCollapsed = true;
        try
        {
            label.Call(AdjustFontSize);
        }
        finally
        {
            state.IsCollapsed = false;
        }
    }

    private static void Refit(List<Control> labels)
    {
        foreach (Control label in labels)
        {
            if (GodotObject.IsInstanceValid(label) && !label.IsQueuedForDeletion())
            {
                label.Call(AdjustFontSize);
            }
        }
    }

    /// <summary>Runs an action in the same frame, but after containers have placed their content.</summary>
    public static void RunAfterLayout(Action action) => RunAfterLayout(action, DeferralsUntilLayoutSettles);

    private static void RunAfterLayout(Action action, int deferrals)
    {
        if (deferrals == 0)
        {
            Hook.Run(action);
            return;
        }

        Callable.From(() => RunAfterLayout(action, deferrals - 1)).CallDeferred();
    }

    /// <summary>
    /// Picks up labels that were ready before the patches existed. Some mods load after a
    /// Steam request, so by then the first scene may already be running.
    /// </summary>
    public static void AdoptExistingLabels()
    {
        if (Engine.GetMainLoop() is SceneTree { Root: { } root })
        {
            AdoptBelow(root);
        }
    }

    private static void AdoptBelow(Node node)
    {
        foreach (Node child in node.GetChildren(includeInternal: true))
        {
            AdoptBelow(child);
        }

        if (node is MegaLabel or MegaRichTextLabel && node.IsNodeReady())
        {
            Hook.Run(() =>
            {
                Control label = (Control)node;
                Adopt(label);
                if (IsFitted(label))
                {
                    label.Call(AdjustFontSize);
                }
            });
        }
    }

    // ---- Helpers ----

    private static bool IsFitted(Control control) => control switch
    {
        MegaLabel label => label.AutoSizeEnabled,
        MegaRichTextLabel label => label.AutoSizeEnabled,
        _ => false
    };

    /// <summary>
    /// True for labels whose box is exactly as wide as their text, such as shop prices. The search
    /// never finds room there and always ends at the lower limit.
    /// </summary>
    private static bool GrowsWithItsText(Control label) =>
        label is MegaLabel { AutowrapMode: TextServer.AutowrapMode.Off }
        && label.GetParent() is HBoxContainer or FlowContainer
        && label.CustomMinimumSize.X <= 0f
        && !label.SizeFlagsHorizontal.HasFlag(Control.SizeFlags.Expand);

    private static (int Min, int Max) GetLimits(Control label) => label switch
    {
        MegaLabel plain => (plain.MinFontSize, plain.MaxFontSize),
        MegaRichTextLabel rich => (rich.MinFontSize, rich.MaxFontSize),
        _ => default
    };

    private static void SetLimits(Control label, int min, int max)
    {
        switch (label)
        {
            case MegaLabel plain:
                plain.MinFontSize = min;
                plain.MaxFontSize = max;
                break;
            case MegaRichTextLabel rich:
                rich.MinFontSize = min;
                rich.MaxFontSize = max;
                break;
        }
    }

    private static LabelState StateOf(Control control) => States.GetOrCreateValue(control);

    private static TextPlace PlaceOf(Control control, LabelState state)
    {
        if (state.Place is { } known)
        {
            return known;
        }

        TextPlace place = TextPlaces.Of(control);

        // Outside the tree the ancestors are not final yet.
        if (control.IsInsideTree())
        {
            state.Place = place;
        }

        return place;
    }

    private sealed class LabelState
    {
        public TextPlace? Place;
        public bool IsFitting;
        public bool IsCollapsed;
        public string? RawText;
        public Func<bool>? Fits;
        public Control? Minor;
        public int? Ceiling;
    }
}
