using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace ElizabethDesktopPet
{
    internal static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [DllImport("kernel32.dll")]
        private static extern uint GetCurrentThreadId();

        [DllImport("user32.dll")]
        private static extern IntPtr GetThreadDesktop(uint threadId);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool GetUserObjectInformation(IntPtr handle, int index, StringBuilder buffer,
                                                            int bytes, out int bytesNeeded);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindow(string className, string title);

        [DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);

        [STAThread]
        private static void Main()
        {
            try
            {
                Run();
            }
            catch (Exception error)
            {
                string log = PetDiagnostics.SaveFailure(error);
                string details = log == null ? error.Message : "异常详情已写入日志。\r\n" + log;
                MessageBox.Show("伊丽莎白桌宠遇到异常，已停止运行。\r\n\r\n" + details,
                                PetWindow.Caption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                Environment.ExitCode = 1;
            }
        }

        private static void Run()
        {
            // Windows can host multiple independent desktops in one session.
            var desktop = new StringBuilder(256);
            int bytesNeeded;
            bool hasDesktop = GetUserObjectInformation(GetThreadDesktop(GetCurrentThreadId()), 2,
                                                       desktop, desktop.Capacity * 2, out bytesNeeded);
            string desktopKey = hasDesktop ? desktop.ToString() : Process.GetCurrentProcess().Id.ToString();
            bool firstInstance;
            using (var instance = new Mutex(true, @"Local\Gintama.ElizabethDesktopPet." + desktopKey, out firstInstance))
            {
                if (!firstInstance)
                {
                    IntPtr existing = FindWindow(null, PetWindow.Caption);
                    if (existing != IntPtr.Zero)
                        PostMessage(existing, PetWindow.Greet, IntPtr.Zero, IntPtr.Zero);
                    return;
                }

                SetProcessDPIAware();
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                using (var pet = new PetWindow())
                    Application.Run(pet);
            }
        }
    }

    internal sealed class PetWindow : Form
    {
        internal const string Caption = "伊丽莎白桌宠";
        internal const int Greet = 0x8001;
        private const int PlacardReach = 151;
        private const int ActiveTick = 33;
        private const int QuietTick = 100;
        private const int FullscreenTick = 350;
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly PetAnimation animation = new PetAnimation();
        private readonly DesktopWalk walk = new DesktopWalk();
        private readonly PetPreferences preferences = PetPreferences.Load();
        private readonly Random rainTiming = new Random();
        private readonly ElizabethArt art = new ElizabethArt();
        private readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = ActiveTick };
        private readonly LayeredSurface surface;
        private readonly float scale;
        private RainWindow rain;
        private SettingsPlacard settings;
        private Matrix settingsFrame;
        private readonly PointF[] settingsPost = new PointF[1];
        private bool settingsOpen;
        private bool settingsLeft;
        private bool refreshSettingsLayout;
        private bool settingsButtonDown;
        private double settingsRaisedAt;
        private bool autoWalk = true;
        private bool umbrella;
        private Headwear headwear;
        private Point pointerStart;
        private Point windowStart;
        private bool pointerDown;
        private bool cornerClick;
        private bool dragging;
        private bool danceNext;
        private PlacardLanguage placardLanguage;
        private bool hideInFullscreen;
        private bool hiddenForFullscreen;
        private bool greetWhenVisible;
        private double nextFullscreenCheck;
        private double nextUmbrellaShake = 16;
        private int placardIndex;
        private Pose renderedPose;
        private IntPtr renderedWindow;
        private Rectangle walkArea;
        private double refreshWalkAreaAt;

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int key);

        internal PetWindow()
        {
            placardLanguage = preferences.Language;
            headwear = preferences.Look;
            umbrella = preferences.Umbrella;
            hideInFullscreen = preferences.HideInFullscreen;
            walk.CornerWaitMinutes = preferences.CornerWaitMinutes;

            Text = Caption;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            TopMost = true;

            using (var desktop = Graphics.FromHwnd(IntPtr.Zero))
                scale = desktop.DpiX / 96f;

            ClientSize = new Size((int)Math.Round(ElizabethArt.Width * scale),
                                  (int)Math.Round(ElizabethArt.Height * scale));
            surface = new LayeredSurface(Width, Height);
            Rectangle work = Screen.FromPoint(Cursor.Position).WorkingArea;
            Location = new Point(work.Right - Width / 2 - (int)((PlacardReach + 8) * scale), work.Bottom - Height - 8);

            timer.Tick += (sender, args) => Tick();
        }

        private double Now { get { return clock.Elapsed.TotalSeconds; } }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams parameters = base.CreateParams;
                parameters.ExStyle |= LayeredSurface.WindowStyles;
                return parameters;
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (UpdateFullscreen(Now))
                greetWhenVisible = true;
            else
            {
                ShowGreeting();
                Render(Now);
            }
            timer.Start();
        }

        protected override void OnPaintBackground(PaintEventArgs e) { }

        protected override void OnPaint(PaintEventArgs e) { }

        protected override void WndProc(ref Message message)
        {
            if (message.Msg == Greet)
            {
                if (hiddenForFullscreen)
                    greetWhenVisible = true;
                else
                    ShowGreeting();
                return;
            }

            if (message.Msg == 0x007E || message.Msg == 0x001A)
            {
                refreshWalkAreaAt = 0;
                refreshSettingsLayout = settingsOpen;
            }

            base.WndProc(ref message);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left)
                return;
            if (settingsOpen)
            {
                CloseSettings();
                return;
            }

            walk.CancelReturnToCorner(Now);
            cornerClick = (ModifierKeys & Keys.Shift) != 0;
            pointerStart = PointToScreen(e.Location);
            windowStart = Location;
            pointerDown = true;
            SetTickInterval(ActiveTick);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            Point pointer = PointToScreen(e.Location);
            if (e.Button == MouseButtons.Left && pointerDown)
                ReleasePointer(pointer);
            else if (e.Button == MouseButtons.Right && !pointerDown)
            {
                if (settingsOpen)
                    CloseSettings();
                else
                    OpenSettings();
            }
        }

        private void Tick()
        {
            if (UpdateFullscreen(Now))
                return;

            Point cursor = Cursor.Position;
            if (settingsOpen)
            {
                bool buttonDown = GetAsyncKeyState(0x01) < 0 || GetAsyncKeyState(0x02) < 0;
                if (buttonDown && !settingsButtonDown && !settings.Bounds.Contains(cursor) && !CursorIsOverPet(cursor))
                    CloseSettings();
                settingsButtonDown = buttonDown;
            }
            // A non-activating window can lose mouse messages outside its visible pixels.
            if (pointerDown)
            {
                int primaryButton = SystemInformation.MouseButtonsSwapped ? 0x02 : 0x01;
                if (GetAsyncKeyState(primaryButton) < 0)
                    FollowPointer(cursor);
                else
                    ReleasePointer(cursor);
            }

            double now = Now;
            if (umbrella && now >= nextUmbrellaShake && !pointerDown && !settingsOpen &&
                !animation.IsPlaying(now) && !walk.IsSprinting(now) && walk.DozingFor(now) == 0)
            {
                animation.PlayUmbrellaShake(now);
                nextUmbrellaShake = now + 20 + rainTiming.NextDouble() * 12;
            }

            bool canWalk = !pointerDown && !settingsOpen && !animation.IsPlaying(now) &&
                           (walk.IsReturningToCorner ||
                            (autoWalk && (walk.IsSprinting(now) || !CursorIsOverPet(cursor))));
            if (canWalk && now >= refreshWalkAreaAt)
            {
                walkArea = AllowedPositions(Screen.FromPoint(PetCenter).WorkingArea);
                refreshWalkAreaAt = now + 1;
            }

            Point position = walk.Advance(now, Location, walkArea, scale, canWalk);
            if (position != Location)
                Location = position;

            Render(now);
            const double lead = QuietTick / 1000.0 + 0.05;
            bool quiet = !pointerDown && !settingsOpen && !umbrella && !animation.IsPlaying(now) &&
                         renderedPose.Turn == 0 && renderedPose.BodyTurn == 0 && renderedPose.Pickup == 0 &&
                         renderedPose.KatsuraYaw == 0 && renderedPose.KatsuraTailLag == 0 && renderedPose.HeadwearSwing == 0 && renderedPose.HeadwearBounce == 0 &&
                         !walk.IsReturningToCorner && (!autoWalk || !walk.WalkWithin(now, lead)) &&
                         !PetAnimation.BlinkWithin(now, lead);
            SetTickInterval(quiet ? QuietTick : ActiveTick);
        }

        private bool UpdateFullscreen(double now)
        {
            if ((!hideInFullscreen && !hiddenForFullscreen) || pointerDown || now < nextFullscreenCheck)
                return hiddenForFullscreen;

            nextFullscreenCheck = now + FullscreenTick / 1000.0;
            bool cover = hideInFullscreen && FullscreenWindow.Covers(Screen.FromPoint(PetCenter).Bounds);
            if (cover == hiddenForFullscreen)
                return cover;

            hiddenForFullscreen = cover;
            if (cover)
            {
                CloseSettings();
                animation.Cancel();
                if (rain != null && rain.Visible)
                    rain.SuspendRain();
                Hide();
                SetTickInterval(FullscreenTick);
            }
            else
            {
                KeepPetOnScreen(PetCenter);
                Show();
                renderedWindow = IntPtr.Zero;
                SetTickInterval(ActiveTick);
                if (greetWhenVisible)
                {
                    greetWhenVisible = false;
                    ShowGreeting();
                }
            }

            return cover;
        }

        private void SetTickInterval(int interval)
        {
            if (timer.Interval != interval)
                timer.Interval = interval;
        }

        private Point PetCenter
        {
            get { return new Point(Left + Width / 2, Top + (int)((ElizabethArt.BodyTop + ElizabethArt.BodyBottom) / 2f * scale)); }
        }

        private bool CursorIsOverPet(Point cursor)
        {
            float x = (cursor.X - Left) / scale;
            float y = (cursor.Y - Top) / scale;
            bool hasCanopy = umbrella && !settingsOpen;
            int left = hasCanopy ? ElizabethArt.UmbrellaLeft : ElizabethArt.BodyLeft - 5;
            int right = hasCanopy ? ElizabethArt.UmbrellaRight : ElizabethArt.BodyRight + 5;
            int top = hasCanopy ? Math.Max(0, 35 - (int)(0.625f * HeadwearArt.UmbrellaClearance(headwear))) :
                                 ElizabethArt.BodyTop - 5 - Headroom;
            return x >= left && x <= right && y >= top && y <= ElizabethArt.BodyBottom + 5;
        }

        private int Headroom
        {
            get
            {
                switch (headwear)
                {
                    case Headwear.Gintoki: return 45;
                    case Headwear.Beret: return 24;
                    case Headwear.Kagura: return 9;
                    case Headwear.Katsura: return 28;
                    default: return 0;
                }
            }
        }

        private void FollowPointer(Point pointer)
        {
            int dx = pointer.X - pointerStart.X;
            int dy = pointer.Y - pointerStart.Y;
            if (!dragging)
            {
                Size threshold = SystemInformation.DragSize;
                if (Math.Abs(dx) <= threshold.Width / 2 && Math.Abs(dy) <= threshold.Height / 2)
                    return;

                dragging = true;
                walk.EndCornerWait();
                animation.Cancel();
                walk.StopSprint();
            }

            Location = new Point(windowStart.X + dx, windowStart.Y + dy);
        }

        private void ReleasePointer(Point pointer)
        {
            FollowPointer(pointer);
            pointerDown = false;
            Capture = false;
            bool returnToCorner = cornerClick;
            cornerClick = false;
            if (dragging)
            {
                dragging = false;
                KeepPetOnScreen(pointer);
                animation.PlayLanding(Now);
            }
            else if (returnToCorner)
            {
                ReturnToCorner();
            }
            else
            {
                Interact();
            }
        }

        private void ReturnToCorner()
        {
            animation.Cancel();
            double now = Now;
            walkArea = AllowedPositions(Screen.FromPoint(PetCenter).WorkingArea);
            refreshWalkAreaAt = now + 1;
            int margin = (int)Math.Round(8 * scale);
            int horizontalMargin = Math.Min(margin, (walkArea.Width - 1) / 2);
            int left = walkArea.Left + horizontalMargin;
            int right = walkArea.Right - 1 - horizontalMargin;
            int nearerX = Math.Abs(Left - left) < Math.Abs(Left - right) ? left : right;
            var destination = new Point(nearerX, Math.Max(walkArea.Top, walkArea.Bottom - 1 - margin));
            walk.ReturnToCorner(now, Location, destination);
            SetTickInterval(ActiveTick);
        }

        private void KeepPetOnScreen(Point pointer)
        {
            Rectangle allowed = AllowedPositions(Screen.FromPoint(pointer).WorkingArea);
            Location = new Point(Math.Max(allowed.Left, Math.Min(Left, allowed.Right - 1)),
                                 Math.Max(allowed.Top, Math.Min(Top, allowed.Bottom - 1)));
            refreshWalkAreaAt = 0;
        }

        private Rectangle AllowedPositions(Rectangle work)
        {
            // When the accessory is equipped, leave space for the whole canopy as it tilts.
            int left = work.Left - (int)((umbrella ? ElizabethArt.UmbrellaLeft : ElizabethArt.BodyLeft - 5) * scale);
            int right = work.Right - (int)((umbrella ? ElizabethArt.UmbrellaRight : ElizabethArt.BodyRight + 5) * scale);
            int top = work.Top - (umbrella ? 0 : (int)((ElizabethArt.BodyTop - 45 - Headroom) * scale));
            int bottom = work.Bottom - (int)((ElizabethArt.BodyBottom + 5) * scale);
            return Rectangle.FromLTRB(left, top, Math.Max(left, right) + 1, Math.Max(top, bottom) + 1);
        }

        private void OpenSettings()
        {
            SetTickInterval(ActiveTick);
            animation.Cancel();
            walk.CancelReturnToCorner(Now);
            walk.StopSprint();
            if (rain != null && rain.Visible)
                rain.SuspendRain();

            if (settings == null)
            {
                settings = new SettingsPlacard(this, ApplySetting, SetCornerWait);
                settingsFrame = new Matrix();
            }
            RefreshSettings();
            SetSettingsLayout();
            settingsRaisedAt = Now;
            settingsButtonDown = false;
            settingsOpen = true;
            Render(settingsRaisedAt);
            settings.Present();
            settings.Show();
            settings.Activate();
        }

        private void SetSettingsLayout()
        {
            Point center = PetCenter;
            Rectangle work = Screen.FromPoint(center).WorkingArea;
            int right = work.Right - center.X;
            int left = center.X - work.Left;
            int handReach = (int)Math.Ceiling(91 * scale);
            settings.Fit(work, scale, Math.Max(left, right) - handReach);
            settingsLeft = right < settings.Width + handReach && left > right;
        }

        private void CloseSettings()
        {
            if (!settingsOpen)
                return;

            settingsOpen = false;
            refreshSettingsLayout = false;
            settings.Dismiss();
            KeepPetOnScreen(PetCenter);
        }

        private void ApplySetting(Setting selected)
        {
            int? waitMinutes = SettingsPlacard.CornerMinutesFor(selected);
            if (waitMinutes.HasValue)
            {
                SetCornerWait(waitMinutes.Value);
                return;
            }

            switch (selected)
            {
                case Setting.Umbrella:
                    umbrella = !umbrella;
                    danceNext = false;
                    nextUmbrellaShake = Now + 16;
                    break;
                case Setting.HideInFullscreen:
                    hideInFullscreen = !hideInFullscreen;
                    nextFullscreenCheck = 0;
                    break;
                case Setting.AutoWalk:
                    autoWalk = !autoWalk;
                    break;
                case Setting.Pin:
                    settings.ChangePin(!TopMost);
                    break;
                case Setting.Chinese: SelectLanguage(PlacardLanguage.Chinese); break;
                case Setting.English: SelectLanguage(PlacardLanguage.English); break;
                case Setting.Japanese: SelectLanguage(PlacardLanguage.Japanese); break;
                case Setting.Original: headwear = Headwear.None; break;
                case Setting.Gintoki:
                    SelectCostumeWithNote(Headwear.Gintoki, PlacardArt.SweetsFor(placardLanguage));
                    return;
                case Setting.Katsura:
                    if (KatsuraHair.Enabled)
                        SelectCostumeWithNote(Headwear.Katsura, PlacardArt.KatsuraFor(placardLanguage));
                    return;
                case Setting.Kagura: headwear = Headwear.Kagura; break;
                case Setting.Beret: headwear = Headwear.Beret; break;
                case Setting.Dismiss:
                    CloseSettings();
                    return;
                case Setting.Interact:
                    CloseSettings();
                    Interact();
                    return;
                case Setting.Hop:
                    CloseSettings();
                    walk.EndCornerWait();
                    animation.PlayHop(Now);
                    return;
                case Setting.Dance:
                    CloseSettings();
                    Dance();
                    return;
                case Setting.ReturnToCorner:
                    CloseSettings();
                    ReturnToCorner();
                    return;
                case Setting.Exit:
                    CloseSettings();
                    Close();
                    return;
            }

            SavePreferences();
            RefreshSettings();
        }

        private void SelectCostumeWithNote(Headwear costume, string text)
        {
            if (headwear == costume)
                return;

            headwear = costume;
            SavePreferences();
            CloseSettings();
            PlayNote(Now, text);
        }

        private void SetCornerWait(int minutes)
        {
            walk.CornerWaitMinutes = minutes;
            SavePreferences();
            RefreshSettings();
        }

        private void RefreshSettings()
        {
            settings.UpdateOptions(umbrella, autoWalk, TopMost, placardLanguage, headwear,
                                   walk.CornerWaitMinutes, hideInFullscreen);
        }

        private void SavePreferences()
        {
            if (preferences.Language == placardLanguage && preferences.Look == headwear &&
                preferences.Umbrella == umbrella && preferences.CornerWaitMinutes == walk.CornerWaitMinutes &&
                preferences.HideInFullscreen == hideInFullscreen)
                return;

            preferences.Language = placardLanguage;
            preferences.Look = headwear;
            preferences.Umbrella = umbrella;
            preferences.CornerWaitMinutes = walk.CornerWaitMinutes;
            preferences.HideInFullscreen = hideInFullscreen;
            preferences.Save();
        }

        private void Interact()
        {
            double now = Now;
            bool wasDozing = walk.DozingFor(now) > 0;
            walk.CancelReturnToCorner(now);
            walk.EndCornerWait();
            if (wasDozing)
            {
                walk.StopSprint();
                PlayNote(now, PlacardArt.AwakeFor(placardLanguage));
            }
            else if (!umbrella)
                ShowSign();
            else if (!autoWalk || danceNext)
                Dance();
            else
            {
                animation.Cancel();
                walk.Sprint(Now);
                danceNext = true;
            }
        }

        private void Dance()
        {
            walk.EndCornerWait();
            walk.StopSprint();
            animation.PlayDance(Now);
            danceNext = false;
        }

        private void ShowSign()
        {
            animation.PlaySign(Now, placardIndex, PlacardOnLeft(), placardLanguage);
            placardIndex = (placardIndex + 1) % PlacardArt.CountFor(placardLanguage);
        }

        private void ShowGreeting()
        {
            if (pointerDown || (settingsOpen && settings.IsEditingCornerWait))
                return;

            CloseSettings();
            double now = Now;
            walk.CancelReturnToCorner(now);
            walk.EndCornerWait();
            walk.StopSprint();
            if (rain != null && rain.Visible)
                rain.SuspendRain();

            PlayNote(now, PlacardArt.GreetingFor(DateTime.Now, placardLanguage));
        }

        private void PlayNote(double now, string text)
        {
            animation.PlaySign(now, 0, PlacardOnLeft(), placardLanguage, text);
            SetTickInterval(ActiveTick);
        }

        private bool PlacardOnLeft()
        {
            Rectangle work = Screen.FromPoint(PetCenter).WorkingArea;
            return PetCenter.X + (int)(PlacardReach * scale) > work.Right;
        }

        private void SelectLanguage(PlacardLanguage language)
        {
            if (language == placardLanguage)
                return;
            placardLanguage = language;
            placardIndex = 0;
        }

        private void Render(double now)
        {
            Pose pose = animation.Sample(now, dragging, settingsOpen ? 0 : walk.Facing, walk.StepPhase,
                                         walk.IsSprinting(now), walk.Stride);
            pose.Umbrella = umbrella && !settingsOpen && pose.PlacardText == null;
            pose.Headwear = headwear;
            float heading = settingsOpen || pointerDown || animation.IsPlaying(now) ? 0 : walk.TravelAngle;
            animation.AnimateKatsuraTurn(ref pose, now, heading);
            if (!pointerDown && !settingsOpen && !animation.IsPlaying(now))
                PetAnimation.Doze(ref pose, walk.DozingFor(now));
            animation.AnimateHeadwear(ref pose, now);
            if (settingsOpen)
            {
                float time = (float)Math.Min(1, (now - settingsRaisedAt) / 0.23);
                pose.Settings = true;
                pose.Placard = time * time * (3 - 2 * time);
                pose.PlacardLeft = settingsLeft;
                if (refreshSettingsLayout)
                {
                    SetSettingsLayout();
                    pose.PlacardLeft = settingsLeft;
                    settings.Present();
                }
            }
            IntPtr window = Handle;
            if (window != renderedWindow || !pose.SameFrame(renderedPose) || refreshSettingsLayout)
            {
                PointF post = settingsOpen ? PositionSettings(pose) : PointF.Empty;
                art.Draw(surface.Canvas, surface.Size, pose, post);
                surface.Present(window);
                renderedPose = pose;
                renderedWindow = window;
                refreshSettingsLayout = false;
            }

            if (pose.Umbrella)
            {
                if (rain == null)
                    rain = new RainWindow(this, surface, art);
                rain.FollowOwner(now, pose);
            }
            else if (rain != null && rain.Visible)
            {
                rain.SuspendRain();
            }
        }

        private PointF PositionSettings(Pose pose)
        {
            int side = pose.PlacardLeft ? -1 : 1;
            ElizabethArt.PlaceModel(settingsFrame, pose);
            settingsPost[0] = new PointF(PlacardArt.GripX(side, pose.Placard), PlacardArt.GripY(pose.Placard, true));
            settingsFrame.TransformPoints(settingsPost);
            PointF grip = settingsPost[0];
            float xScale = Width / (float)ElizabethArt.Width;
            float yScale = Height / (float)ElizabethArt.Height;
            PointF joint = settings.FollowGrip(new PointF(Left + grip.X * xScale, Top + grip.Y * yScale),
                                              pose.PlacardLeft, pose.Placard);
            settingsPost[0] = new PointF((joint.X - Left) / xScale, (joint.Y - Top) / yScale);
            settingsFrame.Invert();
            settingsFrame.TransformPoints(settingsPost);
            return settingsPost[0];
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && !IsDisposed)
            {
                timer.Dispose();
                if (settings != null)
                    settings.Dispose();
                if (settingsFrame != null)
                    settingsFrame.Dispose();
                if (rain != null)
                    rain.Dispose();
                art.Dispose();
                if (surface != null)
                    surface.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
