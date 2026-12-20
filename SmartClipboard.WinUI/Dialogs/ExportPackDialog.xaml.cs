using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using SmartClipboard.Core.Packs;
using SmartClipboard.Core.Templates;

namespace SmartClipboard.WinUI.Dialogs;

/// <summary>
/// Export filter dialog: all templates, one tag, or an explicit checklist of
/// templates. On confirmation <see cref="Filter"/> carries the selection for
/// <see cref="TemplatePackService.ExportAsync"/>.
/// </summary>
public sealed partial class ExportPackDialog : ContentDialog
{
    public TemplatePackFilter? Filter { get; private set; }

    public ExportPackDialog(IReadOnlyList<TemplateSummary> summaries)
    {
        InitializeComponent();

        foreach (var tag in summaries
                     .SelectMany(s => s.Tags)
                     .Distinct(StringComparer.OrdinalIgnoreCase)
                     .OrderBy(t => t, StringComparer.OrdinalIgnoreCase))
        {
            TagCombo.Items.Add(tag);
        }

        if (TagCombo.Items.Count > 0)
        {
            TagCombo.SelectedIndex = 0;
        }
        else
        {
            TagRadio.IsEnabled = false;
        }

        foreach (var summary in summaries)
        {
            SelectionPanel.Children.Add(new CheckBox
            {
                Content = string.IsNullOrWhiteSpace(summary.Title) ? "(untitled)" : summary.Title,
                Tag = summary.Id,
                IsChecked = true,
            });
        }

        if (summaries.Count == 0)
        {
            SelectionRadio.IsEnabled = false;
        }
    }

    private void OnFilterChanged(object sender, RoutedEventArgs e)
    {
        TagCombo.Visibility = TagRadio.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        SelectionScroll.Visibility = SelectionRadio.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnPrimaryButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
    {
        if (TagRadio.IsChecked == true)
        {
            if (TagCombo.SelectedItem is not string tag)
            {
                args.Cancel = true;
                return;
            }

            Filter = new TemplatePackFilter(TemplatePackFilterMode.Tags) { Tags = new[] { tag } };
            return;
        }

        if (SelectionRadio.IsChecked == true)
        {
            var ids = SelectionPanel.Children
                .OfType<CheckBox>()
                .Where(c => c.IsChecked == true)
                .Select(c => (string)c.Tag)
                .ToArray();
            if (ids.Length == 0)
            {
                args.Cancel = true;
                return;
            }

            Filter = new TemplatePackFilter(TemplatePackFilterMode.SelectedIds) { Ids = ids };
            return;
        }

        Filter = TemplatePackFilter.All;
    }
}
