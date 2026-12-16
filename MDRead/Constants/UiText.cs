namespace MDRead.Constants;

/// <summary>
/// Provides all static text displayed by the main window.
/// </summary>
public static class UiText
{
    /// <summary>Gets the File menu header.</summary>
    public const string FileMenu = "_File";

    /// <summary>Gets the New command header.</summary>
    public const string NewMenuItem = "_New";

    /// <summary>Gets the Open command header.</summary>
    public const string OpenMenuItem = "_Open...";

    /// <summary>Gets the recent-files menu header.</summary>
    public const string RecentFilesMenuItem = "Recent files";

    /// <summary>Gets the clear-recent-files command header.</summary>
    public const string ClearRecentFilesMenuItem = "Clear recent _files";

    /// <summary>Gets the Save command header.</summary>
    public const string SaveMenuItem = "_Save";

    /// <summary>Gets the Save As command header.</summary>
    public const string SaveAsMenuItem = "Save _as...";

    /// <summary>Gets the HTML export command header.</summary>
    public const string ExportHtmlMenuItem = "Export _HTML...";

    /// <summary>Gets the desktop-shortcut command header.</summary>
    public const string CreateDesktopShortcutMenuItem = "Create _desktop shortcut";

    /// <summary>Gets the Markdown file-association command header.</summary>
    public const string AssociateMarkdownFilesMenuItem = "_Associate Markdown files";

    /// <summary>Gets the Exit command header.</summary>
    public const string ExitMenuItem = "E_xit";

    /// <summary>Gets the Edit menu header.</summary>
    public const string EditMenu = "_Edit";

    /// <summary>Gets the Undo command header.</summary>
    public const string UndoMenuItem = "_Undo";

    /// <summary>Gets the Redo command header.</summary>
    public const string RedoMenuItem = "_Redo";

    /// <summary>Gets the Cut command header.</summary>
    public const string CutMenuItem = "Cu_t";

    /// <summary>Gets the Copy command header.</summary>
    public const string CopyMenuItem = "_Copy";

    /// <summary>Gets the Paste command header.</summary>
    public const string PasteMenuItem = "_Paste";

    /// <summary>Gets the Select All command header.</summary>
    public const string SelectAllMenuItem = "Select _All";

    /// <summary>Gets the View menu header.</summary>
    public const string ViewMenu = "_View";

    /// <summary>Gets the Markdown source tab header.</summary>
    public const string MarkdownTabHeader = "Markdown";

    /// <summary>Gets the rendered HTML tab header.</summary>
    public const string HtmlTabHeader = "HTML";

    /// <summary>Gets the Back command header.</summary>
    public const string BackMenuItem = "_Back";

    /// <summary>Gets the Reload command header.</summary>
    public const string ReloadMenuItem = "_Reload";

    /// <summary>Gets the reopen-last-document menu header.</summary>
    public const string ReopenLastDocumentMenuItem = "_Reopen last document on startup";

    /// <summary>Gets the light-theme command header.</summary>
    public const string LightThemeMenuItem = "_Light theme";

    /// <summary>Gets the dark-theme command header.</summary>
    public const string DarkThemeMenuItem = "_Dark theme";

    /// <summary>Gets the Help menu header.</summary>
    public const string HelpMenu = "_Help";

    /// <summary>Gets the About command header.</summary>
    public const string AboutMenuItem = "About MDRead";

    /// <summary>Gets the New command shortcut text.</summary>
    public const string NewShortcut = "Ctrl+N";

    /// <summary>Gets the Open command shortcut text.</summary>
    public const string OpenShortcut = "Ctrl+O";

    /// <summary>Gets the Back command shortcut text.</summary>
    public const string BackShortcut = "Alt+Left Arrow";

    /// <summary>Gets the Save command shortcut text.</summary>
    public const string SaveShortcut = "Ctrl+S";

    /// <summary>Gets the Save As command shortcut text.</summary>
    public const string SaveAsShortcut = "Ctrl+Shift+S";

    /// <summary>Gets the Undo command shortcut text.</summary>
    public const string UndoShortcut = "Ctrl+Z";

    /// <summary>Gets the Redo command shortcut text.</summary>
    public const string RedoShortcut = "Ctrl+Y";

    /// <summary>Gets the Cut command shortcut text.</summary>
    public const string CutShortcut = "Ctrl+X";

    /// <summary>Gets the Copy command shortcut text.</summary>
    public const string CopyShortcut = "Ctrl+C";

    /// <summary>Gets the Paste command shortcut text.</summary>
    public const string PasteShortcut = "Ctrl+V";

    /// <summary>Gets the Select All command shortcut text.</summary>
    public const string SelectAllShortcut = "Ctrl+A";

    /// <summary>Gets the level-one heading button text.</summary>
    public const string Heading1Button = "H1";

    /// <summary>Gets the level-two heading button text.</summary>
    public const string Heading2Button = "H2";

    /// <summary>Gets the level-three heading button text.</summary>
    public const string Heading3Button = "H3";

    /// <summary>Gets the level-four heading button text.</summary>
    public const string Heading4Button = "H4";

    /// <summary>Gets the bold button text.</summary>
    public const string BoldButton = "B";

    /// <summary>Gets the italic button text.</summary>
    public const string ItalicButton = "I";

    /// <summary>Gets the underline button text.</summary>
    public const string UnderlineButton = "U";

    /// <summary>Gets the strikethrough button text.</summary>
    public const string StrikethroughButton = "S";

    /// <summary>Gets the link button text.</summary>
    public const string LinkButton = "Link";

    /// <summary>Gets the image button text.</summary>
    public const string ImageButton = "Image";

    /// <summary>Gets the unordered-list button text.</summary>
    public const string ListButton = "List";

    /// <summary>Gets the ordered-list button text.</summary>
    public const string NumberedListButton = "1.";

    /// <summary>Gets the inline-code button text.</summary>
    public const string CodeButton = "Code";

    /// <summary>Gets the code-block button text.</summary>
    public const string CodeBlockButton = "Block";

    /// <summary>Gets the blockquote button text.</summary>
    public const string QuoteButton = "Quote";

    /// <summary>Gets the horizontal-rule button text.</summary>
    public const string RuleButton = "Rule";

    /// <summary>Gets the word-wrap switch text.</summary>
    public const string WordWrapButton = "Wrap";

    /// <summary>Gets the label for the search term.</summary>
    public const string FindLabel = "Find";

    /// <summary>Gets the label for the replacement text.</summary>
    public const string ReplaceLabel = "Replace with";

    /// <summary>Gets the button text for finding the previous match.</summary>
    public const string FindPreviousButton = "Previous";

    /// <summary>Gets the button text for finding the next match.</summary>
    public const string FindNextButton = "Next";

    /// <summary>Gets the button text for replacing the selected match.</summary>
    public const string ReplaceMatchButton = "Replace";

    /// <summary>Gets the button text for replacing all matches.</summary>
    public const string ReplaceAllButton = "Replace All";

    /// <summary>Gets the button text for closing the search bar.</summary>
    public const string CloseSearchButton = "Close";

    /// <summary>Gets the message shown when the search term has no matches.</summary>
    public const string NoSearchMatches = "No matches";

    /// <summary>Gets the format for the location of the current search match.</summary>
    public const string SearchMatchLocation = "Line {0}, column {1}";

    /// <summary>Gets the confirmation shown when the last match was replaced.</summary>
    public const string LastSearchMatchReplaced = "Last match replaced";

    /// <summary>Gets the confirmation shown after replacing all matches.</summary>
    public const string AllSearchMatchesReplaced = "All matches replaced";

    /// <summary>Gets the HTML synchronization button text.</summary>
    public const string SynchronizeHtmlButton = "Sync HTML";

    /// <summary>Gets the Markdown synchronization button text.</summary>
    public const string SynchronizeMarkdownButton = "Sync Markdown";

    /// <summary>Gets the level-one heading tooltip.</summary>
    public const string Heading1ToolTip = "Heading 1";

    /// <summary>Gets the level-two heading tooltip.</summary>
    public const string Heading2ToolTip = "Heading 2";

    /// <summary>Gets the level-three heading tooltip.</summary>
    public const string Heading3ToolTip = "Heading 3";

    /// <summary>Gets the level-four heading tooltip.</summary>
    public const string Heading4ToolTip = "Heading 4";

    /// <summary>Gets the bold tooltip.</summary>
    public const string BoldToolTip = "Bold";

    /// <summary>Gets the italic tooltip.</summary>
    public const string ItalicToolTip = "Italic";

    /// <summary>Gets the underline tooltip.</summary>
    public const string UnderlineToolTip = "Underline (HTML)";

    /// <summary>Gets the strikethrough tooltip.</summary>
    public const string StrikethroughToolTip = "Strikethrough";

    /// <summary>Gets the link tooltip.</summary>
    public const string LinkToolTip = "Link";

    /// <summary>Gets the image tooltip.</summary>
    public const string ImageToolTip = "Image";

    /// <summary>Gets the unordered-list tooltip.</summary>
    public const string ListToolTip = "Bulleted list";

    /// <summary>Gets the ordered-list tooltip.</summary>
    public const string NumberedListToolTip = "Numbered list";

    /// <summary>Gets the inline-code tooltip.</summary>
    public const string CodeToolTip = "Inline code";

    /// <summary>Gets the code-block tooltip.</summary>
    public const string CodeBlockToolTip = "Code block";

    /// <summary>Gets the blockquote tooltip.</summary>
    public const string QuoteToolTip = "Blockquote";

    /// <summary>Gets the horizontal-rule tooltip.</summary>
    public const string RuleToolTip = "Horizontal rule";

    /// <summary>Gets the word-wrap switch tooltip.</summary>
    public const string WordWrapToolTip = "Toggle word wrap";

    /// <summary>Gets the HTML synchronization button tooltip.</summary>
    public const string SynchronizeHtmlToolTip = "Highlight the current Markdown line in the HTML preview";

    /// <summary>Gets the Markdown synchronization button tooltip.</summary>
    public const string SynchronizeMarkdownToolTip = "Highlight the source of the text selected in the HTML preview";
}
