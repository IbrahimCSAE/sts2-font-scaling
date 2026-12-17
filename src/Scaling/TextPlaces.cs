using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Debug;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.ModdingScreen;
using MegaCrit.Sts2.Core.Nodes.Screens.PotionLab;
using MegaCrit.Sts2.Core.Nodes.Screens.RelicCollection;

namespace FontScalerMod.Scaling;

/// <summary>Finds out where in the game a text stands.</summary>
internal static class TextPlaces
{
    /// <summary>The version, seed and mod count labels in the top right corner.</summary>
    private static readonly HashSet<string> VersionTexts = ["ReleaseInfo", "DebugSeed", "ModdedWarning"];

    /// <summary>
    /// Spots with something else right next to the text, and the largest size that keeps them apart.
    /// The keys are names of a label, a node above it, or such a node's class. nameof only checks
    /// the class when the mod is built, so a class that a game update removes does no harm.
    /// </summary>
    private static readonly Dictionary<string, int> TightSpots = new()
    {
        [nameof(NPower)] = 36,              // The amount on a power icon, beside the next icon's amount.
        ["TypeLabel"] = 24,                 // "Attack" and "Skill" between a card's picture and its text.
        [nameof(NMapLegendItem)] = 36,      // The paper of the map legend ends here.
        [nameof(NAncientNameBanner)] = 28,  // The line under an ancient's name.
        ["RightAlignedStuff"] = 28,         // Date, seed and mode of an earlier run.
        ["ChapterLabel"] = 36,              // Chapter and story line above an epoch.
        ["StoryLabel"] = 28,
        [nameof(NModMenuButton)] = 28,
        [nameof(NRelicCollectionCategory)] = 40, // The longest headings reach the edge of the screen.
        [nameof(NPotionLabCategory)] = 40,
        ["SteamInputPrompt"] = 28           // Already as wide as the space before "Reset to Default".
    };

    public static TextPlace Of(Node label)
    {
        if (VersionTexts.Contains(label.Name.ToString()))
        {
            return new TextPlace(TextGroup.Excluded);
        }

        TextGroup group = TextGroup.General;
        int room = TextPlace.Unlimited;
        for (Node? node = label; node != null; node = node.GetParent())
        {
            // The top bar of a run has an HBoxContainer with the same name as the corner of the run history.
            if (room == TextPlace.Unlimited && node is not HBoxContainer
                && (TightSpots.TryGetValue(node.Name.ToString(), out int size) || TightSpots.TryGetValue(node.GetType().Name, out size)))
            {
                room = size;
            }

            switch (node)
            {
                case NCard:
                    group = TextGroup.Card;
                    break;
                case NDevConsole:
                    return new TextPlace(TextGroup.Excluded);
            }
        }

        return new TextPlace(group, room);
    }
}
