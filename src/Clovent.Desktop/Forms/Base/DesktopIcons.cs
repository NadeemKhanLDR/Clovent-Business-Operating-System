using System.Collections.Concurrent;
using DevExpress.Images;
using DevExpress.Utils.Svg;
using DevExpress.XtraEditors;

namespace Clovent.Desktop.Forms.Base;

/// <summary>
/// Assigns DevExpress's own URI-based image-gallery icons to command
/// buttons, so action buttons carry real vector glyphs instead of Unicode
/// text symbols pretending to be icons. Uses only DevExpress's built-in
/// <c>ImageOptions.ImageUri</c> mechanism (the DX Image Gallery) -
/// no second icon framework, no custom-drawn or PNG images. If the gallery
/// is unavailable in a given installation the URI simply resolves to no
/// image and the button falls back to its text caption, so this is always
/// safe to call.
/// </summary>
public static class DesktopIcons
{
    /// <summary>Standard "add/create" gallery icon.</summary>
    public const string Add = "devav/actions/add.svg";

    /// <summary>Standard "edit/pencil" gallery icon.</summary>
    public const string Edit = "devav/actions/edit.svg";

    /// <summary>Standard "apply/check" gallery icon (used for Activate).</summary>
    public const string ActivateIcon = "devav/actions/apply.svg";

    /// <summary>Standard "cancel/disable" gallery icon (used for Deactivate).</summary>
    public const string CancelIcon = "devav/actions/close.svg";

    /// <summary>Standard "refresh" gallery icon.</summary>
    public const string Refresh = "devav/actions/refresh.svg";

    /// <summary>Standard "save" gallery icon.</summary>
    public const string Save = "devav/actions/save.svg";

    /// <summary>Standard "search/magnifier" gallery icon.</summary>
    public const string Search = "devav/actions/search.svg";

    /// <summary>Standard "up arrow" gallery icon.</summary>
    public const string Up = "svgimages/actions/up.svg";

    /// <summary>Standard "down arrow" gallery icon.</summary>
    public const string Down = "svgimages/arrows/movedown.svg";

    /// <summary>Standard "idea / lightbulb" gallery icon.</summary>
    public const string Idea = "svgimages/icon%20builder/business_idea.svg";

    /// <summary>Standard "idea / lightbulb" gallery icon alternative URI.</summary>
    public const string IdeaAlt = "svgimages/icon builder/business_idea.svg";

    /// <summary>Standard "operations / properties / gear" gallery icon.</summary>
    public const string Operations = "svgimages/setup/properties.svg";

    /// <summary>Adds missing glyphs to Back Office commands, including controls added after the screen opens.</summary>
    internal static void ApplyMissingToTree(Control root)
    {
        if (root is SimpleButton button)
        {
            var options = button.ImageOptions;
            if (!options.HasSvgImage && options.Image is null &&
                options.ImageIndex < 0 && string.IsNullOrEmpty(options.ImageUri.Uri))
            {
                options.SvgImage = ImageResourceCache.Default.GetSvgImage(GetCommandIcon(button.Text))
                    ?? ImageResourceCache.Default.GetSvgImage(Operations);
                options.SvgImageSize = new Size(16, 16);
                options.ImageToTextAlignment = ImageAlignToText.LeftCenter;
            }
        }

        // The handler is static, so observing a child control cannot keep the shell alive.
        root.ControlAdded -= ChildControlAdded;
        root.ControlAdded += ChildControlAdded;
        foreach (Control child in root.Controls)
            ApplyMissingToTree(child);
    }

    private static void ChildControlAdded(object? sender, ControlEventArgs e)
    {
        if (e.Control is { } child)
            ApplyMissingToTree(child);
    }

    private static string GetCommandIcon(string caption)
    {
        var text = caption.TrimStart(' ', '&', '+');
        var firstWord = text.Split([' ', '…', '.', ':'], 2)[0].ToUpperInvariant();

        return firstWord switch
        {
            "ADD" or "CREATE" or "NEW" => Add,
            "EDIT" or "UPDATE" or "RENAME" or "CHANGE" => Edit,
            "OK" or "YES" or "CONFIRM" or "APPLY" or "APPROVE" or "ACTIVATE" or "ENABLE" or "SELECT" => ActivateIcon,
            "CANCEL" or "NO" or "CLOSE" or "DEACTIVATE" or "DISABLE" or "REJECT" => CancelIcon,
            "DELETE" or "REMOVE" => "svgimages/icon%20builder/actions_delete.svg",
            "SAVE" => Save,
            "SEARCH" or "FIND" or "FILTER" => Search,
            "REFRESH" or "RELOAD" or "RETRY" or "SYNC" => Refresh,
            "PRINT" => "svgimages/print/print.svg",
            "EXPORT" => "svgimages/export/exportfile.svg",
            "IMPORT" => "svgimages/scheduling/import.svg",
            "CLEAR" or "RESET" => "devav/actions/clear.svg",
            "VIEW" or "SHOW" or "DETAILS" or "PREVIEW" or "GENERATE" => "svgimages/business%20objects/bo_report.svg",
            _ => Operations
        };
    }

    private static readonly ConcurrentDictionary<(string Uri, int Size), Image?> _menuImageCache = new();

    /// <summary>Assigns <paramref name="imageUri"/> to <paramref name="button"/> - a no-op visually if the gallery cannot resolve it.</summary>
    public static void Apply(SimpleButton button, string imageUri)
    {
        button.ImageOptions.ImageUri = imageUri;
        if (button.ImageOptions.SvgImage == null)
        {
            button.ImageOptions.SvgImage = ImageResourceCache.Default.GetSvgImage(imageUri);
        }
    }

    /// <summary>
    /// Renders and caches a crisp vector gallery icon for a WinForms <see cref="ToolStripMenuItem"/>.
    /// Safe to call repeatedly; returns <see langword="null"/> if the URI cannot be resolved.
    /// </summary>
    public static Image? GetMenuImage(string imageUri, int size = 16)
    {
        if (string.IsNullOrWhiteSpace(imageUri) || size <= 0)
            return null;

        return _menuImageCache.GetOrAdd((imageUri, size), static key =>
        {
            var svg = ImageResourceCache.Default.GetSvgImage(key.Uri);
            if (svg is null)
                return null;

            return SvgBitmap.Create(svg).Render(new Size(key.Size, key.Size), null);
        });
    }

    /// <summary>Assigns a cached DevExpress SVG gallery icon to <paramref name="menuItem"/>.</summary>
    public static void Apply(ToolStripMenuItem menuItem, string imageUri, int size = 16)
    {
        menuItem.Image = GetMenuImage(imageUri, size);
        menuItem.ImageScaling = ToolStripItemImageScaling.None;
    }
}
