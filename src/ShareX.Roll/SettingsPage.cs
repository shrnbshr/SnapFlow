using static ShareX.Roll.Localization.UiText;
// GPL-3.0-or-later. In-window preferences and scrolling option presentation.
using ShareX.HelpersLib;
using ShareX.ScreenCaptureLib;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace ShareX.Roll;

internal sealed class SettingsPage : UserControl, IBackdropCachingScope
{
    internal event EventHandler? ReturnRequested;
    internal event Action<CapturePalette>? AppearancePreview;
    internal event Action<bool>? MotionPreview;
    internal event Action<bool>? TransparencyPreview;
    private readonly ApplicationPreferences draft;
    private readonly Func<ApplicationPreferences, ScrollingCaptureOptions, string?> savePreferences;
    private readonly ScrollingOptionsEditor scrollingEditor;
    private readonly SettingsReveal scrollingReveal;
    private readonly SaveLocationOptions saveLocation;
    private readonly Dictionary<string, ShortcutRecorder> recorders = new();
    private readonly Dictionary<AppearanceMode, ThemeOption> themes = new();
    private readonly TableLayoutPanel heading;
    private readonly TableLayoutPanel footer;
    private readonly TableLayoutPanel scrollCanvas = new BackgroundLayout { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, Margin = Padding.Empty };
    private bool arrangingPage, initializing = true, restoring;
    private readonly DescriptionLabel feedback = new() { Name = "settingsFeedback", AutoSize = true, Dock = DockStyle.Fill, Tag = "secondary", Margin = new Padding(0, 10, 0, 8) };
    private readonly Button save = ActionButton("saveSettingsButton", L("SaveReturn"), 124);
    private readonly Button cancel = ActionButton("cancelSettingsButton", L("Cancel"), 76);
    private readonly SettingsViewport scroller = new() { AutoScroll = true, Margin = Padding.Empty };
    private readonly SettingsScrollHost scrollHost;
    private readonly TableLayoutPanel content = new BackgroundLayout { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, Margin = Padding.Empty };
    private readonly TableLayoutPanel generalColumn = CreateColumn("settingsGeneralColumn");
    private readonly TableLayoutPanel referenceColumn = CreateColumn("settingsReferenceColumn");
    private bool wideLayout;
    private readonly TableLayoutPanel shortcuts = new();
    private readonly List<ModeGlyph> glyphs = new();
    private readonly MotionToggle motion = new() { Name = "animationsToggle", Size = new Size(46, 28), AccessibleName = L("Motion") };
    private readonly MotionToggle transparency = new() { Name = "transparencyToggle", Size = new Size(46, 28), AccessibleName = L("Transparency") };
    private readonly Label transparencyTitle = new() { Text = L("Transparency"), AutoSize = true, Margin = Padding.Empty };
    private readonly DescriptionLabel transparencyHint = new() { Name = "transparencyHint", AutoSize = true, Tag = "secondary", Margin = new Padding(0, 2, 0, 0) };
    private readonly SettingsChoice style = new() { Name = "softwareStyleSelector", Width = 220, DropDownWidth = 220 };
    private readonly SettingsChoice language = new() { Name = "languageSelector", Width = 220, DropDownWidth = 380, MaxDropDownItems = 12, Anchor = AnchorStyles.Right, Margin = Padding.Empty };

    internal SettingsPage(ApplicationPreferences preferences, ScrollingCaptureOptions scrollingOptions, Func<ApplicationPreferences, ScrollingCaptureOptions, string?> savePreferences)
    {
        SuspendLayout();
        content.SuspendLayout();
        generalColumn.SuspendLayout();
        referenceColumn.SuspendLayout();
        scrollCanvas.SuspendLayout();
        shortcuts.SuspendLayout();
        Name = "SettingsPage";
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Microsoft YaHei UI", 11f);
        Size = new Size(960, 720);
        draft = preferences.Clone();
        this.savePreferences = savePreferences;
        scrollHost = new SettingsScrollHost(scroller) { Dock = DockStyle.Fill, Margin = Padding.Empty, PresentScrollFrame = PresentScrollFrame };

        heading = new() { Name = "heading", Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1, RowCount = 1, Margin = Padding.Empty };
        heading.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        FlowLayoutPanel title = new() { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true, Margin = Padding.Empty };
        title.Controls.Add(new Label { Name = "settingsTitle", Text = L("Settings"), Font = new Font(Font.FontFamily, 18, FontStyle.Bold), AutoSize = true, Margin = new Padding(0, 0, 0, 5) });
        title.Controls.Add(new DescriptionLabel { Text = L("SettingsSubtitle"), AutoSize = true, Tag = "secondary", Margin = Padding.Empty });
        title.SizeChanged += (_, _) => WrapLabels(title, title.ClientSize.Width);
        heading.Controls.Add(title, 0, 0);

        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        content.RowCount = 2;
        content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        content.Controls.Add(generalColumn, 0, 0);
        content.Controls.Add(referenceColumn, 0, 1);
        generalColumn.TabIndex = 0;
        referenceColumn.TabIndex = 1;
        TableLayoutPanel section = generalColumn;
        void Add(Control control)
        {
            int row = section.RowCount++;
            control.TabIndex = row;
            section.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            section.Controls.Add(control, 0, row);
        }
        Add(SectionHeading(L("Appearance"), ""));
        SettingsGroup styleRow = new() { Name = "softwareStyleRow", Dock = DockStyle.Top };
        SettingsLayout.ConfigureOption(styleRow, new Label { Text = Localization.Strings.SoftwareStyle }, new Label { Visible = false }, style);
        SettingsLayout.SetBottomGap(styleRow);
        style.AccessibleName = Localization.Strings.SoftwareStyle;
        style.Items.AddRange([Localization.Strings.SoftwareStyleDefault, Localization.Strings.SoftwareStyleClaude,
            Localization.Strings.SoftwareStyleMaterialYou, Localization.Strings.SoftwareStyleWinUI,
            Localization.Strings.SoftwareStyleMetroClassic]);
        style.SelectedIndex = (int)draft.Style;
        style.SelectedIndexChanged += (_, _) =>
        {
            if (style.SelectedIndex < 0 || restoring) return;
            draft.Style = (SoftwareStyle)style.SelectedIndex;
            PreviewAppearance();
        };
        Add(styleRow);
        TableLayoutPanel appearance = new() { Name = "appearanceOptions", ColumnCount = 5, RowCount = 1, Dock = DockStyle.Top, Height = 88, Margin = new Padding(0, 0, 0, SettingsLayout.Gap) };
        for (int i = 0; i < 3; i++)
        {
            AppearanceMode mode = (AppearanceMode)i;
            appearance.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 3));
            if (i < 2) appearance.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, SettingsLayout.Gap));
            ThemeOption option = new()
            {
                Name = "theme" + mode, Mode = mode, Text = new[] { L("SystemTheme"), L("Light"), L("Dark") }[i],
                Dock = DockStyle.Fill, Margin = Padding.Empty,
                Checked = draft.Appearance == mode, TabIndex = i
            };
            option.AccessibleName = option.Text + L("AppearanceSuffix");
            option.CheckedChanged += (_, _) =>
            {
                if (!option.Checked) return;
                draft.Appearance = mode;
                if (!restoring) PreviewAppearance();
            };
            themes.Add(mode, option);
            appearance.Controls.Add(option, i * 2, 0);
        }
        Add(appearance);
        SettingsGroup transparencyRow = new() { Name = "transparencyRow", Dock = DockStyle.Top };
        transparencyHint.Font = new Font(Font.FontFamily, 10);
        FlowLayoutPanel transparencyCaption = SettingsLayout.ConfigureOption(transparencyRow, transparencyTitle, transparencyHint, transparency);
        transparencyCaption.Name = "transparencyCaption";
        transparencyCaption.Cursor = Cursors.Hand;
        SettingsLayout.SetBottomGap(transparencyRow);
        transparency.Checked = draft.TransparencyEnabled;
        transparency.CheckedChanged += (_, _) =>
        {
            draft.TransparencyEnabled = transparency.Checked;
            if (restoring) return;
            TransparencyPreview?.Invoke(transparency.Checked);
            ShowFeedback(L("TransparencyPreview"));
        };
        foreach (Control caption in new Control[] { transparencyCaption, transparencyTitle, transparencyHint })
            caption.Click += (_, _) =>
            {
                if (!transparency.Enabled) return;
                transparency.Focus();
                transparency.Checked = !transparency.Checked;
            };
        Add(transparencyRow);
        SettingsGroup motionRow = new() { Name = "motionRow", Dock = DockStyle.Top };
        SettingsLayout.ConfigureOption(motionRow, new Label { Text = L("Motion") },
            new DescriptionLabel { Text = L("MotionHint"), Tag = "secondary", Font = new Font(Font.FontFamily, 10) }, motion);
        SettingsLayout.SetBottomGap(motionRow);
        motion.Checked = draft.AnimationsEnabled;
        motion.CheckedChanged += (_, _) =>
        {
            draft.AnimationsEnabled = motion.Checked;
            if (restoring) return;
            MotionPreview?.Invoke(motion.Checked);
            ShowFeedback(L("MotionPreview"));
        };
        Add(motionRow);
        SettingsGroup languageRow = new() { Name = "languageRow", Dock = DockStyle.Top };
        SettingsLayout.ConfigureOption(languageRow, new Label { Text = L("Language") },
            new DescriptionLabel { Text = L("LanguageHint"), Tag = "secondary", Font = new Font(Font.FontFamily, 10) }, language);
        SettingsLayout.SetBottomGap(languageRow, SettingsLayout.SectionGap);
        language.Items.AddRange(UiLanguage.Options.Cast<object>().ToArray());
        language.AccessibleName = L("Language");
        language.SelectedItem = UiLanguage.Options.Single(option => option.Mode == draft.Language);
        language.SelectedIndexChanged += (_, _) =>
        {
            draft.Language = ((LanguageOption)language.SelectedItem!).Mode;
            ShowFeedback(L("LanguageFeedback"));
        };
        Add(languageRow);
        Add(SectionHeading(L("Saving"), ""));
        saveLocation = new SaveLocationOptions(draft) { Dock = DockStyle.Top };
        SettingsLayout.SetBottomGap(saveLocation);
        SettingsLayout.MatchOptionHeights(this, styleRow, transparencyRow, motionRow, languageRow, saveLocation.Header);
        saveLocation.Changed += (_, _) => ShowFeedback(L("Unsaved"));
        Add(saveLocation);
        SettingsGroup scrollingRow = new() { Name = "scrollingOptionsRow", DrawDividers = false, Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1, RowCount = 2, Padding = Padding.Empty, Margin = new Padding(0, 0, 0, SettingsLayout.SectionGap) };
        scrollingRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        scrollingRow.RowStyles.Add(new RowStyle(SizeType.Absolute, SettingsLayout.RowHeight));
        scrollingRow.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        SettingsDisclosure scrollingHeader = new() { Name = "scrollingOptionsButton", Text = L("Scroll"), AccessibleName = L("Scroll"), Dock = DockStyle.Fill, Margin = Padding.Empty };
        scrollingEditor = new ScrollingOptionsEditor(scrollingOptions) { Visible = false };
        scrollingReveal = new SettingsReveal(scrollingEditor) { PresentFrame = PresentScrollFrame };
        scrollingReveal.Margin = new Padding(SettingsLayout.Inset, 0, SettingsLayout.Inset, 0);
        scrollingEditor.Changed += (_, _) => ShowFeedback(L("Unsaved"));
        scrollingHeader.Click += (_, _) => ToggleScrolling(scrollingHeader);
        scrollingRow.Controls.Add(scrollingHeader, 0, 0);
        scrollingRow.Controls.Add(scrollingReveal, 0, 1);
        Add(scrollingRow);
        section = referenceColumn;
        Add(SectionHeading(L("Shortcuts"), L("ShortcutsHint")));
        shortcuts.Name = "shortcutList";
        shortcuts.Dock = DockStyle.Top;
        shortcuts.AutoSize = true;
        shortcuts.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        shortcuts.ColumnCount = 1;
        shortcuts.RowCount = ApplicationPreferences.Actions.Length;
        shortcuts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        SettingsLayout.SetBottomGap(shortcuts);
        int index = 0;
        foreach (CaptureShortcut action in ApplicationPreferences.Actions)
        {
            shortcuts.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            SettingsGroup row = new()
            {
                Name = action.Kind + "ShortcutRow", Dock = DockStyle.Top,
                AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(0, SettingsLayout.RowHeight), ColumnCount = 4, RowCount = 1,
                // The recorder already reserves a 6px shadow halo above and below its face.
                Padding = new Padding(SettingsLayout.Inset, 6, SettingsLayout.Inset, 6)
            };
            SettingsLayout.SetBottomGap(row, index < ApplicationPreferences.Actions.Length - 1 ? SettingsLayout.Gap : 0);
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 32));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 232));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 48));
            row.RowStyles.Add(new RowStyle(SizeType.Absolute, ButtonSpacing.ToolHeight));
            ModeGlyph glyph = new() { Kind = action.Kind, Dock = DockStyle.Fill, Margin = new Padding(0, 0, 10, 0), TabStop = false };
            glyphs.Add(glyph);
            Label label = new() { Text = action.Title, AutoSize = true, Anchor = AnchorStyles.Left, Margin = Padding.Empty };
            ShortcutRecorder recorder = new()
            {
                Name = action.Kind + "Shortcut", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 8, 0),
                AccessibleName = action.Title + L("ShortcutSuffix")
            };
            recorder.SetShortcut(draft.Shortcuts[action.Kind]);
            ShortcutClearButton clear = new()
            {
                Name = action.Kind + "Clear", Anchor = AnchorStyles.None,
                Margin = Padding.Empty,
                AccessibleName = L("ClearPrefix") + action.Title + L("ShortcutSuffix"),
                AccessibleDescription = L("DisableDescription"),
                Enabled = recorder.Shortcut != Keys.None
            };
            void ResizeShortcutRow()
            {
                if (recorder.IsHandleCreated)
                    row.RowStyles[0].Height = Math.Max(recorder.PreferredSize.Height, Math.Max(label.PreferredSize.Height, clear.Height));
            }
            recorder.HandleCreated += (_, _) => ResizeShortcutRow();
            recorder.FontChanged += (_, _) => ResizeShortcutRow();
            recorder.DpiChangedAfterParent += (_, _) => ResizeShortcutRow();
            recorder.Changed += (_, _) =>
            {
                draft.Shortcuts[action.Kind] = recorder.Shortcut;
                clear.Enabled = recorder.Shortcut != Keys.None;
                ShowFeedback(L("Unsaved"));
            };
            clear.Click += (_, _) => recorder.SetShortcut(Keys.None);
            recorders.Add(action.Kind, recorder);
            row.Controls.Add(glyph, 0, 0);
            row.Controls.Add(label, 1, 0);
            row.Controls.Add(recorder, 2, 0);
            row.Controls.Add(clear, 3, 0);
            shortcuts.Controls.Add(row, 0, index++);
        }
        Add(shortcuts);
        Add(new DescriptionLabel
        {
            Text = L("SupportedKeys"),
            AutoSize = true, Dock = DockStyle.Top, Tag = "secondary", Font = new Font(Font.FontFamily, 10),
            Margin = new Padding(0, 2, 0, 8)
        });
        Control aboutHeading = SectionHeading(L("About"), "");
        aboutHeading.Margin = new Padding(0, 16, 0, 12);
        Add(aboutHeading);
        Add(CreateAboutSection());
        scrollCanvas.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        scrollCanvas.RowCount = 3;
        for (int i = 0; i < 3; i++) scrollCanvas.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        scrollCanvas.Controls.Add(heading, 0, 0);
        scrollCanvas.Controls.Add(content, 0, 1);
        heading.TabIndex = 0;
        content.TabIndex = 1;

        footer = new() { Name = "footer", Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty, TabIndex = 2 };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        footer.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        footer.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        feedback.Font = new Font(Font.FontFamily, 10);
        footer.Controls.Add(feedback, 0, 0);
        TableLayoutPanel actions = new() { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, AutoSize = true, Margin = Padding.Empty };
        actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        actions.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        Button reset = ActionButton("resetSettingsButton", L("Reset"), 100);
        reset.Anchor = AnchorStyles.Left;
        reset.Tag = cancel.Tag = "quiet";
        reset.Click += (_, _) =>
        {
            ApplicationPreferences defaults = new();
            foreach (CaptureShortcut action in ApplicationPreferences.Actions) recorders[action.Kind].SetShortcut(defaults.Shortcuts[action.Kind]);
            themes[defaults.Appearance].Checked = true;
            style.SelectedIndex = (int)defaults.Style;
            motion.Checked = defaults.AnimationsEnabled;
            transparency.Checked = defaults.TransparencyEnabled;
            language.SelectedItem = UiLanguage.Options.Single(option => option.Mode == defaults.Language);
            saveLocation.LoadPreferences(defaults);
            scrollingEditor.LoadOptions(new ScrollingCaptureOptions());
            ShowFeedback(L("ResetFeedback"));
        };
        cancel.Click += (_, _) => ReturnRequested?.Invoke(this, EventArgs.Empty);
        save.Click += (_, _) => SaveAndReturn();
        FlowLayoutPanel buttons = new() { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
        cancel.Margin = new Padding(0, 0, 10, 0);
        buttons.Controls.AddRange([cancel, save]);
        actions.Controls.Add(reset, 0, 0);
        actions.Controls.Add(buttons, 1, 0);
        footer.Controls.Add(actions, 0, 1);
        scrollCanvas.Controls.Add(footer, 0, 2);
        scroller.Controls.Add(scrollCanvas);
        Controls.Add(scrollHost);
        scrollHost.Controls["settingsScrollBar"]!.VisibleChanged += (_, _) => ArrangePage();
        VisibleChanged += (_, _) => { if (!Visible) EndScrollingReveal(); };
        RefreshSystemAppearance();
        ShowFeedback(L("SaveHint"));
        UiLanguage.ApplyTextDirection(this);
        shortcuts.ResumeLayout(true);
        generalColumn.ResumeLayout(true);
        referenceColumn.ResumeLayout(true);
        content.ResumeLayout(true);
        scrollCanvas.ResumeLayout(true);
        initializing = false;
        ResumeLayout(true);
        ArrangePage();
    }

    private static Button ActionButton(string name, string text, int width) => new()
    {
        Name = name, Text = text, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
        MinimumSize = new Size(width, ButtonSpacing.ActionHeight), Padding = ButtonSpacing.ActionPadding, Margin = Padding.Empty,
        Cursor = Cursors.Hand, FlatStyle = FlatStyle.Flat
    };

    private static TableLayoutPanel CreateColumn(string name)
    {
        TableLayoutPanel column = new BackgroundLayout
        {
            Name = name, Dock = DockStyle.Top, AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, Margin = Padding.Empty
        };
        column.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        return column;
    }

    private void ArrangeColumns(bool wide, int gap)
    {
        if (wideLayout == wide)
        {
            if (wide && content.ColumnStyles[1].Width != gap) content.ColumnStyles[1].Width = gap;
            return;
        }
        content.SuspendLayout();
        try
        {
            // Move the existing stacks between cells, retaining their controls, draft,
            // tab order and disclosure animation instead of rebuilding the settings.
            wideLayout = wide;
            content.ColumnStyles.Clear();
            content.RowStyles.Clear();
            content.ColumnCount = wide ? 3 : 1;
            content.SetCellPosition(referenceColumn, wide ? new TableLayoutPanelCellPosition(2, 0) : new TableLayoutPanelCellPosition(0, 1));
            content.RowCount = wide ? 1 : 2;
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, wide ? 50 : 100));
            content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            if (wide)
            {
                content.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, gap));
                content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            }
            else content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        }
        finally { content.ResumeLayout(true); }
    }

    private Control SectionHeading(string title, string hint)
    {
        FlowLayoutPanel heading = new() { AutoSize = true, Dock = DockStyle.Top, WrapContents = true, Margin = new Padding(0, 0, 0, 12) };
        heading.SizeChanged += (_, _) => WrapLabels(heading, heading.ClientSize.Width);
        heading.Controls.Add(new Label { Text = title, AutoSize = true, Font = new Font(Font, FontStyle.Bold), Margin = new Padding(0, 0, 16, 0) });
        heading.Controls.Add(new DescriptionLabel { Text = hint, AutoSize = true, Tag = "secondary", Font = new Font(Font.FontFamily, 10), Margin = new Padding(0, 2, 0, 0) });
        return heading;
    }

    private static void WrapLabels(Control caption, int width)
    {
        foreach (Label label in caption.Controls.OfType<Label>())
            label.MaximumSize = new Size(Math.Max(1, width - label.Margin.Horizontal), 0);
    }

    private SettingsGroup CreateAboutSection() => SettingsAbout.Create(Font, ShowFeedback);

    private void SaveAndReturn()
    {
        if (draft.ValidateSaveFolder() is string folderError)
        {
            ShowFeedback(L("NotSaved") + folderError);
            saveLocation.FocusFolder();
            return;
        }
        string? error = savePreferences(draft.Clone(), scrollingEditor.ReadOptions());
        if (error != null) { ShowFeedback(L("NotSaved") + error); return; }
        ReturnRequested?.Invoke(this, EventArgs.Empty);
    }

    private void ShowFeedback(string message)
    {
        if (restoring) return;
        feedback.Text = message;
        feedback.AccessibleName = message;
    }

    internal void RestorePreferences(ApplicationPreferences preferences, ScrollingCaptureOptions scrollingOptions, bool refreshAppearance = true)
    {
        restoring = true;
        SuspendLayout();
        try
        {
            draft.Appearance = preferences.Appearance;
            draft.Style = preferences.Style;
            draft.AnimationsEnabled = preferences.AnimationsEnabled;
            draft.TransparencyEnabled = preferences.TransparencyEnabled;
            draft.Language = preferences.Language;
            draft.UseDefaultSaveFolder = preferences.UseDefaultSaveFolder;
            draft.DefaultSaveFolder = preferences.DefaultSaveFolder;
            draft.Shortcuts = new(preferences.Shortcuts);
            foreach (CaptureShortcut action in ApplicationPreferences.Actions)
                recorders[action.Kind].SetShortcut(preferences.Shortcuts[action.Kind]);
            themes[preferences.Appearance].Checked = true;
            style.SelectedIndex = (int)draft.Style;
            motion.Checked = preferences.AnimationsEnabled;
            transparency.Checked = preferences.TransparencyEnabled;
            language.SelectedItem = UiLanguage.Options.Single(option => option.Mode == preferences.Language);
            saveLocation.LoadPreferences(preferences);
            scrollingEditor.LoadOptions(scrollingOptions);
            ((SettingsDisclosure)Controls.Find("scrollingOptionsButton", true).Single()).Expanded = false;
            scrollingReveal.SetExpanded(false);
            ActiveControl = null;
        }
        finally { ResumeLayout(true); restoring = false; }
        if (refreshAppearance) RefreshSystemAppearance();
        scroller.AutoScrollPosition = Point.Empty;
        ShowFeedback(L("SaveHint"));
    }

    internal void SettleThemeSelection()
    {
        foreach (ThemeOption option in themes.Values) option.SettleSelection();
    }

    internal void RefreshSystemAppearance()
    {
        transparency.Enabled = draft.Style is SoftwareStyle.Default or SoftwareStyle.WinUI;
        transparencyHint.Text = draft.Style switch
        {
            SoftwareStyle.Claude => Localization.Strings.SoftwareStyleSolid,
            SoftwareStyle.MaterialYou => Localization.Strings.SoftwareStyleMaterialSolid,
            SoftwareStyle.WinUI when WindowBackdrop.IsSupported() => Localization.Strings.SoftwareStyleWinUIBackdrop,
            SoftwareStyle.MetroClassic => Localization.Strings.SoftwareStyleMetroSolid,
            _ => L(WindowBackdrop.IsSupported() ? "TransparencyHint" : "TransparencyUnavailable")
        };
        transparency.AccessibleDescription = transparencyHint.Text;
        EndScrollingReveal();
        UiMotion.UserEnabled = draft.AnimationsEnabled;
        CapturePalette palette = PreviewPalette;
        SettingsColors.Apply(this, palette, save, () => draft.TransparencyEnabled);
        scrollingReveal.UpdateBorderClip();
        if (!transparency.Enabled && palette.Style != SoftwareStyle.Default) transparencyTitle.ForeColor = palette.Secondary;
        scrollHost.ApplyPalette(palette);
        foreach (ModeGlyph glyph in glyphs) { glyph.Theme = palette.Style; glyph.Ink = palette.Secondary; glyph.Invalidate(); }
    }

    internal CapturePalette PreviewPalette => CapturePalette.For(draft.Appearance, draft.Style);

    private void PreviewAppearance()
    {
        ShowFeedback(L("AppearancePreview"));
        if (AppearancePreview is { } preview) preview(PreviewPalette);
        else RefreshSystemAppearance();
    }

    private void ArrangePage()
    {
        // Minimized forms temporarily give docked pages a zero client size. Keep the
        // last usable layout instead of wrapping captions into a one-pixel column.
        if (initializing || arrangingPage || ClientSize.Width <= 0 || ClientSize.Height <= 0 || FindForm()?.WindowState == FormWindowState.Minimized) return;
        float scale = DeviceDpi / 96f;
        int gap = (int)(28 * scale);
        int width = Math.Max(1, ClientSize.Width);
        bool wide = width >= (int)(1240 * scale);
        int readingWidth = Math.Max(1, Math.Min(width - gap * 2, (int)((wide ? 1440 : 760) * scale)));
        int left = (width - readingWidth) / 2;
        int right = width - readingWidth - left;
        arrangingPage = true;
        try
        {
            // Set the final width before measuring the new columns. An intermediate
            // narrow column can otherwise leave an obsolete wrapped row height.
            content.SuspendLayout();
            try
            {
                scroller.Padding = new Padding(left, 0, right, 0);
                ArrangeColumns(wide, gap);
            }
            finally { content.ResumeLayout(true); }
            heading.Padding = new Padding(0, gap, 0, gap);
            footer.Padding = new Padding(0, 0, 0, gap);
        }
        finally { arrangingPage = false; }
    }

    private void PresentScrollFrame()
    {
        // Submit native scroll damage before presenting the thumb.
        long stage = System.Diagnostics.Stopwatch.GetTimestamp();
        if (scroller.IsHandleCreated) RedrawWindow(scroller.Handle, 0, 0, 0x0100 | 0x0080); // RDW_UPDATENOW | RDW_ALLCHILDREN.
        ContentPresentTicks += System.Diagnostics.Stopwatch.GetTimestamp() - stage;
        PresentedFrames++;
    }

    internal long ContentPresentTicks;
    internal int PresentedFrames;

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RedrawWindow(nint window, nint updateRect, nint updateRegion, uint flags);

    private sealed class BackgroundLayout : TableLayoutPanel, IBackdropBackground { }

    private sealed class SettingsViewport : SettingsScrollViewport, IBackdropBackground
    {
        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams parameters = base.CreateParams;
                // PresentScrollFrame already submits the invalidated children.
                parameters.ExStyle &= ~0x02000000; // WS_EX_COMPOSITED.
                return parameters;
            }
        }
        internal bool PreserveScrollPosition { get; set; }
        protected override Point ScrollToControl(Control activeControl) =>
            PreserveScrollPosition || FindForm()?.WindowState == FormWindowState.Minimized ? AutoScrollPosition : base.ScrollToControl(activeControl);
    }

    protected override void SetVisibleCore(bool value)
    {
        if (Parent == null || value == Visible)
        {
            base.SetVisibleCore(value);
            return;
        }

        // A visibility change cascades to the entire page. Defer the container
        // layouts so each descendant does not remeasure every enclosing table.
        List<Control> containers = [];
        void SuspendTree(Control control)
        {
            if (!control.HasChildren) return;
            control.SuspendLayout();
            containers.Add(control);
            foreach (Control child in control.Controls) SuspendTree(child);
        }

        SuspendTree(this);
        try
        {
            // A hidden docked page can still have its previous size. Lay out the
            // controls at the workspace size when their handles are first shown.
            if (value && Dock == DockStyle.Fill && Parent is MainForm owner)
                Bounds = owner.DisplayRectangle;
            base.SetVisibleCore(value);
        }
        finally
        {
            for (int i = containers.Count - 1; i >= 0; i--)
                containers[i].ResumeLayout(true);
        }
    }

    protected override void OnResize(EventArgs e)
    {
        SettingsViewport viewport = scroller;
        bool minimized = ClientSize.Width <= 0 || ClientSize.Height <= 0 || FindForm()?.WindowState == FormWindowState.Minimized;
        if (minimized) viewport.PreserveScrollPosition = true;
        EndScrollingReveal();
        base.OnResize(e);
        ArrangePage();
        // Windows restores focus before it finishes activating a minimized window.
        // That automatic focus restoration must not scroll away from the saved view.
        if (!minimized && viewport.PreserveScrollPosition && IsHandleCreated)
            BeginInvoke((Action)(() => { if (!IsDisposed) viewport.PreserveScrollPosition = false; }));
    }
    protected override void OnDpiChangedAfterParent(EventArgs e) { base.OnDpiChangedAfterParent(e); ArrangePage(); }
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape) { ReturnRequested?.Invoke(this, EventArgs.Empty); return true; }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void EndScrollingReveal()
    {
        scrollingReveal?.Finish();
    }

    private void ToggleScrolling(SettingsDisclosure header)
    {
        header.Expanded = !header.Expanded;
        scrollingReveal.SetExpanded(header.Expanded, animate: !header.KeyboardActivation);
        if (header.KeyboardActivation) scrollHost.FinishGeometry();
        header.NotifyExpanded();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) EndScrollingReveal();
        base.Dispose(disposing);
    }
}

internal sealed class SettingsGroup : TableLayoutPanel, IBackdropCoverage
{
    internal bool DrawDividers { get; set; }
    internal bool UsesPageDivider { get; private set; }
    internal bool PreserveBottomBorder => UsesPageDivider || Palette.IsWinUI;
    private CapturePalette Palette { get; set; } = CapturePalette.Light;
    internal Color SurfaceColor => UsesPageDivider ? Palette.Background : Palette.Surface;
    internal SettingsGroup() { DoubleBuffered = true; ResizeRedraw = true; }
    protected override void OnPaintBackground(PaintEventArgs e) => PaintSurface(e.Graphics);

    internal void ApplyPalette(CapturePalette palette, bool inSettingsPage)
    {
        Palette = palette;
        UsesPageDivider = (palette.IsClaude || palette.IsMetro) && inSettingsPage;
        Invalidate();
    }

    void IBackdropCoverage.PaintBackgroundCoverage(Graphics graphics) => PaintSurface(graphics, coverage: true);

    internal void PaintChildBackground(Control child, Graphics graphics, bool coverage = false)
    {
        GraphicsState state = graphics.Save();
        graphics.TranslateTransform(-child.Left, -child.Top);
        PaintSurface(graphics, coverage);
        graphics.Restore(state);
    }

    private void PaintSurface(Graphics g, bool coverage = false)
    {
        g.Clear(coverage ? Color.White : Palette.Background);
        Color border = coverage ? Color.Black : Palette.Border;
        float scale = DeviceDpi / 96f;
        if (UsesPageDivider)
        {
            int inset = (int)MathF.Round(SettingsLayout.Inset * scale);
            int thickness = CaptureDrawing.BorderPixelWidth(scale);
            if (Width > 2 * inset && Height >= thickness)
            {
                using SolidBrush divider = new(border);
                g.FillRectangle(divider, inset, Height - thickness, Width - 2 * inset, thickness);
            }
            return;
        }
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using Pen pen = new(border);
        RectangleF bounds = Palette.IsClaude || Palette.IsWinUI ? ClientRectangle : new RectangleF(.5f, .5f, Width - 1, Height - 1);
        float radius = Palette.CornerRadius(Palette.IsWinUI ? CapturePalette.WinUIOverlayRadius :
            Palette.IsMaterial ? MaterialPalette.PanelRadius : Palette.IsClaude ? 10 : 16) * scale;
        using GraphicsPath path = CaptureDrawing.Rounded(bounds, radius);
        using SolidBrush brush = new(coverage ? Color.Black : Palette.Surface);
        g.FillPath(brush, path);
        if (Palette.IsClaude || Palette.IsWinUI || Palette.IsMetro) CaptureDrawing.DrawInsideBorder(g, bounds, radius, border, scale);
        else if (SystemInformation.HighContrast) g.DrawPath(pen, path);
        if (!DrawDividers) return;
        int y = Padding.Top;
        foreach (int height in GetRowHeights().Take(RowCount - 1))
        {
            y += height;
            g.DrawLine(pen, Padding.Left, y, Width - Padding.Right, y);
        }
    }
}

internal sealed class ModeGlyph : Control
{
    internal string Kind { get; init; } = "region";
    internal SoftwareStyle Theme { get; set; }
    internal Color Ink { get; set; }
    protected override void OnPaint(PaintEventArgs e)
    {
        float size = 18 * DeviceDpi / 96f;
        RectangleF bounds = new(0, (Height - size) / 2, size, size);
        if (!ThemeIcons.TryDraw(e.Graphics, bounds, Theme, Kind, Ink))
            CaptureDrawing.Icon(e.Graphics, Kind, bounds, Ink);
    }
}

internal sealed class ThemeOption : RadioButton
{
    internal const int ClaudeCornerRadius = 8;
    internal const int MaterialCornerRadius = 20;
    internal AppearanceMode Mode { get; init; }
    internal CapturePalette Palette { get; set; } = CapturePalette.Light;
    private readonly UiTween selection, hover;
    private readonly ButtonElevation elevation = new();
    internal void SettleSelection() => selection.SnapTo(Checked ? 1 : 0);
    internal ThemeOption()
    {
        Appearance = Appearance.Button;
        SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Cursor = Cursors.Hand;
        selection = new(this, Invalidate);
        hover = new(this, Invalidate);
        Disposed += (_, _) => elevation.Dispose();
    }
    protected override void OnMouseEnter(EventArgs e) { hover.SpringTo(1, ButtonElevation.ResponseMilliseconds); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover.SpringTo(0, ButtonElevation.ResponseMilliseconds); base.OnMouseLeave(e); }
    protected override void OnCheckedChanged(EventArgs e)
    {
        base.OnCheckedChanged(e);
        int value = Checked ? 1 : 0;
        if (Palette.IsClaude) selection?.SnapTo(value);
        else selection?.SpringTo(value);
        Invalidate();
    }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
    internal void PaintBackdrop(Graphics graphics) => PaintCard(graphics, coverage: true);
    protected override void OnPaint(PaintEventArgs e) => PaintCard(e.Graphics, coverage: false);

    private void PaintCard(Graphics g, bool coverage)
    {
        CapturePalette p = Palette;
        float s = DeviceDpi / 96f;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(coverage ? Color.White : p.Background);
        RectangleF face = ButtonElevation.CompactFaceBounds(ClientSize, s);
        if (p.Style == SoftwareStyle.Default)
            elevation.PaintShadow(g, ClientSize, s, p.Background.GetBrightness() < .5f, Enabled ? hover.Value : 0, compact: true, unified: true);
        float radius = p.IsWinUI ? CapturePalette.WinUIOverlayRadius * s :
            p.IsMaterial ? MaterialCornerRadius * s : p.IsClaude ? ClaudeCornerRadius * s : ButtonElevation.CompactRadius(face, s);
        radius = p.CornerRadius(radius);
        RectangleF paintedFace = face;
        if (p.HasShapedControls) CaptureDrawing.InsetAntialiasedFace(ref paintedFace, ref radius);
        using GraphicsPath card = CaptureDrawing.Rounded(paintedFace, radius);
        Color resting = CaptureDrawing.Blend(p.Surface, ButtonElevation.Surface(p), hover.Value);
        Color selected = p.IsMaterial ? CaptureDrawing.Blend(p.Tint, p.TintText, hover.Value * .07f) : p.Tint;
        Color background = p.IsMetro && Checked ? p.PrimaryFill(hover.Value, 0) :
            p.IsClaude ? (Checked ? selected : resting) : CaptureDrawing.Blend(resting, selected, selection.Value);
        Color ink = p.IsMetro && Checked ? p.AccentText : p.IsMaterial && Checked ? p.TintText : p.Text;
        bool focused = Focused && ShowFocusCues;
        using (SolidBrush fill = new(coverage ? Color.Black : background)) g.FillPath(fill, card);
        if (p.IsMetro && focused)
            CaptureDrawing.DrawInsideBorder(g, paintedFace, radius, coverage ? Color.Black : ink, 2 * s);
        else if (p.IsClaude || p.IsWinUI)
        {
            CaptureDrawing.DrawInsideBorder(g, paintedFace, radius, coverage ? Color.Black : Checked || focused ? p.Accent : p.Border,
                (focused ? 1.75f : 1) * s);
        }
        else if (p.IsMaterial && (Checked || focused))
        {
            CaptureDrawing.DrawInsideBorder(g, paintedFace, radius, coverage ? Color.Black : p.Accent, (focused ? 2 : 1) * s);
        }
        else if (focused || SystemInformation.HighContrast)
        {
            using Pen edge = new(coverage ? Color.Black : Checked || focused ? p.Accent : p.Border, 1.75f * s);
            g.DrawPath(edge, card);
        }
        if (coverage) return;

        const TextFormatFlags textFlags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine;
        if (p.HasShapedControls && TextRenderer.MeasureText(Text, Font).Width + 90 * s > face.Width)
        {
            Rectangle caption = Rectangle.Round(face);
            caption.Inflate(-(int)MathF.Round(8 * s), 0);
            TextRenderer.DrawText(g, Text, Font, caption, ink, textFlags | TextFormatFlags.HorizontalCenter | UiLanguage.TextDirection);
            return;
        }

        RectangleF mini = new(face.Left + ButtonSpacing.Horizontal * s, (Height - 40 * s) / 2, 54 * s, 40 * s);
        if (p.HasShapedControls)
            AppearanceModeIcon.Draw(g, mini, p, Mode);
        else
            DrawWindowThumbnail(g, mini, p, s);

        int textLeft = (int)(mini.Right + 12 * s);
        TextRenderer.DrawText(g, Text, Font, new Rectangle(textLeft, 0, Math.Max(1, (int)(face.Right - ButtonSpacing.Horizontal * s) - textLeft), Height), ink,
            (p.IsClaude ? textFlags : TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis) |
            TextFormatFlags.Left | UiLanguage.TextDirection);
    }

    private void DrawWindowThumbnail(Graphics g, RectangleF mini, CapturePalette p, float s)
    {
        CapturePalette sample = CapturePalette.For(Mode == AppearanceMode.Dark ? AppearanceMode.Dark : AppearanceMode.Light, p.Style);
        using SolidBrush window = new(sample.Canvas);
        using SolidBrush bar = new(sample.Surface);
        using Pen line = new(sample.Border, s);
        g.FillRectangle(window, mini);
        g.FillRectangle(bar, mini.X, mini.Y, mini.Width, 10 * s);
        if (Mode == AppearanceMode.System && !SystemInformation.HighContrast)
        {
            using SolidBrush dark = new(CapturePalette.For(AppearanceMode.Dark, p.Style).Surface);
            g.FillRectangle(dark, mini.X + mini.Width / 2, mini.Y, mini.Width / 2, mini.Height);
        }
        g.DrawRectangle(line, mini.X + s / 2, mini.Y + s / 2, mini.Width - s, mini.Height - s);
        using SolidBrush accent = new(p.Accent);
        RectangleF sampleButton = new(mini.X + 7 * s, mini.Y + 17 * s, 12 * s, 14 * s);
        g.FillRectangle(accent, sampleButton);
        g.DrawLine(line, mini.X + 25 * s, mini.Y + 19 * s, mini.Right - 6 * s, mini.Y + 19 * s);
        g.DrawLine(line, mini.X + 25 * s, mini.Y + 26 * s, mini.Right - 12 * s, mini.Y + 26 * s);
    }
}

internal sealed class ShortcutRecorder : Button
{
    internal Keys Shortcut { get; private set; }
    internal event EventHandler? Changed;
    internal CapturePalette Palette { get; set; } = CapturePalette.Light;
    private bool recording, pressed;
    private readonly UiTween hover;
    private readonly ButtonElevation elevation = new();
    private readonly ToolTip shortcutTip = new();

    internal ShortcutRecorder()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Cursor = Cursors.Hand;
        hover = new(this, Invalidate);
    }
    internal void SetShortcut(Keys keys)
    {
        Shortcut = keys;
        recording = false;
        Text = keys == Keys.None ? L("Unset") : new HotkeyInfo(keys).ToString();
        AccessibleDescription = Text + L("RecorderDescription");
        shortcutTip.SetToolTip(this, AccessibleDescription);
        Invalidate();
        Changed?.Invoke(this, EventArgs.Empty);
    }
    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        recording = !recording;
        if (recording)
        {
            Text = L("PressShortcut");
            AccessibleDescription = Text;
            shortcutTip.SetToolTip(this, Text);
            Invalidate();
        }
        else SetShortcut(Shortcut);
    }
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (!recording) return base.ProcessCmdKey(ref msg, keyData);
        if (keyData == Keys.Escape) { SetShortcut(Shortcut); return true; }
        if ((keyData & Keys.KeyCode) == Keys.Tab) { SetShortcut(Shortcut); return base.ProcessCmdKey(ref msg, keyData); }
        if (ApplicationPreferences.IsSupported(keyData)) SetShortcut(keyData);
        return true;
    }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (recording)
        {
            if (ApplicationPreferences.IsSupported(e.KeyData)) SetShortcut(e.KeyData);
            e.SuppressKeyPress = true;
            return;
        }
        base.OnKeyDown(e);
    }
    protected override void OnKeyUp(KeyEventArgs e)
    {
        if (recording && e.KeyCode == Keys.PrintScreen) { SetShortcut(e.KeyData); e.SuppressKeyPress = true; return; }
        base.OnKeyUp(e);
    }
    protected override void OnLostFocus(EventArgs e) { if (recording) SetShortcut(Shortcut); Invalidate(); base.OnLostFocus(e); }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnMouseEnter(EventArgs e) { hover.SpringTo(1, ButtonElevation.ResponseMilliseconds); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover.SpringTo(0, ButtonElevation.ResponseMilliseconds); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) { pressed = true; Invalidate(); } }
    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); pressed = false; Invalidate(); }
    protected override void OnMouseCaptureChanged(EventArgs e) { base.OnMouseCaptureChanged(e); if (!Capture) { pressed = false; Invalidate(); } }
    public override Size GetPreferredSize(Size proposedSize) => new(base.GetPreferredSize(proposedSize).Width,
        Math.Max((int)Math.Round(ButtonSpacing.ToolHeight * DeviceDpi / 96f), TextRenderer.MeasureText("Ag", Font).Height + (int)Math.Round((12 + 2 * ButtonSpacing.Vertical) * DeviceDpi / 96f)));

    protected override void Dispose(bool disposing) { if (disposing) { shortcutTip.Dispose(); elevation.Dispose(); } base.Dispose(disposing); }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        CapturePalette p = Palette;
        float s = DeviceDpi / 96f;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(p.IsClaude ? Parent?.BackColor ?? p.Surface : p.Surface);
        RectangleF face = ButtonElevation.CompactFaceBounds(ClientSize, s);
        elevation.PaintShadow(g, ClientSize, s, p.Background.GetBrightness() < .5f, Enabled && !pressed && p.Style == SoftwareStyle.Default ? hover.Value : 0, compact: true, unified: true);
        RectangleF paintedFace = face;
        float radius = p.CornerRadius(p.IsWinUI ? CapturePalette.WinUIControlRadius * s :
            p.IsMaterial ? MaterialPalette.FieldRadius * s : ButtonElevation.CompactRadius(face, s));
        if (p.HasShapedControls) CaptureDrawing.InsetAntialiasedFace(ref paintedFace, ref radius);
        using GraphicsPath field = CaptureDrawing.Rounded(paintedFace, radius);
        using SolidBrush background = new(recording || pressed ? p.Tint : CaptureDrawing.Blend(p.Canvas, ButtonElevation.Surface(p), hover.Value));
        g.FillPath(background, field);
        bool active = recording || Focused && ShowFocusCues;
        if (p.HasShapedControls)
            CaptureDrawing.DrawInsideBorder(g, paintedFace, radius,
                active ? p.Accent : p.FieldBorder, (active ? 1.5f : 1) * s);
        else if (active || SystemInformation.HighContrast)
        {
            using Pen edge = new(recording || Focused ? p.Accent : p.Border, 1.5f * s);
            g.DrawPath(edge, field);
        }
        Rectangle textBounds = Rectangle.Round(face);
        textBounds.Inflate(-(int)Math.Round(ButtonSpacing.Horizontal * s), 0);
        TextRenderer.DrawText(g, Text, Font, textBounds, !Enabled || Shortcut == Keys.None && !recording ? p.Secondary : recording ? p.Accent : p.Text,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine |
            TextFormatFlags.NoPrefix | TextFormatFlags.PreserveGraphicsClipping);
    }
}

// Keep a native Button's keyboard and accessibility behavior without the general action button's minimum size.
internal sealed class ShortcutClearButton : Button
{
    internal CapturePalette Palette { get; set; } = CapturePalette.Light;
    private bool pressed;
    private readonly UiTween hover;
    private readonly ButtonElevation elevation = new();

    internal ShortcutClearButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Size = new Size(44, 44);
        Cursor = Cursors.Hand;
        AccessibleRole = AccessibleRole.PushButton;
        hover = new(this, Invalidate);
        Disposed += (_, _) => elevation.Dispose();
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hover.SpringTo(1, ButtonElevation.ResponseMilliseconds); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover.SpringTo(0, ButtonElevation.ResponseMilliseconds); }
    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) { pressed = true; Invalidate(); } }
    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); pressed = false; Invalidate(); }
    protected override void OnMouseCaptureChanged(EventArgs e) { base.OnMouseCaptureChanged(e); if (!Capture) { pressed = false; Invalidate(); } }
    protected override void OnKeyDown(KeyEventArgs e) { base.OnKeyDown(e); if (e.KeyCode == Keys.Space) { pressed = true; Invalidate(); } }
    protected override void OnKeyUp(KeyEventArgs e) { base.OnKeyUp(e); pressed = false; Invalidate(); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); pressed = false; Invalidate(); }
    protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); pressed = false; hover?.SnapTo(0); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        CapturePalette p = Palette;
        Graphics g = e.Graphics;
        float s = DeviceDpi / 96f;
        g.Clear(Parent?.BackColor ?? p.Surface);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        RectangleF face = ButtonElevation.CompactFaceBounds(ClientSize, s);
        elevation.PaintShadow(g, ClientSize, s, p.Background.GetBrightness() < .5f, Enabled && !pressed && p.Style == SoftwareStyle.Default ? hover.Value : 0, compact: true, unified: true);
        float radius = p.CornerRadius(p.IsWinUI ? CapturePalette.WinUIControlRadius * s :
            p.IsMaterial ? face.Height / 2 : ButtonElevation.CompactRadius(face, s));
        if (p.IsMaterial || p.IsWinUI) CaptureDrawing.InsetAntialiasedFace(ref face, ref radius);
        using GraphicsPath shape = CaptureDrawing.Rounded(face, radius);
        if (Enabled && (hover.Value > 0 || pressed))
        {
            using SolidBrush fill = new(pressed ? p.Tint : CaptureDrawing.Blend(Parent?.BackColor ?? p.Surface, ButtonElevation.Surface(p), hover.Value));
            g.FillPath(fill, shape);
        }
        if (Enabled && (Focused && ShowFocusCues || SystemInformation.HighContrast))
        {
            using Pen focus = new(p.Accent, 1.5f * s);
            if (p.HasShapedControls) CaptureDrawing.DrawInsideBorder(g, face, radius, focus.Color, focus.Width);
            else g.DrawPath(focus, shape);
        }
        Color ink = !Enabled && !SystemInformation.HighContrast ? CaptureDrawing.Blend(p.Surface, p.Secondary, .45f) :
            CaptureDrawing.Blend(p.Secondary, p.Text, pressed ? 1 : hover.Value);
        using Pen symbol = new(ink, 1.5f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        float x = Width / 2f, y = Height / 2f, half = 3.5f * s;
        if (ThemeIcons.TryDraw(g, ThemeIcons.Centered(x, y, 14 * s), p.Style, "close", ink)) return;
        g.DrawLine(symbol, x - half, y - half, x + half, y + half);
        g.DrawLine(symbol, x - half, y + half, x + half, y - half);
    }
}
