using Microsoft.UI.Xaml.Controls;
using SmartClipboard.Core.Packs;

namespace SmartClipboard.WinUI.Dialogs;

/// <summary>
/// Import preview checklist: one checkbox per pack template (all pre-checked)
/// plus the duplicate conflict policy. Nothing is written until the user
/// confirms, and <see cref="SelectedIds"/> / <see cref="Policy"/> describe the
/// confirmed choice for <see cref="TemplatePackService.ImportAsync"/>.
/// </summary>
public sealed partial class ImportPackDialog : ContentDialog
{
    public ImportConflictPolicy Policy { get; private set; } = ImportConflictPolicy.KeepBoth;

    public IReadOnlyCollection<string> SelectedIds { get; private set; } = Array.Empty<string>();

    public ImportPackDialog(TemplatePack pack)
    {
        InitializeComponent();

        foreach (var template in pack.Templates)
        {
            TemplatePanel.Children.Add(new CheckBox
            {
                Content = string.IsNullOrWhiteSpace(template.Title) ? "(untitled)" : template.Title,
                Tag = template.Id,
                IsChecked = true,
            });
        }

        if (pack.Templates.Count == 0)
        {
            TemplatePanel.Children.Add(new TextBlock
            {
                Text = "This pack contains no templates.",
                Opacity = 0.7,
            });
            IsPrimaryButtonEnabled = false;
        }
    }

    private void OnPrimaryButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
    {
        Policy = SkipRadio.IsChecked == true
            ? ImportConflictPolicy.SkipDuplicates
            : OverwriteRadio.IsChecked == true
                ? ImportConflictPolicy.OverwriteMatching
                : ImportConflictPolicy.KeepBoth;

        SelectedIds = TemplatePanel.Children
            .OfType<CheckBox>()
            .Where(c => c.IsChecked == true)
            .Select(c => (string)c.Tag)
            .ToArray();

        if (SelectedIds.Count == 0)
        {
            args.Cancel = true;
        }
    }
}
