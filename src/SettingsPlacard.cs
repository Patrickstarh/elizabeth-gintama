using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace ElizabethDesktopPet
{
    internal enum Setting
    {
        None, Interact, Hop, Dance, Umbrella, AutoWalk, Pin, HideInFullscreen, Chinese, English, Japanese,
        Original, Gintoki, Kagura, Beret, Katsura, WaitOne, WaitFive, WaitTen, WaitCustom, WaitForInteraction,
        WaitInput, ConfirmWait, CancelWait, ReturnToCorner, Exit, Dismiss,
    }

    internal sealed class SettingsPlacard : Form
    {
        private const int BoardWidth = 282;
        private const int BoardHeight = 482;
        private const int ScreenMargin = 6;
        private const int WaitRowTop = 393;
        private const int WaitRowHeight = 32;
        private const int ExitRowTop = 439;
        private const int ExitRowHeight = 25;
        private static readonly Color Ink = Color.FromArgb(61, 43, 35);
        private static readonly Color WarmInk = Color.FromArgb(120, 86, 63);
        private static readonly Color Green = Color.FromArgb(66, 111, 91);
        private static readonly Color GreenInk = Color.FromArgb(43, 82, 65);
        private static readonly Color Wood = Color.FromArgb(147, 95, 64);
        private static readonly Color Paper = Color.FromArgb(255, 249, 232);
        private static readonly Color ButtonFill = Color.FromArgb(245, 234, 212);
        private static readonly Button[] Actions =
        {
            new Button(Setting.Interact, "举牌", 18, 55, 118, 33),
            new Button(Setting.Hop, "跳一下", 146, 55, 118, 33),
        };
        private static readonly Button[] UmbrellaActions =
        {
            new Button(Setting.Interact, "加速或跳舞", 18, 55, 100, 33),
            new Button(Setting.Hop, "跳一下", 124, 55, 67, 33),
            new Button(Setting.Dance, "跳个舞", 197, 55, 67, 33),
        };
        private static readonly Button[] Options = Array.FindAll(new[]
        {
            new Button(Setting.Umbrella, "雨伞装饰", 18, 101, BoardWidth - 36, 33),
            new Button(Setting.AutoWalk, "自动散步", 18, 135, BoardWidth - 36, 33),
            new Button(Setting.Pin, "始终置顶", 18, 169, BoardWidth - 36, 33),
            new Button(Setting.HideInFullscreen, "全屏时隐藏", 18, 203, BoardWidth - 36, 33),
            new Button(Setting.Chinese, "中文", 18, 261, 77, 32),
            new Button(Setting.English, "English", 102, 261, 78, 32),
            new Button(Setting.Japanese, "日文原版", 187, 261, 77, 32),
            new Button(Setting.Original, "原版", 18, 327, KatsuraHair.Enabled ? 45 : 57, 32),
            new Button(Setting.Gintoki, "银时", KatsuraHair.Enabled ? 68 : 81, 327, KatsuraHair.Enabled ? 45 : 57, 32),
            new Button(Setting.Kagura, "神乐", KatsuraHair.Enabled ? 118 : 144, 327, KatsuraHair.Enabled ? 45 : 57, 32),
            new Button(Setting.Katsura, "桂", 168, 327, 42, 32),
            new Button(Setting.Beret, "贝雷帽", KatsuraHair.Enabled ? 215 : 207, 327, KatsuraHair.Enabled ? 49 : 57, 32),
            new Button(Setting.WaitOne, "1 分", 18, WaitRowTop, 42, WaitRowHeight),
            new Button(Setting.WaitFive, "5 分", 65, WaitRowTop, 42, WaitRowHeight),
            new Button(Setting.WaitTen, "10 分", 112, WaitRowTop, 42, WaitRowHeight),
            new Button(Setting.WaitCustom, "自定义", 159, WaitRowTop, 49, WaitRowHeight),
            new Button(Setting.WaitForInteraction, "仅互动", 213, WaitRowTop, 51, WaitRowHeight),
            new Button(Setting.ReturnToCorner, "回角落", 18, ExitRowTop, 63, ExitRowHeight),
            new Button(Setting.Exit, "退出桌宠", BoardWidth / 2 - 36, ExitRowTop, 72, ExitRowHeight),
            new Button(Setting.Dismiss, "", BoardWidth - 49, 15, 31, 31),
        }, option => KatsuraHair.Enabled || option.Value != Setting.Katsura);

        private static readonly Rectangle WaitInputBounds = new Rectangle(18, WaitRowTop, 132, WaitRowHeight);
        private static readonly Button ConfirmWait = new Button(Setting.ConfirmWait, "确定", 156, WaitRowTop, 51, WaitRowHeight);
        private static readonly Button CancelWait = new Button(Setting.CancelWait, "取消", 213, WaitRowTop, 51, WaitRowHeight);

        private readonly Action<Setting> choose;
        private readonly Action<int> setCornerWait;
        private readonly Font heading = new Font("Microsoft YaHei UI", 22, FontStyle.Bold, GraphicsUnit.Pixel);
        private readonly Font label = new Font("Microsoft YaHei UI", 14, FontStyle.Regular, GraphicsUnit.Pixel);
        private readonly Font small = new Font("Microsoft YaHei UI", 12, FontStyle.Regular, GraphicsUnit.Pixel);
        private readonly Font buttonFont = new Font("Microsoft YaHei UI", 12, FontStyle.Bold, GraphicsUnit.Pixel);
        private readonly Font signature = new Font("Segoe UI", 9, FontStyle.Italic, GraphicsUnit.Pixel);
        private readonly StringFormat centered = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            FormatFlags = StringFormatFlags.NoWrap
        };
        private readonly StringFormat leading = new StringFormat { LineAlignment = StringAlignment.Center };
        private readonly SolidBrush paint = new SolidBrush(Color.Transparent);
        private readonly GraphicsPath shape = new GraphicsPath();
        private LayeredSurface surface;
        private Rectangle work;
        private bool umbrella;
        private bool autoWalk;
        private bool pinned;
        private bool changingPin;
        private bool hideInFullscreen;
        private Setting cornerWaitSelection;
        private int cornerWaitMinutes;
        private TextBox cornerInput;
        private bool invalidCornerInput;
        private string customWaitSummary;
        private Setting language;
        private Setting look;
        private Setting highlighted;
        private Setting pressed;

        internal SettingsPlacard(Form owner, Action<Setting> choose, Action<int> setCornerWait)
        {
            this.choose = choose;
            this.setCornerWait = setCornerWait;
            Owner = owner;
            Text = "伊丽莎白设置";
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
        }

        internal bool IsEditingCornerWait { get { return cornerInput != null; } }

        private Button[] ActionButtons { get { return umbrella ? UmbrellaActions : Actions; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams parameters = base.CreateParams;
                parameters.ExStyle |= LayeredSurface.Layered | LayeredSurface.ToolWindow;
                return parameters;
            }
        }

        internal void Fit(Rectangle area, float scale, int sideRoom)
        {
            work = area;
            // Preserve a readable panel on narrow displays where a little overlap is unavoidable.
            int maxWidth = Math.Min(area.Width - 2 * ScreenMargin, Math.Max(170, sideRoom - ScreenMargin));
            float fit = Math.Min(scale, Math.Min(maxWidth / (float)BoardWidth,
                                                (area.Height - 2 * ScreenMargin) / (float)BoardHeight));
            Size size = new Size(Math.Max(1, (int)Math.Round(BoardWidth * fit)),
                                 Math.Max(1, (int)Math.Round(BoardHeight * fit)));
            if (ClientSize != size)
            {
                ReleaseSurface();
                ClientSize = size;
            }
        }

        internal PointF FollowGrip(PointF grip, bool left, float raised)
        {
            float unit = Width / (float)BoardWidth;
            float gap = 7 * unit;
            int x = (int)Math.Round(left ? grip.X - gap - Width : grip.X + gap);
            int y = (int)Math.Round(grip.Y - Height * 0.79f + (1 - raised) * 22 * unit);
            var location = new Point(Clamp(x, work.Left + ScreenMargin, work.Right - ScreenMargin - Width),
                                     Clamp(y, work.Top + ScreenMargin, work.Bottom - ScreenMargin - Height));
            if (location != Location)
                Location = location;

            // The support meets the wood even when the board has been moved up or down to fit the screen.
            float contactY = Clamp(grip.Y - (6 + 14 * raised) * unit, Top + 16 * unit, Bottom - 16 * unit);
            return new PointF(left ? Right - 7 * unit : Left + 7 * unit, contactY);
        }

        private static float Clamp(float value, float min, float max) { return Math.Max(min, Math.Min(value, max)); }
        private static int Clamp(int value, int min, int max) { return Math.Max(min, Math.Min(value, max)); }

        internal static int? CornerMinutesFor(Setting option)
        {
            switch (option)
            {
                case Setting.WaitOne: return 1;
                case Setting.WaitFive: return 5;
                case Setting.WaitTen: return 10;
                case Setting.WaitForInteraction: return 0;
                default: return null;
            }
        }

        internal void UpdateOptions(bool useUmbrella, bool walk, bool pin, PlacardLanguage selected, Headwear headwear,
                                    int waitMinutes, bool hideFullscreen)
        {
            hideInFullscreen = hideFullscreen;
            cornerWaitMinutes = waitMinutes;
            cornerWaitSelection = Setting.WaitCustom;
            foreach (Button option in Options)
            {
                if (CornerMinutesFor(option.Value) == waitMinutes)
                {
                    cornerWaitSelection = option.Value;
                    break;
                }
            }
            customWaitSummary = cornerWaitSelection == Setting.WaitCustom ? waitMinutes + " 分钟" : null;
            umbrella = useUmbrella;
            autoWalk = walk;
            pinned = pin;
            language = selected == PlacardLanguage.Chinese ? Setting.Chinese :
                       selected == PlacardLanguage.English ? Setting.English : Setting.Japanese;
            switch (headwear)
            {
                case Headwear.Gintoki: look = Setting.Gintoki; break;
                case Headwear.Kagura: look = Setting.Kagura; break;
                case Headwear.Beret: look = Setting.Beret; break;
                case Headwear.Katsura: look = Setting.Katsura; break;
                default: look = Setting.Original; break;
            }
            TopMost = pinned;
            if (Visible)
                Present();
        }

        private void ActivateSetting(Setting selected)
        {
            switch (selected)
            {
                case Setting.WaitCustom:
                    BeginCornerEdit();
                    return;
                case Setting.WaitInput:
                    cornerInput.Focus();
                    cornerInput.SelectAll();
                    Present();
                    return;
                case Setting.ConfirmWait:
                    ConfirmCornerEdit();
                    return;
                case Setting.CancelWait:
                    EndCornerEdit();
                    Present();
                    return;
                default:
                    choose(selected);
                    return;
            }
        }

        private void BeginCornerEdit()
        {
            // The layered board paints the field. A clipped native edit control retains keyboard and clipboard behavior.
            cornerInput = new TextBox
            {
                Location = new Point(-180, 0), Width = 160, MaxLength = 10,
                AccessibleName = "角落停留（分钟）", Text = Math.Max(1, cornerWaitMinutes).ToString(),
            };
            cornerInput.TextChanged += (sender, args) =>
            {
                invalidCornerInput = false;
                if (Visible)
                    Present();
            };
            cornerInput.KeyUp += (sender, args) =>
            {
                if (Visible)
                    Present();
            };
            Controls.Add(cornerInput);
            Activate();
            cornerInput.Focus();
            cornerInput.SelectAll();
            Present();
        }

        private void ConfirmCornerEdit()
        {
            int minutes;
            if (!int.TryParse(cornerInput.Text, out minutes) || minutes <= 0)
            {
                invalidCornerInput = true;
                cornerInput.Focus();
                cornerInput.SelectAll();
                Present();
                return;
            }

            EndCornerEdit();
            setCornerWait(minutes);
        }

        private void EndCornerEdit()
        {
            if (cornerInput == null)
                return;

            TextBox input = cornerInput;
            cornerInput = null;
            invalidCornerInput = false;
            highlighted = Setting.None;
            Cursor = Cursors.Default;
            input.Dispose();
        }

        internal void ChangePin(bool value)
        {
            // Reordering the owner can deactivate its board before the board is reordered too.
            changingPin = true;
            try
            {
                Owner.TopMost = value;
                TopMost = value;
                Activate();
            }
            finally
            {
                changingPin = false;
            }
        }

        internal void Present()
        {
            if (surface == null)
                surface = new LayeredSurface(ClientSize.Width, ClientSize.Height);
            Draw(surface.Canvas, surface.Size);
            surface.Present(Handle);
        }

        private void Draw(Graphics canvas, Size size)
        {
            canvas.ResetTransform();
            canvas.Clear(Color.Transparent);
            canvas.SmoothingMode = SmoothingMode.AntiAlias;
            canvas.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            canvas.ScaleTransform(size.Width / (float)BoardWidth, size.Height / (float)BoardHeight);

            Fill(canvas, new Rectangle(3, 6, BoardWidth - 6, BoardHeight - 9), 13, Color.FromArgb(64, 57, 33, 22));
            Round(new Rectangle(3, 3, BoardWidth - 6, BoardHeight - 9), 13);
            using (var wood = new LinearGradientBrush(new Point(27, 3), new Point(BoardWidth - 38, BoardHeight - 4),
                                                     Color.FromArgb(201, 150, 103), Wood))
            using (var edge = new Pen(Color.FromArgb(94, 59, 42), 1.6f))
            {
                canvas.FillPath(wood, shape);
                canvas.DrawPath(edge, shape);
            }
            Fill(canvas, new Rectangle(10, 10, BoardWidth - 20, BoardHeight - 23), 8, Paper);
            using (var grain = new Pen(Color.FromArgb(114, 251, 223, 180), 0.8f))
            {
                canvas.DrawLine(grain, 20, 6, 62, 6);
                canvas.DrawLine(grain, BoardWidth - 63, 7, BoardWidth - 20, 7);
                canvas.DrawLine(grain, 20, BoardHeight - 10, BoardWidth - 30, BoardHeight - 10);
            }
            TextAt(canvas, "设置", heading, Ink, new Rectangle(21, 14, 165, 34), leading);
            Separator(canvas, 94);
            Separator(canvas, 239);
            Separator(canvas, 301);
            TextAt(canvas, "牌子语言", small, WarmInk, new Rectangle(22, 241, 170, 19), leading);
            TextAt(canvas, "造型", small, WarmInk, new Rectangle(22, 307, 120, 19), leading);
            Separator(canvas, 367);
            if (IsEditingCornerWait)
            {
                string caption = invalidCornerInput ? "请输入大于 0 的整数" : "自定义角落停留";
                TextAt(canvas, caption, small, invalidCornerInput ? Color.Firebrick : WarmInk,
                       new Rectangle(22, 373, 240, 19), leading);
                DrawCornerEditor(canvas);
            }
            else
            {
                TextAt(canvas, "角落停留", small, WarmInk, new Rectangle(22, 373, 100, 19), leading);
                if (customWaitSummary != null)
                    TextAt(canvas, customWaitSummary, small, GreenInk, new Rectangle(121, 373, 143, 19), centered);
            }
            Separator(canvas, 433);

            foreach (Button item in ActionButtons)
                DrawButton(canvas, item);
            foreach (Button item in Options)
                if (!IsEditingCornerWait || item.Bounds.Top != WaitRowTop)
                    DrawButton(canvas, item);
            TextAt(canvas, "zyz", signature, Color.FromArgb(151, 126, 103),
                   new Rectangle(BoardWidth - 47, ExitRowTop, 31, ExitRowHeight), centered);
            canvas.Flush(FlushIntention.Sync);
        }

        private void DrawCornerEditor(Graphics canvas)
        {
            Fill(canvas, WaitInputBounds, 6, Color.FromArgb(255, 253, 247));
            using (var border = new Pen(invalidCornerInput ? Color.Firebrick : Green))
                canvas.DrawPath(border, shape);

            var numberBox = new Rectangle(27, WaitRowTop, 89, WaitRowHeight);
            string text = cornerInput.Text;
            int selectionStart = cornerInput.SelectionStart;
            int selectionEnd = selectionStart + cornerInput.SelectionLength;
            float selectionLeft = numberBox.Left + CornerTextWidth(canvas, text, selectionStart, numberBox.Width);
            float selectionRight = numberBox.Left + CornerTextWidth(canvas, text, selectionEnd, numberBox.Width);
            if (selectionRight > selectionLeft)
            {
                paint.Color = Color.FromArgb(217, 229, 207);
                canvas.FillRectangle(paint, selectionLeft, WaitRowTop + 6, selectionRight - selectionLeft, 20);
            }

            TextAt(canvas, text, label, Ink, numberBox, leading);
            if (selectionStart == selectionEnd && cornerInput.Focused)
            {
                using (var caret = new Pen(GreenInk))
                    canvas.DrawLine(caret, selectionLeft, WaitRowTop + 7, selectionLeft, WaitRowTop + 24);
            }
            TextAt(canvas, "分钟", small, WarmInk, new Rectangle(116, WaitRowTop, 30, WaitRowHeight), centered);
            DrawButton(canvas, ConfirmWait);
            DrawButton(canvas, CancelWait);
        }

        private float CornerTextWidth(Graphics canvas, string text, int count, int available)
        {
            return count == 0 ? 0 : Math.Min(available, canvas.MeasureString(text.Substring(0, count), label).Width);
        }

        private void DrawButton(Graphics canvas, Button item)
        {
            Rectangle box = item.Bounds;
            bool hot = highlighted == item.Value;
            bool selected = item.Value == language || item.Value == look ||
                            item.Value == cornerWaitSelection;
            switch (item.Value)
            {
                case Setting.Umbrella:
                case Setting.AutoWalk:
                case Setting.Pin:
                case Setting.HideInFullscreen:
                    if (hot)
                        Fill(canvas, box, 7, Color.FromArgb(244, 231, 207));
                    TextAt(canvas, item.Label, label, Ink, Rectangle.Inflate(box, -4, 0), leading);
                    bool on = item.Value == Setting.Umbrella ? umbrella : item.Value == Setting.AutoWalk ? autoWalk :
                              item.Value == Setting.Pin ? pinned : hideInFullscreen;
                    var pill = new Rectangle(box.Right - 40, box.Y + 7, 36, 19);
                    Fill(canvas, pill, 9, on ? Green : Color.FromArgb(196, 180, 153));
                    paint.Color = Color.FromArgb(255, 252, 243);
                    canvas.FillEllipse(paint, pill.X + (on ? 19 : 3), pill.Y + 3, 13, 13);
                    break;
                case Setting.Dismiss:
                    if (hot)
                        Fill(canvas, box, 9, Color.FromArgb(244, 231, 207));
                    using (var mark = new Pen(WarmInk, 1.7f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    {
                        canvas.DrawLine(mark, box.X + 11, box.Y + 11, box.X + 20, box.Y + 20);
                        canvas.DrawLine(mark, box.X + 20, box.Y + 11, box.X + 11, box.Y + 20);
                    }
                    break;
                case Setting.Exit:
                    if (hot)
                        Fill(canvas, box, 6, Color.FromArgb(248, 226, 210));
                    TextAt(canvas, item.Label, small, Color.FromArgb(141, 65, 54), box, centered);
                    break;
                default:
                    bool primary = item.Value == Setting.Interact || item.Value == Setting.ConfirmWait;
                    Color fill = primary ? (hot ? GreenInk : Green) : selected ? Color.FromArgb(217, 229, 207) :
                                 hot ? Color.FromArgb(236, 218, 184) : ButtonFill;
                    Fill(canvas, box, 7, fill);
                    if (selected || (hot && !primary))
                    {
                        Round(Rectangle.Inflate(box, -1, -1), 6);
                        using (var pen = new Pen(selected ? Green : WarmInk))
                            canvas.DrawPath(pen, shape);
                    }
                    TextAt(canvas, item.Label, buttonFont, primary ? Color.White : selected ? GreenInk : Ink, box, centered);
                    break;
            }
        }

        private static void Separator(Graphics canvas, int y)
        {
            using (var line = new Pen(Color.FromArgb(227, 208, 175)))
                canvas.DrawLine(line, 20, y, BoardWidth - 20, y);
        }

        private void TextAt(Graphics canvas, string text, Font font, Color color, Rectangle box, StringFormat align)
        {
            paint.Color = color;
            canvas.DrawString(text, font, paint, box, align);
        }

        private void Fill(Graphics canvas, Rectangle box, int radius, Color color)
        {
            Round(box, radius);
            paint.Color = color;
            canvas.FillPath(paint, shape);
        }

        private void Round(Rectangle box, int radius)
        {
            shape.Reset();
            int d = 2 * radius;
            shape.AddArc(box.Left, box.Top, d, d, 180, 90);
            shape.AddArc(box.Right - d, box.Top, d, d, 270, 90);
            shape.AddArc(box.Right - d, box.Bottom - d, d, d, 0, 90);
            shape.AddArc(box.Left, box.Bottom - d, d, d, 90, 90);
            shape.CloseFigure();
        }

        private Setting Hit(Point point)
        {
            var logical = new Point(point.X * BoardWidth / ClientSize.Width, point.Y * BoardHeight / ClientSize.Height);
            if (IsEditingCornerWait && logical.Y >= WaitRowTop && logical.Y < WaitRowTop + WaitRowHeight)
            {
                if (WaitInputBounds.Contains(logical))
                    return Setting.WaitInput;
                if (ConfirmWait.Bounds.Contains(logical))
                    return Setting.ConfirmWait;
                if (CancelWait.Bounds.Contains(logical))
                    return Setting.CancelWait;
                return Setting.None;
            }

            foreach (Button option in ActionButtons)
                if (option.Bounds.Contains(logical))
                    return option.Value;
            foreach (Button option in Options)
                if (option.Bounds.Contains(logical))
                    return option.Value;
            return Setting.None;
        }

        private void Highlight(Setting next)
        {
            if (highlighted == next)
                return;
            highlighted = next;
            Cursor = next == Setting.WaitInput ? Cursors.IBeam : next == Setting.None ? Cursors.Default : Cursors.Hand;
            if (Visible)
                Present();
        }

        protected override void OnMouseMove(MouseEventArgs e) { Highlight(Hit(e.Location)); }
        protected override void OnMouseLeave(EventArgs e) { Highlight(Setting.None); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
                pressed = Hit(e.Location);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            Setting selected = Hit(e.Location);
            if (e.Button == MouseButtons.Right)
                choose(Setting.Dismiss);
            else if (e.Button == MouseButtons.Left && pressed != Setting.None && pressed == selected)
                ActivateSetting(selected);
            pressed = Setting.None;
        }

        protected override bool ProcessCmdKey(ref Message message, Keys key)
        {
            if (IsEditingCornerWait)
            {
                if (key == Keys.Enter)
                    ConfirmCornerEdit();
                else if (key == Keys.Escape)
                    ActivateSetting(Setting.CancelWait);
                else
                    return base.ProcessCmdKey(ref message, key);
                return true;
            }

            if (key == Keys.Escape)
                choose(Setting.Dismiss);
            else if (key == Keys.Enter || key == Keys.Space)
                ActivateSetting(highlighted == Setting.None ? Setting.Interact : highlighted);
            else if (key == Keys.Tab || key == (Keys.Shift | Keys.Tab) || key == Keys.Up || key == Keys.Down)
                MoveHighlight(key == Keys.Up || key == (Keys.Shift | Keys.Tab) ? -1 : 1);
            else
                return base.ProcessCmdKey(ref message, key);
            return true;
        }

        private void MoveHighlight(int direction)
        {
            Button[] actions = ActionButtons;
            int count = actions.Length + Options.Length;
            int index = Array.FindIndex(actions, option => option.Value == highlighted);
            if (index < 0)
            {
                int optionIndex = Array.FindIndex(Options, option => option.Value == highlighted);
                index = optionIndex < 0 ? (direction > 0 ? -1 : 0) : actions.Length + optionIndex;
            }
            index = (index + direction + count) % count;
            Highlight(index < actions.Length ? actions[index].Value : Options[index - actions.Length].Value);
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            if (Visible && !changingPin)
                choose(Setting.Dismiss);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                choose(Setting.Dismiss);
            }
        }

        protected override void OnPaintBackground(PaintEventArgs e) { }
        protected override void OnPaint(PaintEventArgs e) { }

        internal void Dismiss()
        {
            Hide();
            EndCornerEdit();
            pressed = Setting.None;
            Highlight(Setting.None);
            ReleaseSurface();
            if (IsHandleCreated)
                DestroyHandle();
        }

        private void ReleaseSurface()
        {
            if (surface != null)
            {
                surface.Dispose();
                surface = null;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && !IsDisposed)
            {
                ReleaseSurface();
                shape.Dispose();
                paint.Dispose();
                leading.Dispose();
                centered.Dispose();
                signature.Dispose();
                buttonFont.Dispose();
                small.Dispose();
                label.Dispose();
                heading.Dispose();
            }
            base.Dispose(disposing);
        }

        private struct Button
        {
            internal readonly Setting Value;
            internal readonly string Label;
            internal readonly Rectangle Bounds;

            internal Button(Setting value, string label, int x, int y, int width, int height)
            {
                Value = value;
                Label = label;
                Bounds = new Rectangle(x, y, width, height);
            }
        }
    }
}
