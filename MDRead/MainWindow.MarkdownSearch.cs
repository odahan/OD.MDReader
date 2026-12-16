using MDRead.Constants;
using MDRead.Markdown;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace MDRead;

public partial class MainWindow
{
    private MarkdownSourceRange? _markdownSearchMatch;
    private MarkdownRangeHighlight? _markdownSearchHighlight;

    /// <summary>Opens the Markdown search bar in find mode.</summary>
    private void Find_Executed(object sender, ExecutedRoutedEventArgs eventArgs) =>
        OpenMarkdownSearch(showReplacement: false);

    /// <summary>Opens the Markdown search bar in replace mode.</summary>
    private void Replace_Executed(object sender, ExecutedRoutedEventArgs eventArgs) =>
        OpenMarkdownSearch(showReplacement: true);

    /// <summary>Opens the search bar and uses the current single-line selection as a search term.</summary>
    private void OpenMarkdownSearch(bool showReplacement)
    {
        if (MarkdownEditor.IsKeyboardFocusWithin
            && MarkdownEditor.SelectedText is { Length: > 0 } selection
            && !selection.Contains('\r') && !selection.Contains('\n'))
        {
            MarkdownFindText.Text = selection;
        }

        MarkdownSearchBar.Visibility = Visibility.Visible;
        MarkdownReplaceRow.Visibility = showReplacement ? Visibility.Visible : Visibility.Collapsed;
        MarkdownFindText.Focus();
        MarkdownFindText.SelectAll();
    }

    /// <summary>Handles search navigation and dismissal within the Markdown tab.</summary>
    private void MarkdownPane_PreviewKeyDown(object sender, KeyEventArgs eventArgs)
    {
        if (MarkdownSearchBar.Visibility != Visibility.Visible)
        {
            return;
        }

        if (eventArgs.Key == Key.Escape && Keyboard.Modifiers == ModifierKeys.None)
        {
            CloseMarkdownSearch_Click(sender, eventArgs);
            eventArgs.Handled = true;
        }
        else if (eventArgs.Key == Key.Enter && MarkdownFindText.IsKeyboardFocusWithin
                 && Keyboard.Modifiers is ModifierKeys.None or ModifierKeys.Shift)
        {
            FindMarkdownMatch(backwards: Keyboard.Modifiers == ModifierKeys.Shift);
            eventArgs.Handled = true;
        }
    }

    /// <summary>Dismisses the search bar and restores editor focus.</summary>
    private void CloseMarkdownSearch_Click(object sender, RoutedEventArgs eventArgs)
    {
        MarkdownSearchBar.Visibility = Visibility.Collapsed;
        ClearMarkdownSearchMatch();
        MarkdownEditor.Focus();
    }

    /// <summary>Clears the previous search result when the query or document changes.</summary>
    private void MarkdownSearch_TextChanged(object sender, TextChangedEventArgs eventArgs)
    {
        ClearMarkdownSearchMatch();
        if (MarkdownSearchStatus is not null)
        {
            MarkdownSearchStatus.Text = string.Empty;
        }
    }

    /// <summary>Finds the next occurrence of the search term.</summary>
    private void FindNext_Click(object sender, RoutedEventArgs eventArgs) => FindMarkdownMatch();

    /// <summary>Finds the previous occurrence of the search term.</summary>
    private void FindPrevious_Click(object sender, RoutedEventArgs eventArgs) =>
        FindMarkdownMatch(backwards: true);

    /// <summary>Replaces the selected match and finds the following occurrence.</summary>
    private void ReplaceMatch_Click(object sender, RoutedEventArgs eventArgs)
    {
        if (MarkdownFindText.Text.Length == 0)
        {
            return;
        }

        if ((_markdownSearchMatch ?? LocateMarkdownMatch(backwards: false)) is not { } match)
        {
            MarkdownSearchStatus.Text = UiText.NoSearchMatches;
            return;
        }

        ClearMarkdownSearchMatch();
        var replacement = MarkdownReplacementText.Text;
        MarkdownEditor.Select(match.Start, match.End - match.Start);
        MarkdownEditor.SelectedText = replacement;
        MarkdownEditor.Select(match.Start + replacement.Length, 0);
        FindMarkdownMatch(emptyResult: UiText.LastSearchMatchReplaced);
    }

    /// <summary>Replaces every occurrence in a single undoable editor change.</summary>
    private void ReplaceAll_Click(object sender, RoutedEventArgs eventArgs)
    {
        var query = MarkdownFindText.Text;
        if (query.Length == 0)
        {
            return;
        }

        var source = MarkdownEditor.Text;
        if (!source.Contains(query, StringComparison.OrdinalIgnoreCase))
        {
            MarkdownSearchStatus.Text = UiText.NoSearchMatches;
            return;
        }

        var updated = source.Replace(query, MarkdownReplacementText.Text, StringComparison.OrdinalIgnoreCase);
        if (!string.Equals(source, updated, StringComparison.Ordinal))
        {
            var caret = MarkdownEditor.SelectionStart;
            MarkdownEditor.SelectAll();
            MarkdownEditor.SelectedText = updated;
            MarkdownEditor.Select(Math.Min(caret, updated.Length), 0);
            ScrollMarkdownTo(MarkdownEditor.CaretIndex);
        }

        ClearMarkdownSearchMatch();
        MarkdownSearchStatus.Text = UiText.AllSearchMatchesReplaced;
    }

    /// <summary>Shows the current match even while the search field or a button has focus.</summary>
    private void FindMarkdownMatch(bool backwards = false, string emptyResult = UiText.NoSearchMatches)
    {
        if (MarkdownFindText.Text.Length == 0)
        {
            return;
        }

        var next = LocateMarkdownMatch(backwards);
        ClearMarkdownSearchMatch();
        if (next is not { } match)
        {
            MarkdownSearchStatus.Text = emptyResult;
            return;
        }

        _markdownSearchMatch = match;
        MarkdownEditor.Select(match.Start, match.End - match.Start);
        ScrollMarkdownTo(match.Start);
        _markdownSearchHighlight = MarkdownRangeHighlight.Show(MarkdownEditor, match);

        var line = MarkdownEditor.GetLineIndexFromCharacterIndex(match.Start);
        if (line >= 0)
        {
            var column = match.Start - MarkdownEditor.GetCharacterIndexFromLineIndex(line);
            MarkdownSearchStatus.Text = string.Format(CultureInfo.CurrentCulture, UiText.SearchMatchLocation, line + 1, column + 1);
        }
    }

    /// <summary>Locates a literal, case-insensitive match, wrapping at the ends of the document.</summary>
    private MarkdownSourceRange? LocateMarkdownMatch(bool backwards)
    {
        var query = MarkdownFindText.Text.AsSpan();
        var text = MarkdownEditor.Text.AsSpan();
        int match;
        if (backwards)
        {
            var start = _markdownSearchMatch?.Start ?? MarkdownEditor.SelectionStart;
            match = text[..start].LastIndexOf(query, StringComparison.OrdinalIgnoreCase);
            if (match < 0)
            {
                match = text.LastIndexOf(query, StringComparison.OrdinalIgnoreCase);
            }
        }
        else
        {
            var start = _markdownSearchMatch?.End ?? (MarkdownEditor.SelectionStart + MarkdownEditor.SelectionLength);
            match = text[start..].IndexOf(query, StringComparison.OrdinalIgnoreCase);
            match = match >= 0 ? start + match : text.IndexOf(query, StringComparison.OrdinalIgnoreCase);
        }

        return match < 0 ? null : new MarkdownSourceRange(match, match + query.Length);
    }

    /// <summary>Removes the previous result and its visual highlight.</summary>
    private void ClearMarkdownSearchMatch()
    {
        _markdownSearchMatch = null;
        _markdownSearchHighlight?.Remove();
        _markdownSearchHighlight = null;
    }
}
