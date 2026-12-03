using ShareX.HelpersLib;
using ShareX.Roll;
using ShareX.ScreenCaptureLib;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

internal static class EditorTextDialogRegression
{
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    private static void Check(bool value, string message)
    {
        if (!value) throw new InvalidOperationException(message);
        Console.WriteLine("PASS: " + message);
    }

    private static T Find<T>(Form dialog, string name) where T : Control =>
        dialog.Controls.Find(name, true).OfType<T>().Single();

    private static T Field<T>(Form dialog, string name) where T : class =>
        (T)dialog.GetType().GetField(name, Members)!.GetValue(dialog)!;

    private static bool SameColor(Color first, Color second) => first.ToArgb() == second.ToArgb();

    private static bool IsSurface(Color value, CapturePalette palette) =>
        SameColor(value, palette.Surface) || SameColor(value, palette.Canvas) || SameColor(value, palette.Background);

    private static void CaptureDialog(Form dialog, string name)
    {
        if (dialog.DeviceDpi == 96)
        {
            EditorRegression.Capture(dialog, name);
            return;
        }

        using Bitmap image = new(dialog.Width, dialog.Height);
        using Graphics graphics = Graphics.FromImage(image);
        graphics.CopyFromScreen(dialog.Location, Point.Empty, dialog.Size);
        image.Save($"artifacts/image-editor/{name}-{dialog.DeviceDpi}.png", ImageFormat.Png);
    }

    private static void CapturePopup(Form dialog, ContextMenuStrip menu, string name, ContextMenuStrip? parent = null)
    {
        Check(menu.Visible && (parent == null || parent.Visible), "popup remains open for the screenshot");
        parent?.Update();
        menu.Update();
        DwmFlush();
        nint previous = SetThreadDpiAwarenessContext(-4);
        try
        {
            Rectangle bounds = Rectangle.Union(NativeMethods.GetWindowRect(dialog.Handle), NativeMethods.GetWindowRect(menu.Handle));
            if (parent != null) bounds = Rectangle.Union(bounds, NativeMethods.GetWindowRect(parent.Handle));
            using Bitmap image = new Screenshot { RemoveOutsideScreenArea = false }.CaptureRectangle(bounds);
            image.Save($"artifacts/image-editor/text-dialog-menu-{name}-{dialog.DeviceDpi}.png", ImageFormat.Png);
        }
        finally { if (previous != 0) SetThreadDpiAwarenessContext(previous); }
    }

    [DllImport("user32.dll")]
    private static extern bool LogicalToPhysicalPointForPerMonitorDPI(nint window, ref Point point);
    [DllImport("user32.dll")]
    private static extern nint SetThreadDpiAwarenessContext(nint context);
    [DllImport("dwmapi.dll")]
    private static extern int DwmFlush();

    private static async Task VerifyLiveInput(TextBox input, Color ink, string context)
    {
        input.Focus();
        const string entered = "SnapFlow 123";
        foreach (char character in entered)
            NativeMethods.SendMessage(input.Handle, (uint)WindowsMessages.CHAR, (nint)character, 1);
        Check(input.Text == entered, context + ": native character input reaches the edit control");
        input.Update();
        await Task.Delay(150);
        Point first = input.PointToScreen(Point.Empty);
        Point last = input.PointToScreen(new Point(input.Width, Math.Min(input.Height, input.Font.Height + 6)));
        Check(LogicalToPhysicalPointForPerMonitorDPI(input.Handle, ref first) &&
            LogicalToPhysicalPointForPerMonitorDPI(input.Handle, ref last), context + ": mapped the visible text line");
        DwmFlush();
        nint previous = SetThreadDpiAwarenessContext(-4);
        try
        {
            using Bitmap line = new Screenshot { RemoveOutsideScreenArea = false }.CaptureRectangle(Rectangle.FromLTRB(first.X, first.Y, last.X, last.Y));
            double inkLuma = Luminance(ink), backgroundLuma = Luminance(input.BackColor);
            int nearInk = 0, wrongBackground = 0;
            for (int y = 2; y < line.Height - 2; y++)
            {
                for (int x = line.Width / 4; x < line.Width * 3 / 4; x++)
                    if (Math.Abs(Luminance(line.GetPixel(x, y)) - inkLuma) < .05) nearInk++;
                if (Math.Abs(Luminance(line.GetPixel(line.Width * 9 / 10, y)) - backgroundLuma) > .06) wrongBackground++;
            }
            Check(nearInk > 15 && wrongBackground == 0,
                $"{context}: glyphs are visible on the actual preview surface ({nearInk} ink pixels, {wrongBackground} mismatched rows)");
        }
        finally { if (previous != 0) SetThreadDpiAwarenessContext(previous); }
        input.Clear();
    }

    private static double Luminance(Color color)
    {
        static double Linear(byte value)
        {
            double channel = value / 255.0;
            return channel <= .04045 ? channel / 12.92 : Math.Pow((channel + .055) / 1.055, 2.4);
        }

        return .2126 * Linear(color.R) + .7152 * Linear(color.G) + .0722 * Linear(color.B);
    }

    internal static async Task RunAsync(MainForm main)
    {
        Directory.CreateDirectory("artifacts/image-editor");
        try
        {
            foreach ((string name, CapturePalette palette, bool dark) in new[]
            {
                ("default-light", CapturePalette.Light, false), ("default-dark", CapturePalette.Dark, true),
                ("claude-light", CapturePalette.ClaudeLight, false), ("claude-dark", CapturePalette.ClaudeDark, true),
                ("material-light", CapturePalette.For(AppearanceMode.Light, SoftwareStyle.MaterialYou), false),
                ("material-dark", CapturePalette.For(AppearanceMode.Dark, SoftwareStyle.MaterialYou), true),
                ("winui-light", CapturePalette.WinUILight, false), ("winui-dark", CapturePalette.WinUIDark, true),
                ("metro-light", CapturePalette.MetroLight, false), ("metro-dark", CapturePalette.MetroDark, true)
            })
            {
                palette.ApplyLibraryTheme();
                using Bitmap source = new(600, 400);
                bool transparency = name != "winui-light";
                using RegionCaptureForm editor = ScreenshotEditor.Create(source, palette, new() { TransparencyEnabled = transparency });
                editor.TopMost = true;
                editor.Show(main);
                try
                {
                    editor.ForceActivate();
                    if (editor.IsEditorCropPending) editor.CancelEditorCrop();
                    object manager = editor.GetType().GetProperty("ShapeManager", Members)!.GetValue(editor)!;
                    Type managerType = manager.GetType();
                    TextDrawingShape shape = (TextDrawingShape)managerType.GetMethod("CreateShape", Members, null, [typeof(ShapeType)], null)!
                        .Invoke(manager, [ShapeType.DrawingTextOutline])!;
                    managerType.GetMethod("AddShape", Members, null, [typeof(BaseShape)], null)!.Invoke(manager, [shape]);
                    Color annotation = dark ? Color.Black : Color.White;
                    shape.TextOptions.Color = annotation;
                    shape.TextOptions.Bold = false;
                    shape.TextOptions.Size = 18;
                    if (palette.IsMaterial)
                    {
                        using FontFamily? variable = FontFamily.Families.FirstOrDefault(family => family.Name == "Bahnschrift SemiBold");
                        if (variable != null) shape.TextOptions.Font = variable.Name;
                        shape.TextOptions.AlignmentHorizontal = StringAlignment.Center;
                    }
                    const string sample = "文字标注\r\nSnapFlow";

                    await OpenModalAsync(shape.OnCreating, async dialog =>
                    {
                        string context = name + " @ " + dialog.DeviceDpi + " DPI";
                        TextBox input = Find<TextBox>(dialog, "txtInput");
                        Check(dialog.Owner == editor && dialog.Text.StartsWith("SnapFlow", StringComparison.Ordinal) &&
                            (dialog.ActiveControl == input || input.Focused), context + ": editor owns the modal and the text field has initial focus");
                        if (palette.UsesFilledActions) await VerifyLiveInput(input, palette.Text, context);
                        Color dialogSurface = palette.IsMaterial ? palette.Surface : palette.Background;
                        Check(SameColor(dialog.BackColor, dialogSurface) && SameColor(dialog.ForeColor, palette.Text),
                            context + ": dialog has the editor's background and text colors");
                        Label tip = Find<Label>(dialog, "lblTip");
                        using Font expectedTipFont = CaptureTypography.CreateDescription(dialog.Font, tip.Font.SizeInPoints, palette);
                        Check(SameColor(tip.ForeColor, palette.Secondary) && tip.Font.Name == expectedTipFont.Name,
                            context + ": key hint follows the theme's secondary text and typography");
                        ComboBox fonts = Find<ComboBox>(dialog, "cbFonts");
                        NumericUpDown size = Find<NumericUpDown>(dialog, "nudTextSize");
                        Check(fonts.Items.Count > 0 && IsSurface(fonts.BackColor, palette) && IsSurface(size.BackColor, palette) &&
                            SameColor(fonts.ForeColor, palette.Text) && SameColor(size.ForeColor, palette.Text),
                            context + ": font and size controls use themed surfaces and legible text");
                        int originalFont = fonts.SelectedIndex;
                        fonts.Focus();
                        fonts.DroppedDown = true;
                        Check(fonts.DroppedDown, context + ": the font picker retains its native dropdown");
                        int fontIndex = fonts.Items.IndexOf("Segoe UI");
                        if (fontIndex >= 0)
                        {
                            fonts.SelectedIndex = fontIndex;
                            Check(input.Font.Name == "Segoe UI", context + ": the font picker updates the native preview");
                        }
                        fonts.DroppedDown = false;
                        fonts.SelectedIndex = originalFont;
                        Control tools = Find<Control>(dialog, "flpProperties");
                        if (palette.IsMaterial)
                            Check(SameColor(tools.BackColor, dialogSurface) && SameColor(tip.BackColor, dialogSurface),
                                context + ": toolbar and shortcut hint share the dialog surface");
                        Check(tools.Controls.Cast<Control>().Where(control => control.Visible)
                            .All(control => tools.ClientRectangle.Contains(control.Bounds)), context + ": toolbar keeps all visible controls within its bounds");
                        Button ok = Find<Button>(dialog, "btnOK");
                        Button cancel = Find<Button>(dialog, "btnCancel");
                        MenuButton more = Find<MenuButton>(dialog, "textMoreOptions");
                        ContextMenuStrip options = more.Menu;
                        ToolStripMenuItem enter = (ToolStripMenuItem)options.Items["textEnterKeyMenu"]!;
                        Button vertical = Find<Button>(dialog, "btnAlignmentVertical");
                        Check(!options.Visible && !vertical.Visible && !Find<Button>(dialog, "btnSwapEnterKey").Visible && !Find<Label>(dialog, "lblFont").Visible,
                            context + ": secondary actions and duplicate labels stay out of the compact editor");
                        Rectangle textBounds = ClientBounds(dialog, input);
                        Rectangle tipBounds = ClientBounds(dialog, tip);
                        Check(textBounds.Top >= ClientBounds(dialog, tools).Bottom && textBounds.Bottom <= ClientBounds(dialog, ok).Top &&
                            !tipBounds.IntersectsWith(ClientBounds(dialog, ok)) && !tipBounds.IntersectsWith(ClientBounds(dialog, cancel)),
                            context + ": toolbar, preview, key hint and actions fit without overlap");

                        double contrast = (Math.Max(Luminance(input.ForeColor), Luminance(input.BackColor)) + .05) /
                            (Math.Min(Luminance(input.ForeColor), Luminance(input.BackColor)) + .05);
                        ColorButton swatch = Find<ColorButton>(dialog, "btnTextColor");
                        Check(SameColor(input.BackColor, palette.Surface) && SameColor(input.ForeColor, palette.Text) &&
                            SameColor(swatch.Color, annotation) && contrast >= 4.5,
                            context + ": low contrast colors use readable editing ink without changing the annotation or surface");
                        Color strongInk = dark ? Color.White : Color.Black;
                        swatch.Color = strongInk;
                        Check(SameColor(input.ForeColor, strongInk) && SameColor(input.BackColor, palette.Surface),
                            context + ": readable annotation color previews on the same themed surface");
                        swatch.Color = palette.Text;
                        CheckBox bold = Find<CheckBox>(dialog, "cbBold");
                        bold.Checked = true;
                        size.Value = 24;
                        bool BarVisible() => (NativeMethods.GetWindowLong(input.Handle, NativeConstants.GWL_STYLE).ToInt64() & (long)WindowStyles.WS_VSCROLL) != 0;
                        input.Text = string.Join("\r\n", Enumerable.Repeat("SnapFlow", 30));
                        Check(BarVisible(), context + ": the native scrollbar is available for long text");
                        input.Text = sample;
                        Check(!BarVisible(), context + ": short text has no empty scrollbar");
                        Check(IsSurface(input.BackColor, palette) && SameColor(input.ForeColor, palette.Text) &&
                            input.Font.Bold && input.Font.SizeInPoints == 24, context + ": themed surface and annotation formatting survive updates");
                        using (Bitmap selected = new(bold.Width, bold.Height))
                        {
                            bold.DrawToBitmap(selected, bold.ClientRectangle);
                            Check(SameColor(selected.GetPixel(bold.Width / 2, bold.Height / 5), palette.Tint),
                                context + ": bold button uses the themed selected fill");
                        }
                        more.PerformClick();
                        Check(options.Visible && enter.Visible && !vertical.Visible && ClientBounds(dialog, input) == textBounds &&
                            NativeWindow.FromHandle(options.Handle) is EditorMenuBackdrop backdrop &&
                            backdrop.IsActive == (palette.AllowsTransparency(transparency) && WindowBackdrop.IsSupported()),
                            context + ": a separate popup follows the theme's blur policy and leaves the text area in place");
                        CapturePopup(dialog, options, name);
                        int edge = options.Items[0].Bounds.Left;
                        Check(!options.ShowImageMargin && !options.ShowCheckMargin && edge <= 8 * dialog.DeviceDpi / 96,
                            context + $": compact popup without an icon gutter (first row offset={edge}, padding={options.Padding})");
                        string originalTip = tip.Text;
                        bool wasChecked = enter.Checked;
                        enter.PerformClick();
                        Check(tip.Text != originalTip && enter.Checked != wasChecked && enter.AccessibleDescription == tip.Text,
                            context + ": Enter behavior remains adjustable and announces its current shortcut");
                        enter.PerformClick();
                        options.Close();
                        foreach ((string menuName, string buttonName) in new[]
                        {
                            ("cmsAlignmentHorizontal", "btnAlignmentHorizontal"),
                            ("cmsAlignmentVertical", "btnAlignmentVertical"),
                            ("cmsGradient", "btnGradient")
                        })
                        {
                            ContextMenuStrip menu = Field<ContextMenuStrip>(dialog, menuName);
                            if (buttonName == "btnAlignmentHorizontal") Find<Button>(dialog, buttonName).PerformClick();
                            else
                            {
                                more.PerformClick();
                                ((ToolStripMenuItem)options.Items[buttonName + "Menu"]!).ShowDropDown();
                            }
                            try
                            {
                                Check(menu.Visible && menu.Renderer is EditorToolStripRenderer && SameColor(menu.BackColor, palette.MenuSurface),
                                    context + ": " + menuName + " opens with the editor's palette");
                                if (buttonName == "btnAlignmentVertical")
                                {
                                    EditorToolStripRenderer renderer = (EditorToolStripRenderer)menu.Renderer;
                                    using Graphics graphics = dialog.CreateGraphics();
                                    int Scale(int value) => (int)Math.Round(value * dialog.DeviceDpi / 96f);
                                    Check(!menu.ShowImageMargin && !menu.ShowCheckMargin &&
                                        renderer.CompactMenuLeading - renderer.CompactMenuTrailing == 26 &&
                                        renderer.CompactMenuTrailing == ButtonSpacing.Horizontal &&
                                        menu.Items.Cast<ToolStripItem>().Where(item => item.Available).All(item =>
                                            item.Image != null && menu.ClientRectangle.Contains(item.Bounds) &&
                                            item.Width - Scale(renderer.CompactMenuLeading) - Scale(renderer.CompactMenuTrailing) >=
                                            TextRenderer.MeasureText(graphics, item.Text, menu.Font, Size.Empty,
                                                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width),
                                        context + ": the alignment submenu fits the icons, labels and padding");
                                    if (name is "default-light" or "default-dark")
                                        CapturePopup(dialog, menu, "vertical-" + name, options);
                                }
                            }
                            finally { menu.Close(); options.Close(); }
                        }
                        input.Focus();
                        input.SelectionStart = input.TextLength;
                        input.SelectionLength = 0;
                        await Task.Delay(50);
                        CaptureDialog(dialog, "text-dialog-" + name);
                        ok.PerformClick();
                    });
                    Check(shape.Text == sample && shape.TextOptions.Bold && shape.TextOptions.Size == 24 &&
                        SameColor(shape.TextOptions.Color, palette.Text), name + ": OK creates the annotation with its formatting");

                    await OpenModalAsync(shape.OnDoubleClicked, dialog =>
                    {
                        TextBox input = Find<TextBox>(dialog, "txtInput");
                        Color dialogSurface = palette.IsMaterial ? palette.Surface : palette.Background;
                        Check(input.Text == sample && SameColor(dialog.BackColor, dialogSurface),
                            name + ": editing an existing annotation opens the same themed modal");
                        input.Text = "未保存的修改";
                        Find<Button>(dialog, "btnCancel").PerformClick();
                        return Task.CompletedTask;
                    });
                    Check(shape.Text == sample, name + ": Cancel preserves the saved annotation text");
                }
                finally { editor.GetType().GetMethod("CloseWindow", Members)!.Invoke(editor, [RegionResult.Close]); }
            }
        }
        finally { CapturePalette.Current.ApplyLibraryTheme(); }
    }

    private static Rectangle ClientBounds(Form dialog, Control control) =>
        dialog.RectangleToClient(control.RectangleToScreen(control.ClientRectangle));

    private static async Task OpenModalAsync(Action open, Func<Form, Task> inspect)
    {
        Task driver = InspectAsync();
        open();
        await driver;

        async Task InspectAsync()
        {
            for (int attempt = 0; attempt < 200; attempt++)
            {
                await Task.Delay(25);
                Form? dialog = Application.OpenForms.Cast<Form>().FirstOrDefault(form => form.Name == "TextDrawingInputBox" && form.Visible);
                if (dialog == null) continue;
                try { await inspect(dialog); }
                finally { if (dialog.Visible && dialog.DialogResult == DialogResult.None) dialog.DialogResult = DialogResult.Cancel; }
                return;
            }
            throw new TimeoutException("The editor text dialog did not open");
        }
    }
}
