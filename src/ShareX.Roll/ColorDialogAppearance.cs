// GPL-3.0-or-later. Style the existing picker without changing its color model or samples.
using System.Drawing.Drawing2D;
using ShareX.HelpersLib;
using ShareX.Roll.Localization;

namespace ShareX.Roll;

internal static class ColorDialogAppearance
{
    private static readonly Size CompactSize = new(516, 336);
    private static readonly HashSet<string> FirstColumnUnits = ["lblHue", "lblSaturationPerc", "lblBrightnessPerc"];
    private static readonly HashSet<string> SecondColumnUnits = ["lblCyanPerc", "lblMagentaPerc", "lblYellowPerc", "lblKeyPerc", "cbTransparent"];
    private static readonly HashSet<string> Footer = ["btnOK", "btnCancel", "btnClose", "btnScreenColorPicker", "btnClipboardColorPicker", "btnClipboardStatus", "mbCopy"];

    internal static void PrepareSize(ColorPickerForm dialog)
    {
        if (dialog.IsScreenColorPickerMode) return;
        // Set the compact native bounds before the modal loop creates or shows the HWND.
        // Load will arrange the children using the DPI of the monitor the dialog opens on.
        float scale = dialog.AutoScaleDimensions.Width / 96f;
        dialog.ClientSize = Size.Round(new SizeF(CompactSize.Width * scale, CompactSize.Height * scale));
    }

    internal static void Apply(ColorPickerForm dialog, CapturePalette palette, bool transparency)
    {
        float scale = dialog.DeviceDpi / 96f;
        int S(int value) => (int)Math.Round(value * scale);
        dialog.SuspendLayout();
        dialog.MinimizeBox = dialog.MaximizeBox = false;
        Control[] controls = dialog.Controls.Cast<Control>().ToArray();
        foreach (Control control in controls)
        {
            if (Footer.Contains(control.Name)) control.Left += S(48);
            else if (SecondColumnUnits.Contains(control.Name)) control.Left += S(48);
            else if (FirstColumnUnits.Contains(control.Name) || control.Left >= S(480)) control.Left += S(24);
            switch (control)
            {
                case NumericUpDown size:
                    Rectangle bounds = size.Bounds;
                    bounds.Y -= S(4);
                    bounds.Width = S(size.DecimalPlaces > 0 ? 78 : 70);
                    bounds.Height = S(28);
                    DialogChrome.WrapNumber(size, bounds, palette);
                    break;
                case TextBox edit:
                    Rectangle field = edit.Bounds;
                    field.Y -= S(3);
                    field.Height = S(26);
                    DialogChrome.WrapText(edit, field, palette);
                    break;
                case RadioButton radio:
                    StyleRadio(radio, dialog.IsScreenColorPickerMode ? palette : palette with { Background = palette.MenuSurface });
                    break;
                case ButtonBase button:
                    if (string.IsNullOrEmpty(button.AccessibleName))
                        button.AccessibleName = dialog.ButtonHint(button);
                    DialogChrome.StyleButton(button, palette, button.Name is "btnOK" or "btnClose");
                    if (button is MenuButton { Menu: { } menu }) DialogChrome.StyleMenu(menu, palette, dialog.Font);
                    break;
                case FlowLayoutPanel panel:
                    panel.BackColor = palette.Background;
                    foreach (RadioButton option in panel.Controls.OfType<RadioButton>()) StyleRadio(option, palette);
                    if (panel.Name == "flpColorPalette")
                    {
                        foreach (ColorButton swatch in panel.Controls.OfType<ColorButton>()) StyleSwatch(swatch, palette);
                        panel.ControlAdded += (_, e) => { if (e.Control is ColorButton swatch) StyleSwatch(swatch, palette); };
                    }
                    break;
                case Label label:
                    label.BackColor = palette.Background;
                    label.ForeColor = FirstColumnUnits.Contains(label.Name) || SecondColumnUnits.Contains(label.Name)
                        ? palette.Secondary : palette.Text;
                    break;
                case MyPictureBox preview:
                    preview.PictureBoxBackColor = palette.Surface;
                    break;
                case ColorPicker plane:
                    plane.BackColor = palette.Background;
                    break;
            }
        }
        if (dialog.IsScreenColorPickerMode)
            Fit(dialog, new Size(dialog.ClientSize.Width + S(48), dialog.ClientSize.Height));
        else
            ApplyCompactLayout(dialog, palette, transparency, controls, S);
        dialog.ResumeLayout(true);
    }

    private static void ApplyCompactLayout(ColorPickerForm dialog, CapturePalette palette, bool transparency, Control[] controls, Func<int, int> scale)
    {
        Dictionary<string, Control> fields = controls.ToDictionary(control => control.Name, control =>
            control is NumericUpDown or TextBox ? control.Parent! : control);

        Control Place(string name, int x, int y)
        {
            Control control = fields[name];
            control.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            control.Location = new Point(scale(x), scale(y));
            return control;
        }

        Place("lblHex", 312, 116);
        Place("txtHex", 408, 108).Width = scale(90);
        Place("lblAlpha", 312, 149).Text = Strings.EditorOpacity + ":";
        Place("nudAlpha", 408, 141);
        controls.First(control => control.Name == "nudAlpha").AccessibleName = Strings.EditorOpacity;
        Place("cbTransparent", 482, 143);
        Place("lblNew", 312, 180);
        Place("lblOld", 312, 204);
        Place("pbColorPreview", 450, 176);
        Place("btnScreenColorPicker", 312, 240);
        int clipboardX = dialog.OpenScreenColorPicker != null ? 352 : 312;
        Control clipboard = Place("btnClipboardColorPicker", clipboardX, 240);
        Control status = Place("btnClipboardStatus", clipboardX, 208);
        status.Left += (clipboard.Width - status.Width) / 2;
        Place("btnOK", 312, 296).Width = scale(92);
        Place("btnCancel", 412, 296).Width = scale(92);
        fields["lblDecimal"].Hide();
        fields["txtDecimal"].Hide();

        // Keep all channel selectors in the same WinForms radio group.
        string[] channels = ["Red", "Green", "Blue"];
        Label[] channelLabels = channels.Select(channel =>
        {
            Control selector = fields["rb" + channel];
            controls.First(control => control.Name == "nud" + channel).AccessibleName = selector.Text.TrimEnd(':', '：');
            return new Label
            {
                Text = selector.Text, Name = "colorLabel" + channel,
                Bounds = new Rectangle(selector.Left, selector.Top, scale(86), selector.Height),
                TextAlign = ContentAlignment.MiddleLeft, ForeColor = palette.Text, BackColor = palette.Background
            };
        }).ToArray();
        dialog.Controls.AddRange(channelLabels);
        ContextMenuStrip options = CreateOptionsMenu(dialog, palette, transparency, fields);
        MenuButton more = DialogChrome.CreateOptionsButton(options, palette);
        more.Name = "colorMoreOptions";
        more.AlignMenuRight = true;
        more.Size = new Size(scale(108), scale(32));
        more.TabIndex = clipboard.TabIndex + 1;
        dialog.Controls.Add(more);
        void PositionButton()
        {
            DialogChrome.SizeOptionsButton(more);
            float dpi = dialog.DeviceDpi / 96f;
            more.Location = new Point((int)Math.Round(504 * dpi) - more.Width, (int)Math.Round(240 * dpi));
        }
        PositionButton();
        more.DpiChangedAfterParent += (_, _) => PositionButton();
        Fit(dialog, new Size(scale(CompactSize.Width), scale(CompactSize.Height)));
    }

    private static ContextMenuStrip CreateOptionsMenu(ColorPickerForm dialog, CapturePalette palette, bool transparency,
        Dictionary<string, Control> fields)
    {
        ContextMenuStrip menu = new()
        {
            Name = "colorMoreOptionsMenu", AccessibleName = Strings.EditorMoreOptions,
            ShowImageMargin = false, ShowCheckMargin = false, AutoSize = false
        };
        Panel fieldsPanel = new() { BackColor = palette.MenuSurface, Font = dialog.Font };
        ToolStripControlHost host = new(fieldsPanel) { AutoSize = false, Margin = Padding.Empty, Padding = Padding.Empty };
        menu.Items.Add(host);
        dialog.Disposed += (_, _) => menu.Dispose();
        DialogChrome.StyleEditorPopup(menu, dialog, palette, transparency);

        // Parenting all six radio buttons to this panel retains native mutual exclusion.
        Control[] rgb = [fields["rbRed"], fields["rbGreen"], fields["rbBlue"]];
        (Control Caption, Control Number, Control Unit)[] hsb =
        [
            (fields["rbHue"], fields["nudHue"], fields["lblHue"]),
            (fields["rbSaturation"], fields["nudSaturation"], fields["lblSaturationPerc"]),
            (fields["rbBrightness"], fields["nudBrightness"], fields["lblBrightnessPerc"])
        ];
        (Control Caption, Control Number, Control Unit)[] cmyk =
        [
            (fields["lblCyan"], fields["nudCyan"], fields["lblCyanPerc"]),
            (fields["lblMagenta"], fields["nudMagenta"], fields["lblMagentaPerc"]),
            (fields["lblYellow"], fields["nudYellow"], fields["lblYellowPerc"]),
            (fields["lblKey"], fields["nudKey"], fields["lblKeyPerc"])
        ];
        Control colorName = fields["lblName"], colorNameValue = fields["lblNameValue"];
        void Add(Control control)
        {
            control.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            control.BackColor = palette.MenuSurface;
            control.TabIndex = fieldsPanel.Controls.Count;
            fieldsPanel.Controls.Add(control);
        }
        foreach (Control mode in rgb)
        {
            mode.Text = mode.Text.TrimEnd(':', '：');
            Add(mode);
        }
        foreach (var row in hsb.Concat(cmyk))
        {
            Add(row.Caption); Add(row.Number); Add(row.Unit);
            row.Number.Controls[0].AccessibleName = row.Caption.Text.TrimEnd(':', '：');
        }
        Add(colorName); Add(colorNameValue);
        ((Label)colorNameValue).TextAlign = ContentAlignment.MiddleLeft;
        ((Label)colorNameValue).AutoEllipsis = true;

        void Arrange()
        {
            int S(int value) => (int)Math.Round(value * dialog.DeviceDpi / 96f);
            using Graphics graphics = dialog.CreateGraphics();
            int LabelWidth(Control control) => TextRenderer.MeasureText(graphics, control.Text, control.Font, Size.Empty,
                TextFormatFlags.SingleLine | TextFormatFlags.NoPadding).Width + S(control is RadioButton ? 20 : 0);
            int inset = S(ButtonSpacing.Horizontal), gap = S(ButtonSpacing.IconGap), numberWidth = S(78), unitWidth = S(16);
            int hsbLabel = hsb.Max(row => LabelWidth(row.Caption));
            int cmykLabel = Math.Max(LabelWidth(colorName), cmyk.Max(row => LabelWidth(row.Caption)));
            int ColumnWidth(int label) => label + gap + numberWidth + S(4) + unitWidth;
            int x = inset;
            foreach (Control mode in rgb)
            {
                int width = LabelWidth(mode) + S(2);
                mode.Bounds = new Rectangle(x, inset, width, S(24));
                x += width + S(12);
            }
            int right = Math.Max(x - S(12), inset + ColumnWidth(hsbLabel)) + S(16);
            int firstRow = inset + S(30), pitch = S(32);
            void ArrangeColumn((Control Caption, Control Number, Control Unit)[] rows, int left, int labelWidth)
            {
                for (int i = 0; i < rows.Length; i++)
                {
                    var (caption, number, unit) = rows[i];
                    int y = firstRow + i * pitch;
                    caption.SetBounds(left, y + S(4), labelWidth, S(20));
                    number.Bounds = new Rectangle(left + labelWidth + gap, y, numberWidth, S(28));
                    unit.SetBounds(number.Right + S(4), y + S(5), unitWidth, S(18));
                }
            }
            ArrangeColumn(hsb, inset, hsbLabel);
            ArrangeColumn(cmyk, right, cmykLabel);
            int lastRow = firstRow + 3 * pitch;
            colorName.Location = new Point(right, inset + S(3));
            colorNameValue.Bounds = new Rectangle(right + cmykLabel + gap, inset, numberWidth + unitWidth, S(24));
            host.Size = new Size(right + ColumnWidth(cmykLabel) + inset, lastRow + S(28) + inset);
            menu.Padding = new Padding(S(4));
            menu.ClientSize = host.Size + menu.Padding.Size;
        }

        Arrange();
        menu.Opening += (_, _) => Arrange();
        return menu;
    }

    private static void Fit(Form dialog, Size content)
    {
        // Keep every field reachable on a screen narrower than the scaled dialog.
        dialog.AutoScrollPosition = Point.Empty;
        Size frame = dialog.Size - dialog.ClientSize;
        Rectangle workArea = Screen.FromControl(dialog).WorkingArea;
        Size max = workArea.Size - frame;
        dialog.AutoScroll = content.Width > max.Width || content.Height > max.Height;
        dialog.AutoScrollMinSize = dialog.AutoScroll ? content : Size.Empty;
        dialog.ClientSize = new Size(Math.Min(content.Width, max.Width), Math.Min(content.Height, max.Height));
        if (dialog.Visible)
        {
            int left = Math.Clamp(dialog.Left, workArea.Left, Math.Max(workArea.Left, workArea.Right - dialog.Width));
            int top = Math.Clamp(dialog.Top, workArea.Top, Math.Max(workArea.Top, workArea.Bottom - dialog.Height));
            dialog.Location = new Point(left, top);
        }
    }

    private static void StyleSwatch(ColorButton swatch, CapturePalette palette)
    {
        swatch.FlatStyle = FlatStyle.Flat;
        swatch.FlatAppearance.BorderSize = 0;
        swatch.UseVisualStyleBackColor = false;
        float scale = (swatch.Parent?.DeviceDpi ?? swatch.DeviceDpi) / 96f;
        int size = (int)Math.Round(16 * scale);
        swatch.Size = new Size(size, size);
        swatch.Margin = new Padding((int)Math.Round(scale));
        swatch.BorderColor = palette.FieldBorder.IsEmpty ? palette.Secondary : palette.FieldBorder;
        swatch.AccessibleName = "#" + ColorHelpers.ColorToHex(swatch.Color);
        swatch.Paint += (_, e) =>
        {
            // The ColorButton draws the sample on top. Retain its RGB and alpha.
            swatch.BorderColor = swatch.Focused ? palette.Accent : palette.FieldBorder.IsEmpty ? palette.Secondary : palette.FieldBorder;
        };
        swatch.GotFocus += (_, _) => swatch.Invalidate();
        swatch.LostFocus += (_, _) => swatch.Invalidate();
    }

    private static void StyleRadio(RadioButton radio, CapturePalette palette)
    {
        radio.BackColor = palette.Background;
        radio.ForeColor = palette.Text;
        radio.FlatStyle = FlatStyle.Flat;
        radio.UseVisualStyleBackColor = false;
        radio.Cursor = Cursors.Hand;
        bool hovering = false;
        radio.MouseEnter += (_, _) => { hovering = true; radio.Invalidate(); };
        radio.MouseLeave += (_, _) => { hovering = false; radio.Invalidate(); };
        radio.CheckedChanged += (_, _) => radio.Invalidate();
        radio.GotFocus += (_, _) => radio.Invalidate();
        radio.LostFocus += (_, _) => radio.Invalidate();
        radio.ChangeUICues += (_, _) => radio.Invalidate();
        radio.Paint += (_, e) =>
        {
            float s = radio.DeviceDpi / 96f;
            Graphics g = e.Graphics;
            g.Clear(palette.Background);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            bool rtl = radio.RightToLeft == RightToLeft.Yes;
            RectangleF mark = new(rtl ? radio.Width - 15 * s : s, (radio.Height - 13 * s) / 2, 13 * s, 13 * s);
            Color edge = radio.Checked && radio.Enabled ? palette.Accent :
                palette.FieldBorder.IsEmpty ? palette.Secondary : palette.FieldBorder;
            using SolidBrush face = new(hovering && radio.Enabled ? palette.Hover : palette.Surface);
            using Pen ring = new(edge, s);
            g.FillEllipse(face, mark);
            g.DrawEllipse(ring, mark);
            if (radio.Checked)
            {
                mark.Inflate(-3 * s, -3 * s);
                using SolidBrush dot = new(edge);
                g.FillEllipse(dot, mark);
            }
            int leading = (int)Math.Round(18 * s);
            Rectangle caption = new(rtl ? 0 : leading, 0, Math.Max(0, radio.Width - leading), radio.Height);
            TextRenderer.DrawText(g, radio.Text, radio.Font, caption, radio.Enabled ? palette.Text : palette.Secondary,
                TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                (rtl ? TextFormatFlags.Right | TextFormatFlags.RightToLeft : TextFormatFlags.Left));
            if (DialogChrome.HasKeyboardFocus(radio))
                CaptureDrawing.DrawInsideBorder(g, radio.ClientRectangle, palette.CornerRadius(3) * s, palette.Accent, s);
        };
    }
}
