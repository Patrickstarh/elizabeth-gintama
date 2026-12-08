using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ElizabethDesktopPet
{
    internal sealed class RainWindow : Form
    {
        private const int ClickThrough = 0x00000020;
        private readonly LayeredSurface surface;
        private readonly RainArt art;
        private long lastFrame = -1;

        internal RainWindow(Form owner, LayeredSurface surface, ElizabethArt petArt)
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = surface.Size;
            Owner = owner;
            // Each layered window retains its last submitted image. Only the scratch bitmap is shared.
            this.surface = surface;
            art = new RainArt(petArt);
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams parameters = base.CreateParams;
                parameters.ExStyle |= LayeredSurface.WindowStyles | ClickThrough;
                return parameters;
            }
        }

        internal void FollowOwner(double now, Pose pose)
        {
            if (Location != Owner.Location)
                Location = Owner.Location;
            if (TopMost != Owner.TopMost)
                TopMost = Owner.TopMost;

            long frame = (long)(now * 24);
            if (frame == lastFrame && Visible)
                return;

            art.Draw(surface.Canvas, surface.Size, now, pose, Location);
            surface.Present(Handle);
            lastFrame = frame;
            if (!Visible)
                Show();
        }

        internal void SuspendRain()
        {
            Hide();
            if (IsHandleCreated)
                DestroyHandle();
            lastFrame = -1;
            art.ResetRunoff();
        }

        protected override void OnPaintBackground(PaintEventArgs e) { }
        protected override void OnPaint(PaintEventArgs e) { }

        protected override void Dispose(bool disposing)
        {
            if (disposing && !IsDisposed)
                art.Dispose();

            base.Dispose(disposing);
        }
    }

    internal sealed class RainArt : IDisposable
    {
        private const float FallSpeed = 38;
        private const float Gravity = 1120;
        private const float Wind = -27;
        private const float RainSlant = 0.26f;
        private const double SplashTime = 0.24;
        private readonly Pen mist = new Pen(Color.FromArgb(119, 131, 174, 208), 2.1f) { EndCap = LineCap.Round };
        private readonly Pen streak = new Pen(Color.FromArgb(189, 147, 191, 225), 2.65f) { EndCap = LineCap.Round };
        private readonly Pen runoffLine = new Pen(Color.FromArgb(218, 155, 198, 234), 2.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        private readonly SolidBrush beads = new SolidBrush(Color.FromArgb(170, 151, 193, 226));
        private readonly Pen ripple = new Pen(Color.FromArgb(125, 133, 177, 214), 1f);
        private readonly GraphicsPath coatMask = new GraphicsPath();
        private readonly GraphicsPath canopy = UmbrellaArt.CreateCanopy();
        private readonly GraphicsPath canopyMask = new GraphicsPath();
        private readonly Region visibleRain = new Region();
        private readonly Matrix placement = new Matrix();
        private readonly Matrix wrist = new Matrix();
        private readonly Drop[] drops = new Drop[22];
        private readonly PointF[] runoffTips = new PointF[2];
        private readonly double[] nextRunoff = new double[2];
        private readonly Runoff[] runoff = new Runoff[20];
        private readonly StepSplash[] steps = new StepSplash[4];
        private int stepSlot;
        private int lastFoot = -1;
        private bool shaking;
        private readonly ElizabethArt petArt;
        private int runoffSlot;
        private Pose maskPose;
        private bool maskReady;

        internal RainArt(ElizabethArt petArt)
        {
            this.petArt = petArt;
            var random = new Random(31);
            for (int i = 0; i < drops.Length; i++)
            {
                float x = i < 6 ? random.Next(108, 253) : i % 2 == 0 ? random.Next(66, 99) : random.Next(301, 342);
                float limit = i < 6 ? 51 : ElizabethArt.Footline;
                drops[i] = new Drop(x, limit, (float)random.NextDouble(), random.Next(235, 350), random.Next(18, 30));
            }
        }

        internal void ResetRunoff()
        {
            Array.Clear(nextRunoff, 0, nextRunoff.Length);
            Array.Clear(runoff, 0, runoff.Length);
            Array.Clear(steps, 0, steps.Length);
            runoffSlot = 0;
            stepSlot = 0;
            lastFoot = -1;
            shaking = false;
        }

        internal void Draw(Graphics canvas, Size size, double now, Pose pose, Point desktopLocation)
        {
            canvas.ResetTransform();
            canvas.ResetClip();
            canvas.Clear(Color.Transparent);
            canvas.SmoothingMode = SmoothingMode.AntiAlias;
            canvas.PixelOffsetMode = PixelOffsetMode.Default;
            float horizontalScale = size.Width / (float)ElizabethArt.Width;
            float verticalScale = size.Height / (float)ElizabethArt.Height;
            canvas.ScaleTransform(horizontalScale, verticalScale);
            UpdateMask(pose);
            canvas.SetClip(visibleRain, CombineMode.Replace);

            for (int i = 0; i < drops.Length; i++)
            {
                Drop drop = drops[i];
                float height = drop.Limit - 13;
                float y = 13 + (float)((now * drop.Speed + drop.Phase * height) % height);
                float x = drop.X - RainSlant * (y - (13 + drop.Limit) / 2);
                float length = Math.Min(drop.Length, y - 4);
                canvas.DrawLine(i % 3 == 0 ? streak : mist, x + length * RainSlant, y - length, x, y);
            }

            for (int i = 0; i < 2; i++)
            {
                float phase = (float)((now * (1.35 + i * 0.13) + i * 0.29) % 1);
                float x = i == 0 ? 78 : 319;
                float y = ElizabethArt.Footline + (i % 2 == 0 ? 0 : 5);
                DrawRipple(canvas, x, y, phase, 110);
            }

            var desktop = new PointF(desktopLocation.X / horizontalScale, desktopLocation.Y / verticalScale);
            DrawRunoff(canvas, now, desktop, pose.UmbrellaShake > 0);
            DrawFootSplashes(canvas, now, desktop, pose);
            canvas.ResetClip();
            canvas.Flush(FlushIntention.Sync);
        }

        private void UpdateMask(Pose pose)
        {
            if (maskReady && SameSilhouette(pose, maskPose))
                return;

            visibleRain.MakeInfinite();
            CoatOutline.Trace(coatMask, pose, 1, 5 * pose.Turn);
            ElizabethArt.PlaceModel(placement, pose);
            coatMask.Transform(placement);
            visibleRain.Exclude(coatMask);
            if (CoatOutline.ProjectWings(pose))
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    coatMask.Reset();
                    CoatOutline.TraceWing(coatMask, pose, side, true);
                    coatMask.Transform(placement);
                    visibleRain.Exclude(coatMask);
                }
            }
            if (pose.Headwear != Headwear.None)
                petArt.Hats.ExcludeFromRain(visibleRain, placement, pose);

            canopyMask.Reset();
            canopyMask.AddPath(canopy, false);
            UmbrellaArt.PlaceWrist(wrist, pose);
            placement.Multiply(wrist);
            UmbrellaArt.PlaceCanopy(placement, HeadwearArt.UmbrellaClearance(pose.Headwear, pose.Sway),
                                  pose.Headwear != Headwear.None);
            canopyMask.Transform(placement);
            visibleRain.Exclude(canopyMask);
            UmbrellaArt.GetRunoffTips(placement, runoffTips);
            maskPose = pose;
            maskReady = true;
        }

        private static bool SameSilhouette(Pose pose, Pose previous)
        {
            // Blinks and foot poses do not change the coat or umbrella that intercept the rain.
            return pose.Turn == previous.Turn && pose.BodyTurn == previous.BodyTurn && pose.Lift == previous.Lift &&
                   pose.Tilt == previous.Tilt && pose.Squash == previous.Squash && pose.Sway == previous.Sway &&
                   pose.Pickup == previous.Pickup && pose.WalkDirection == previous.WalkDirection &&
                   pose.Stride == previous.Stride && pose.StepPhase == previous.StepPhase && pose.Running == previous.Running &&
                   pose.Umbrella == previous.Umbrella && pose.UmbrellaShake == previous.UmbrellaShake && pose.Settings == previous.Settings && pose.Placard == previous.Placard &&
                   pose.Headwear == previous.Headwear && pose.KatsuraYaw == previous.KatsuraYaw && pose.KatsuraTailLag == previous.KatsuraTailLag &&
                   pose.HeadwearSwing == previous.HeadwearSwing &&
                   pose.HeadwearBounce == previous.HeadwearBounce;
        }

        private void DrawRunoff(Graphics canvas, double now, PointF desktop, bool isShaking)
        {
            if (isShaking && !shaking)
            {
                for (int edge = 0; edge < runoffTips.Length; edge++)
                {
                    PointF tip = runoffTips[edge];
                    float direction = tip.X < (runoffTips[0].X + runoffTips[1].X) / 2 ? -1 : 1;
                    for (int bead = 0; bead < 4; bead++)
                        ReleaseDrop(now, desktop, tip, direction * (63 + 26 * bead), -45 - 19 * bead);
                }
            }
            shaking = isShaking;

            for (int i = 0; i < runoffTips.Length; i++)
            {
                PointF tip = runoffTips[i];
                canvas.FillEllipse(beads, tip.X - 1.25f, tip.Y - 0.4f, 2.5f, 3.4f);
                if (now < nextRunoff[i])
                    continue;

                ReleaseDrop(now, desktop, tip, Wind, FallSpeed);
                nextRunoff[i] = now + (i == 0 ? 0.16 : 0.32);
            }

            foreach (Runoff drop in runoff)
            {
                float elapsed = (float)(now - drop.Started);
                if (drop.FallTime <= 0 || elapsed > drop.FallTime + SplashTime)
                    continue;

                float flight = Math.Min(elapsed, drop.FallTime);
                float x = drop.Origin.X - desktop.X + drop.Drift * flight;
                float distance = flight * (drop.Speed + 0.5f * Gravity * flight);
                float y = drop.Origin.Y - desktop.Y + distance;
                if (elapsed >= drop.FallTime)
                    DrawRipple(canvas, x, y, (float)((elapsed - drop.FallTime) / SplashTime), 166);
                else if (drop.Speed < 0)
                    canvas.FillEllipse(beads, x - 1.5f, y - 1.5f, 3, 3);
                else if (distance > 1)
                {
                    float length = Math.Min(distance, 4 + flight * 19);
                    canvas.DrawLine(runoffLine, x - drop.Drift / (drop.Speed + Gravity * flight) * length, y - length, x, y);
                }
            }
        }

        private void ReleaseDrop(double now, PointF desktop, PointF tip, float drift, float speed)
        {
            // Released drops stay in desktop coordinates while the pet is moving.
            float distance = Math.Max(1, ElizabethArt.Footline - tip.Y + 1);
            float fallTime = ((float)Math.Sqrt(speed * speed + 2 * Gravity * distance) - speed) / Gravity;
            runoff[runoffSlot] = new Runoff(now, new PointF(desktop.X + tip.X, desktop.Y + tip.Y), fallTime, drift, speed);
            runoffSlot = (runoffSlot + 1) % runoff.Length;
        }

        private void DrawFootSplashes(Graphics canvas, double now, PointF desktop, Pose pose)
        {
            int foot = pose.WalkDirection == 0 ? -1 : (int)(pose.StepPhase * 2);
            if (foot >= 0 && foot != lastFoot)
            {
                float x = ElizabethArt.Width / 2 + 21 * (foot == 0 ? -1 : 1) + 4 * pose.WalkDirection;
                steps[stepSlot] = new StepSplash(now, desktop.X + x, desktop.Y + ElizabethArt.Footline + 3);
                stepSlot = (stepSlot + 1) % steps.Length;
            }
            lastFoot = foot;

            foreach (StepSplash step in steps)
            {
                float phase = (float)((now - step.Started) / 0.32);
                if (step.Started == 0 || phase >= 1)
                    continue;

                float x = step.X - desktop.X;
                float y = step.Y - desktop.Y;
                DrawRipple(canvas, x, y, phase, 189);
                float height = 32 * phase * (1 - phase);
                float spread = 4 + 10 * phase;
                canvas.FillEllipse(beads, x - spread, y - height - 2, 2.4f, 2.8f);
                canvas.FillEllipse(beads, x + spread, y - height, 2.4f, 2.8f);
            }
        }

        private void DrawRipple(Graphics canvas, float x, float y, float phase, int opacity)
        {
            phase = Math.Max(0, Math.Min(1, phase));
            float width = 4 + 17 * phase;
            ripple.Color = Color.FromArgb((int)(opacity * (1 - phase)), 137, 178, 213);
            canvas.DrawEllipse(ripple, x - width / 2, y, width, 1.6f + 2.6f * phase);
        }

        public void Dispose()
        {
            wrist.Dispose();
            placement.Dispose();
            visibleRain.Dispose();
            canopyMask.Dispose();
            canopy.Dispose();
            coatMask.Dispose();
            ripple.Dispose();
            beads.Dispose();
            runoffLine.Dispose();
            streak.Dispose();
            mist.Dispose();
        }

        private struct Runoff
        {
            internal readonly double Started;
            internal readonly PointF Origin;
            internal readonly float FallTime;
            internal readonly float Drift;
            internal readonly float Speed;

            internal Runoff(double started, PointF origin, float fallTime, float drift, float speed)
            {
                Started = started;
                Origin = origin;
                FallTime = fallTime;
                Drift = drift;
                Speed = speed;
            }
        }

        private struct StepSplash
        {
            internal readonly double Started;
            internal readonly float X;
            internal readonly float Y;

            internal StepSplash(double started, float x, float y)
            {
                Started = started;
                X = x;
                Y = y;
            }
        }

        private struct Drop
        {
            internal readonly float X;
            internal readonly float Limit;
            internal readonly float Phase;
            internal readonly float Speed;
            internal readonly float Length;

            internal Drop(float x, float limit, float phase, float speed, float length)
            {
                X = x;
                Limit = limit;
                Phase = phase;
                Speed = speed;
                Length = length;
            }
        }
    }
}
