using System.Linq;
using Godot;

namespace FontScalerMod.Scaling;

/// <summary>
/// One theme font size of a text control, with the place where its unscaled value is kept.
/// The value lives in the node's metadata because Node.Duplicate copies metadata together with the
/// scaled override. A copy therefore still knows its raw size and is not scaled a second time.
/// </summary>
internal sealed class RawSize
{
    private static readonly RawSize[] None = [];

    private static readonly RawSize[] Plain = [new("font_size")];

    private static readonly RawSize[] RichText =
    [
        new("normal_font_size"),
        new("bold_font_size"),
        new("italics_font_size"),
        new("bold_italics_font_size"),
        new("mono_font_size")
    ];

    private readonly StringName _metaKey;

    private RawSize(string name)
    {
        Name = name;
        _metaKey = "font_scaler_raw_" + name;
    }

    public StringName Name { get; }

    public static RawSize[] SlotsOf(Control control) => control switch
    {
        RichTextLabel => RichText,
        Label or LineEdit or TextEdit => Plain,
        _ => None
    };

    public static RawSize? Find(Control control, StringName name) =>
        SlotsOf(control).FirstOrDefault(slot => slot.Name == name);

    public int? Recall(Control control) =>
        control.HasMeta(_metaKey) ? control.GetMeta(_metaKey).AsInt32() : null;

    /// <summary>Stores the raw size if it differs from the visible one. Unscaled nodes stay untouched.</summary>
    public void Remember(Control control, int rawSize, int visibleSize)
    {
        if (rawSize != visibleSize || control.HasMeta(_metaKey))
        {
            control.SetMeta(_metaKey, rawSize);
        }
    }

    public void Forget(Control control)
    {
        if (control.HasMeta(_metaKey))
        {
            control.RemoveMeta(_metaKey);
        }
    }
}
