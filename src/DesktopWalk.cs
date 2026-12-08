using System;
using System.Drawing;

namespace ElizabethDesktopPet
{
    internal sealed class DesktopWalk
    {
        private readonly Random random = new Random();
        private Point start;
        private Point target;
        private float distance;
        private float progress;
        private double previousTick;
        private double nextWalk = 1.15;
        private double moveAfter;
        private double sprintUntil;
        private double? cornerArrivedAt;
        private int direction = -1;
        private bool walking;

        internal int Facing { get { return walking ? direction : 0; } }
        internal float TravelAngle
        {
            get { return walking ? (float)Math.Atan2(target.X - start.X, target.Y - start.Y) : 0; }
        }
        internal float StepPhase { get; private set; }
        internal float Stride
        {
            get { return walking ? Math.Min(1, Math.Min(progress, distance - progress) / Math.Max(1, 0.08f * distance)) : 0; }
        }

        internal bool IsReturningToCorner { get; private set; }
        internal int CornerWaitMinutes = 1;

        internal bool IsSprinting(double now) { return IsReturningToCorner || now < sprintUntil; }
        internal bool WalkWithin(double now, double lead)
        {
            return !IsWaitingAtCorner(now + lead) && (walking || nextWalk - now <= lead);
        }
        internal void StopSprint() { sprintUntil = 0; }
        internal void EndCornerWait() { cornerArrivedAt = null; }

        internal double DozingFor(double now)
        {
            return IsWaitingAtCorner(now) ? Math.Max(0, now - cornerArrivedAt.Value - 8) : 0;
        }

        private bool IsWaitingAtCorner(double now)
        {
            return cornerArrivedAt.HasValue &&
                   (CornerWaitMinutes == 0 || now - cornerArrivedAt.Value < CornerWaitMinutes * 60.0);
        }

        internal void Sprint(double now)
        {
            sprintUntil = now + 1.85;
            nextWalk = now;
        }

        internal void ReturnToCorner(double now, Point position, Point destination)
        {
            StopSprint();
            nextWalk = now;
            moveAfter = now + 0.08;
            StepPhase = 0;
            StartRoute(position, destination);
            IsReturningToCorner = walking;
            cornerArrivedAt = walking ? (double?)null : now;
        }

        internal void CancelReturnToCorner(double now)
        {
            if (IsReturningToCorner)
                Pause(now, 0.8);
        }

        internal Point Advance(double now, Point position, Rectangle allowed, float scale, bool enabled)
        {
            double delta = Math.Min(0.075, now - previousTick);
            previousTick = now;
            if (IsWaitingAtCorner(now))
                return position;

            EndCornerWait();
            if (!enabled)
            {
                Pause(now, 0.8);
                return position;
            }

            if (walking && !allowed.Contains(target))
                Pause(now, 0);

            if (now < nextWalk)
                return position;

            bool sprinting = IsSprinting(now);
            if (!walking)
            {
                if (!PickDestination(position, allowed, scale))
                {
                    Pause(now, 1);
                    return position;
                }

                moveAfter = now + (sprinting ? 0.08 : 0.14);
            }
            if (now < moveAfter)
                return position;

            float pace = IsReturningToCorner ? 240 : sprinting ? 151 : 67;
            float speed = pace * (0.62f + 0.38f * Stride);
            float advance = Math.Min(distance - progress, (float)delta * speed * scale);
            progress += advance;
            StepPhase = (StepPhase + advance / (scale * (sprinting ? 43 : 35))) % 1;
            if (progress >= distance)
            {
                if (IsReturningToCorner)
                    cornerArrivedAt = now;

                Pause(now, sprinting ? 0.08 : 0.55 + random.NextDouble() * 1.1);
                return target;
            }

            float fraction = progress / distance;
            return new Point((int)Math.Round(start.X + (target.X - start.X) * fraction),
                             (int)Math.Round(start.Y + (target.Y - start.Y) * fraction));
        }

        private bool PickDestination(Point position, Rectangle area, float scale)
        {
            if (area.Width < 2 || area.Height < 2)
                return false;

            if (random.Next(3) == 0)
                direction = -direction;

            int left = position.X - area.Left;
            int right = area.Right - 1 - position.X;
            if ((direction < 0 ? left : right) < 45 * scale)
                direction = left >= right ? -1 : 1;

            int x = position.X + direction * (int)(random.Next(115, 246) * scale);
            int y = position.Y + (int)(random.Next(-80, 81) * scale);
            var destination = new Point(Math.Max(area.Left, Math.Min(x, area.Right - 1)),
                                        Math.Max(area.Top, Math.Min(y, area.Bottom - 1)));
            StartRoute(position, destination);
            return walking;
        }

        private void StartRoute(Point position, Point destination)
        {
            start = position;
            target = destination;
            float dx = target.X - start.X;
            float dy = target.Y - start.Y;
            if (dx != 0)
                direction = Math.Sign(dx);
            distance = (float)Math.Sqrt(dx * dx + dy * dy);
            progress = 0;
            walking = distance > 0;
        }

        private void Pause(double now, double duration)
        {
            walking = false;
            IsReturningToCorner = false;
            StepPhase = 0;
            nextWalk = now + duration;
        }
    }
}
