using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Screens.Settings;
using MegaCrit.Sts2.addons.mega_text;

namespace FontScalerMod.UI;

/// <summary>Adds rows below "Language" in Settings > General, built from the game's own parts.</summary>
internal static class SettingsRowBuilder
{
    /// <summary>Adds all rows, or none if anything goes wrong.</summary>
    public static void AddRows(NSettingsPanel panel)
    {
        Node content = panel.GetNode("VBoxContainer");
        Control languageRow = content.GetNode<Control>("LanguageLine");
        Control divider = content.GetChildren().OfType<ColorRect>().First();

        List<Control> added = new();
        try
        {
            foreach (SettingsRow row in TextSizeRows.All)
            {
                NTextSizePaginator paginator = NTextSizePaginator.Create(row);
                Insert((Control)divider.Duplicate());
                Insert(CreateRow(row, paginator, languageRow));

                // Godot swallows exceptions from _Ready. If that failed, this call fails too.
                paginator.Refresh();
            }
        }
        catch
        {
            added.ForEach(node => node.Free());
            throw;
        }

        void Insert(Control node)
        {
            added.Add(node);
            content.AddChild(node);
            content.MoveChild(node, languageRow.GetIndex() + added.Count);
        }
    }

    private static MarginContainer CreateRow(SettingsRow row, NTextSizePaginator paginator, Control model)
    {
        MarginContainer container = new()
        {
            Name = $"FontScaler_{row.Name}",
            CustomMinimumSize = model.CustomMinimumSize
        };
        foreach (string margin in new[] { "margin_left", "margin_right" })
        {
            container.AddThemeConstantOverride(margin, model.GetThemeConstant(margin));
        }

        MegaRichTextLabel label = (MegaRichTextLabel)model.GetNode("Label").Duplicate();
        label.Text = row.Title.GetFormattedText();
        label.MouseFilter = Control.MouseFilterEnum.Ignore;
        container.AddChild(label);
        container.AddChild(paginator);

        HoverTip tip = new(row.Title, row.Description);
        container.MouseEntered += () => Hook.Run(() => ShowTip(container, tip));
        container.MouseExited += () => Hook.Run(() => NHoverTipSet.Remove(container));
        return container;
    }

    /// <summary>
    /// Puts the tip beside the row like the game does. An enlarged tip can be too wide for that and
    /// goes below the row, so that the value and the arrows stay visible.
    /// </summary>
    private static void ShowTip(Control row, HoverTip tip)
    {
        if (NHoverTipSet.CreateAndShow(row, tip) is { } tipSet)
        {
            float tipWidth = tipSet.GetChild<Control>(0).Size.X;
            bool fitsBeside = row.GlobalPosition.X + row.Size.X + tipWidth <= row.GetViewportRect().Size.X;
            tipSet.GlobalPosition = row.GlobalPosition + new Vector2(row.Size.X, fitsBeside ? -60f : row.Size.Y);
        }
    }
}
