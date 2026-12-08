using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace ElizabethDesktopPet
{
    internal sealed class KatsuraHair : IDisposable
    {
        // Set to true to restore the Katsura costume and its placard.
        internal static readonly bool Enabled = false;

        private const double HalfTurn = Math.PI;
        private const double QuarterTurn = Math.PI / 2;
        private const float BrimHeight = 38;
        private const float CrownRadius = 100;
        private const int TeethAroundHead = 24;
        private static readonly float[] FringeTips = { 66, 45, 52, 40, 50, 58, 43, 51, 46, 64 };

        private static readonly double[] FringePartings = { -1.16, -0.91, -0.72, -0.51, -0.34, -0.09, 0.19, 0.34, 0.57, 0.81, 1.16 };
        private static readonly float[] FringeRoots = { 31, 33, 28, 26, 31, 24, 30, 27, 26, 32, 31 };
        private static readonly double[] FringeLean = { 0.24, 0.69, 0.85, 0.80, 0.88, 0.92, 0.77, 0.67, 0.93, 0.73 };

        private readonly GraphicsPath cap = new GraphicsPath();
        private readonly GraphicsPath frontLimit = new GraphicsPath();
        private readonly GraphicsPath capEdge = new GraphicsPath();
        private readonly GraphicsPath highlight = new GraphicsPath();
        private readonly GraphicsPath returningHighlight = new GraphicsPath();
        private readonly GraphicsPath bangs = new GraphicsPath();
        private readonly GraphicsPath bangsEdge = new GraphicsPath();
        private readonly GraphicsPath locks = new GraphicsPath();
        private readonly GraphicsPath curtain = new GraphicsPath();
        private readonly GraphicsPath curtainEdge = new GraphicsPath();
        private readonly GraphicsPath panelEdge = new GraphicsPath();
        private readonly GraphicsPath rainMask = new GraphicsPath();
        private readonly GraphicsPath sleeveOpenings = new GraphicsPath();
        private readonly Region sheenMask = new Region();
        private readonly Region visibleSleeves = new Region();
        private readonly GraphicsPath tipShade = CreateShade(197, 212, 194);
        private readonly Pen ink = new Pen(Color.FromArgb(18, 16, 20), 2.95f) { LineJoin = LineJoin.Round };
        private readonly SolidBrush topColor = new SolidBrush(Color.FromArgb(49, 46, 51));
        private readonly SolidBrush curtainColor = new SolidBrush(Color.FromArgb(49, 46, 51));
        private readonly SolidBrush tipColor = new SolidBrush(Color.FromArgb(27, 25, 30));
        private readonly SolidBrush highlightColor = new SolidBrush(Color.FromArgb(112, 109, 117));

        private float preparedYaw = float.NaN;
        private float preparedSwing;
        private float preparedBounce;
        private float center;
        private float tailSwing;
        private float tailBounce;
        private float tailLag;
        private float sideDepth;
        private float backDepth;
        private float horizontalTurn;
        private double opening;
        private double yaw;
        private double visibleFrom;
        private double visibleTo;

        internal void DrawCurtain(Graphics canvas, Pose pose, GraphicsPath sleeves)
        {
            Prepare(pose);
            if (curtain.PointCount == 0)
                return;

            GraphicsState layer = canvas.Save();
            if (sleeves != null && sleeves.PointCount > 0)
                ClipSleeves(canvas, sleeves);
            canvas.FillPath(curtainColor, curtain);
            GraphicsState inside = canvas.Save();
            canvas.SetClip(curtain, CombineMode.Intersect);
            canvas.FillPath(tipColor, tipShade);
            canvas.Restore(inside);
            canvas.SetClip(cap, CombineMode.Exclude);
            if (locks.PointCount > 0)
                canvas.SetClip(locks, CombineMode.Exclude);
            canvas.DrawPath(ink, curtainEdge);
            canvas.Restore(layer);
        }

        internal void ClipBehindCurtain(Graphics canvas)
        {
            if (curtain.PointCount > 0)
                canvas.SetClip(curtain, CombineMode.Exclude);
        }

        private void ClipSleeves(Graphics canvas, GraphicsPath sleeves)
        {
            if (backDepth == 0)
            {
                canvas.SetClip(sleeves, CombineMode.Exclude);
                return;
            }

            RectangleF arms = sleeves.GetBounds();
            float radius = 142 - 131 * backDepth;
            float y = arms.Bottom - 9;
            sleeveOpenings.Reset();
            sleeveOpenings.AddEllipse(arms.Left + 4 - radius, y - radius, 2 * radius, 2 * radius);
            sleeveOpenings.AddEllipse(arms.Right - 4 - radius, y - radius, 2 * radius, 2 * radius);
            sleeveOpenings.FillMode = FillMode.Winding;
            visibleSleeves.MakeEmpty();
            visibleSleeves.Union(sleeves);
            visibleSleeves.Intersect(sleeveOpenings);
            canvas.ExcludeClip(visibleSleeves);
        }

        internal void DrawFront(Graphics canvas, Pose pose)
        {
            Prepare(pose);
            GraphicsState front = canvas.Save();
            canvas.SetClip(frontLimit, CombineMode.Intersect);
            if (locks.PointCount > 0)
            {
                canvas.FillPath(topColor, locks);
                GraphicsState edge = canvas.Save();
                canvas.SetClip(curtain, CombineMode.Exclude);
                canvas.DrawPath(ink, locks);
                canvas.Restore(edge);
            }
            if (bangs.PointCount > 0)
            {
                canvas.FillPath(topColor, bangs);
                canvas.SetClip(curtain, CombineMode.Exclude);
                if (locks.PointCount > 0)
                    canvas.SetClip(locks, CombineMode.Exclude);
                canvas.DrawPath(ink, bangsEdge);
            }
            canvas.Restore(front);

            canvas.FillPath(topColor, cap);
            GraphicsState inCap = canvas.Save();
            sheenMask.MakeEmpty();
            sheenMask.Union(cap);
            sheenMask.Union(curtain);
            if (bangs.PointCount > 0)
                sheenMask.Union(bangs);
            if (locks.PointCount > 0)
                sheenMask.Union(locks);
            canvas.SetClip(sheenMask, CombineMode.Intersect);
            float arcVisibility = Smooth((float)((Math.Abs(yaw) - 0.18) / 1.13));
            highlightColor.Color = Color.FromArgb((int)(106 + 149 * arcVisibility), 107, 104, 113);
            canvas.FillPath(highlightColor, highlight);
            if (backDepth > 0)
            {
                highlightColor.Color = Color.FromArgb((int)(85 * backDepth * backDepth * backDepth), 107, 104, 113);
                canvas.FillPath(highlightColor, returningHighlight);
            }
            canvas.Restore(inCap);
            canvas.DrawPath(ink, capEdge);

        }

        internal void ExcludeFromRain(Region rain, Matrix model, Pose pose)
        {
            Prepare(pose);
            rainMask.Reset();
            rainMask.FillMode = FillMode.Winding;
            AddMask(cap);
            AddMask(curtain);
            AddMask(locks);
            AddMask(bangs);
            rainMask.Transform(model);
            rain.Exclude(rainMask);
        }

        private void AddMask(GraphicsPath part)
        {
            if (part.PointCount > 0)
                rainMask.AddPath(part, false);
        }

        private void Prepare(Pose pose)
        {
            if (preparedYaw == pose.KatsuraYaw && tailLag == pose.KatsuraTailLag && preparedSwing == pose.HeadwearSwing && preparedBounce == pose.HeadwearBounce)
                return;

            preparedYaw = pose.KatsuraYaw;
            preparedSwing = pose.HeadwearSwing;
            preparedBounce = pose.HeadwearBounce;
            tailLag = pose.KatsuraTailLag;
            yaw = pose.KatsuraYaw;
            horizontalTurn = (float)Math.Sin(yaw);
            sideDepth = Smooth((float)(Math.Abs(yaw) / QuarterTurn));
            backDepth = Smooth((float)((Math.Abs(yaw) - 1.64) / (HalfTurn - 1.64)));
            center = 155 - 8 * horizontalTurn;
            opening = 0.94 + 0.13 * sideDepth;
            tailSwing = 5 * pose.HeadwearSwing;
            tailBounce = 2 * pose.HeadwearBounce;
            visibleFrom = -QuarterTurn - yaw;
            visibleTo = QuarterTurn - yaw;
            BuildCap();

            curtain.Reset();
            curtainEdge.Reset();
            double panelStart = opening + 0.04;
            for (int turnAround = -1; turnAround <= 0; turnAround++)
            {
                double offset = 2 * HalfTurn * turnAround;
                double from = Math.Max(visibleFrom, panelStart + offset);
                double to = Math.Min(visibleTo, 2 * HalfTurn - panelStart + offset);
                if (to - from > 0.002)
                    BuildCurtainPanel(from, to);
            }

            locks.Reset();
            // A temple lock turns edge-on in profile. The visibility interval
            // clips its far-side counterpart as the cheek turns away.
            double lockWidth = 0.39 + 0.08 * sideDepth;
            BuildLock(-opening - lockWidth, -opening);
            BuildLock(opening, opening + lockWidth);
            BuildBangs();
        }

        private void BuildCap()
        {
            PointF left = ShellPoint(visibleFrom, BrimHeight);
            PointF right = ShellPoint(visibleTo, BrimHeight);
            float summit = center - 8 * horizontalTurn;
            var top = new PointF(summit, -35);
            capEdge.Reset();
            // Match the curtain tangents at both ends of the dome.
            capEdge.AddBezier(left, AlongCurtain(visibleFrom, BrimHeight, -36),
                              new PointF(summit - 63, top.Y), top);
            capEdge.AddBezier(top, new PointF(summit + 63, top.Y),
                              AlongCurtain(visibleTo, BrimHeight, -36), right);

            frontLimit.Reset();
            frontLimit.AddPath(capEdge, false);
            frontLimit.AddLine(right.X, right.Y, 330, 100);
            frontLimit.AddLine(330, 100, 330, 270);
            frontLimit.AddLine(330, 270, -20, 270);
            frontLimit.AddLine(-20, 270, -20, 100);
            frontLimit.CloseFigure();

            cap.Reset();
            cap.AddPath(capEdge, false);
            cap.AddBezier(right, new PointF(center + 67, 34 + 8 * backDepth), new PointF(center - 67, 34 + 8 * backDepth), left);
            cap.CloseFigure();

            float depth = Math.Abs(horizontalTurn);
            float thickness = 5 + 7 * sideDepth;
            float leftX = left.X + 8 + 17 * backDepth - 10 * Math.Max(0, horizontalTurn);
            float rightX = right.X - 9 - 17 * backDepth + 10 * Math.Max(0, -horizontalTurn);
            float rearView = Smooth((float)((Math.Abs(yaw) - QuarterTurn) / 0.9));
            float slope = 35 * horizontalTurn * (1 - 0.86f * rearView);
            float leftY = -6 + 15 * depth + slope;
            float rightY = -6 + 15 * depth - slope;
            var start = new PointF(leftX, leftY);
            var end = new PointF(rightX, rightY);
            var endLow = new PointF(rightX - 2, rightY + thickness * 0.17f);
            var startLow = new PointF(leftX + 2, leftY + thickness * 0.17f);
            float bend = 14 + 19 * depth + 46 * rearView;

            highlight.Reset();
            highlight.AddBezier(start, new PointF(center - 55, bend + 10 * horizontalTurn),
                                new PointF(center + 55, bend - 10 * horizontalTurn), end);
            highlight.AddLine(end, endLow);
            highlight.AddBezier(endLow, new PointF(center + 64, bend + thickness - 10 * horizontalTurn),
                                new PointF(center - 64, bend + thickness + 10 * horizontalTurn), startLow);
            highlight.CloseFigure();

            returningHighlight.Reset();
            if (backDepth > 0)
            {
                returningHighlight.AddBezier(startLow, new PointF(leftX + 4, -32),
                                              new PointF(rightX - 4, -32), endLow);
                returningHighlight.AddLine(endLow, end);
                returningHighlight.AddBezier(end, new PointF(rightX - 3, -39),
                                              new PointF(leftX + 3, -39), start);
                returningHighlight.CloseFigure();
            }
        }

        private void BuildCurtainPanel(double from, double to)
        {
            curtain.StartFigure();
            PointF firstTop = CurtainPoint(from, BrimHeight);
            PointF lastTop = CurtainPoint(to, BrimHeight);
            curtain.AddBezier(firstTop, Reposition(firstTop, (lastTop.X - firstTop.X) * 0.33f, -26),
                              Reposition(lastTop, (firstTop.X - lastTop.X) * 0.33f, -26), lastTop);
            panelEdge.Reset();
            AppendCurtainSide(to, BrimHeight, HemHeight(to));
            // Partition in head-local longitude. At the silhouette even a
            // partially visible lock ends on the same curve as its neighbour.
            double spacing = 2 * Math.PI / TeethAroundHead;
            int first = (int)Math.Floor(from / spacing);
            int last = (int)Math.Floor(to / spacing);
            for (int k = last; k >= first; --k)
            {
                double baseAngle = k * spacing;
                double cusp = baseAngle + TipFraction(k) * spacing;
                TraceHemInterval(Math.Max(from, cusp), Math.Min(to, baseAngle + spacing));
                TraceHemInterval(Math.Max(from, baseAngle), Math.Min(to, cusp));
            }
            AppendCurtainSide(from, HemHeight(from), BrimHeight);
            curtain.AddPath(panelEdge, true);
            curtain.CloseFigure();
            curtainEdge.AddPath(panelEdge, false);
        }

        private static int LockIndex(int index)
        {
            return (index % TeethAroundHead + TeethAroundHead) % TeethAroundHead;
        }

        private static double TipFraction(int k)
        {
            return 0.56 + 0.11 * Math.Sin(2.7 * LockIndex(k));
        }

        private static float PartingHeight(int k)
        {
            return 167 + 9 * (float)Math.Cos(2.45 * LockIndex(k));
        }

        private static float Cubic(float a, float b, float c, float d, float t)
        {
            float r = 1 - t;
            return r * r * (r * a + 3 * t * b) + t * t * (3 * r * c + t * d);
        }

        private static float HemHeight(double angle)
        {
            double slot = angle * TeethAroundHead / (2 * Math.PI);
            int k = (int)Math.Floor(slot);
            double t = slot - k;
            double split = TipFraction(k);
            float tip = 198 + 7 * (float)Math.Sin(1.8 * LockIndex(k));
            float root = PartingHeight(k);
            float next = PartingHeight(k + 1);
            return t < split ? Cubic(root, root + 10, tip - 8, tip, (float)(t / split)) :
                Cubic(tip, tip - 10, next + 10, next, (float)((t - split) / (1 - split)));
        }

        private PointF HemPoint(double angle)
        {
            double spacing = 2 * Math.PI / TeethAroundHead;
            double slot = angle / spacing;
            int k = (int)Math.Floor(slot);
            double u = slot - k;
            double split = TipFraction(k);
            // A full outer curve and a concave return meet at a single sharp end.
            // Both controls and tips belong to the same lock all the way round.
            float curl = u < split ? Cubic(0, 0.05f, 0.46f, 1.03f, (float)(u / split)) :
                Cubic(1.03f, 0.79f, 0.92f, 1, (float)((u - split) / (1 - split)));
            float atBorder = Smooth((float)(Math.Min(angle - visibleFrom, visibleTo - angle) / spacing));
            float atPart = Smooth((float)((Math.Acos(Math.Cos(angle)) - opening - 0.04) / spacing));
            double longitude = angle + (curl - u) * spacing * atBorder * atPart;
            return CurtainPoint(longitude, HemHeight(angle));
        }

        private void TraceHemInterval(double low, double high)
        {
            if (high <= low + 0.00001)
                return;
            PointF start = HemPoint(high);
            PointF end = HemPoint(low);
            double delta = (high - low) * 0.01;
            PointF after = HemPoint(high - delta);
            PointF before = HemPoint(low + delta);
            panelEdge.AddBezier(start, Reposition(start, (after.X - start.X) / 0.03f, (after.Y - start.Y) / 0.03f),
                                Reposition(end, (before.X - end.X) / 0.03f, (before.Y - end.Y) / 0.03f), end);
        }

        private void AppendCurtainSide(double heading, float start, float end)
        {
            float middle = (start + end) * 0.5f;
            AppendShellCurve(heading, start, middle);
            AppendShellCurve(heading, middle, end);
        }

        private void AppendShellCurve(double heading, float start, float end)
        {
            float handle = (end - start) / 3;
            panelEdge.AddBezier(CurtainPoint(heading, start), AlongCurtain(heading, start, handle),
                                AlongCurtain(heading, end, -handle), CurtainPoint(heading, end));
        }

        // Below the temple the rear curtain sweeps away from the front
        // lock, opening the triangular sliver of white seen in profile.
        private PointF CurtainPoint(double heading, float y)
        {
            float depth = (0.67f * Smooth((y - 53) / 113) - 0.14f * Smooth((y - 32) / 48))
                          * sideDepth;
            double facing = Math.Cos(heading + yaw);
            double distance = (Math.Acos(Math.Cos(heading)) - opening - 0.04) / 0.62;
            double setback = Math.Exp(-distance * distance) * depth * Math.Abs(facing) * (1 + 0.8 * backDepth) * Math.Sin(heading);
            return ShellPoint(heading + setback, y);
        }

        private PointF AlongCurtain(double heading, float y, float distance)
        {
            PointF at = CurtainPoint(heading, y);
            PointF ahead = CurtainPoint(heading, y + 0.5f);
            return Reposition(at, 2 * distance * (ahead.X - at.X), 2 * distance * (ahead.Y - at.Y));
        }

        private PointF ShellPoint(double heading, float y)
        {
            float fall = Math.Max(0, Math.Min(1, (y - BrimHeight) / 172));
            float fullness = (float)Math.Sin(Math.PI * fall);
            float radius = CrownRadius + (10 - 7 * sideDepth + 19 * backDepth) * fullness +
                           6 * backDepth * fall - (4 - 8 * backDepth) * fall * fall;
            float midpoint = center - horizontalTurn * (8 * fall + 4 * fullness) + tailSwing * fall;
            // The forward edge of the back panel slopes away from the cheek.
            double sweep = Math.Sin(heading) * sideDepth * fall * 0.09;
            float x = midpoint + radius * (float)Math.Sin(heading + yaw + sweep + tailLag * fall * fall * Math.Cos(heading + yaw) * Math.Cos(heading + yaw));
            return new PointF(x, y + tailBounce * fall);
        }

        private void BuildLock(double from, double to)
        {
            bool left = to < 0;
            double fullSpan = to - from;
            from = Math.Max(from, visibleFrom);
            to = Math.Min(to, visibleTo);
            if (to - from < 0.013)
                return;

            PointF start = ShellPoint(from, 26);
            PointF end = ShellPoint(to, 26);
            float width = end.X - start.X;
            if (width < 0.5f)
                return;

            double middle = (from + to) * 0.5;
            double innerAngle = left ? to : from;
            double outerAngle = left ? from : to;
            double tipAngle = innerAngle + (left ? 1 : -1) * 0.11;
            tipAngle = Math.Max(visibleFrom, Math.Min(visibleTo, tipAngle));
            float length = left ? 181 : 189;
            PointF tip = ShellPoint(tipAngle, length);
            PointF inside = left ? end : start;
            PointF outside = left ? start : end;
            float profile = (float)Math.Abs(horizontalTurn) * sideDepth * Smooth((2.70f - (float)Math.Abs(yaw)) / 1.13f);
            float direction = (left ? 1 : -1) * profile * Smooth((float)((to - from) / fullSpan));
            // In profile the strand runs forward down the cheek. Its back
            // edge leaves the curtain at cheek height and tapers below the arm.
            tip.X += direction * 53;
            locks.StartFigure();
            locks.AddLine(outside, inside);
            locks.AddBezier(inside, Reposition(ShellPoint(innerAngle, 63), 14 * direction, 0),
                            Reposition(ShellPoint(innerAngle, 150), 49 * direction, 0), tip);
            locks.AddBezier(tip, Reposition(ShellPoint(middle, length - 32), 45 * direction, 0),
                            Reposition(ShellPoint(outerAngle, 94), 32 * direction, 0), outside);
            locks.CloseFigure();
        }

        private static float Smooth(float value)
        {
            value = Math.Max(0, Math.Min(1, value));
            return value * value * (3 - 2 * value);
        }

        private void BuildBangs()
        {
            bangs.Reset();
            bangsEdge.Reset();
            // Unequal partings follow the forehead around the temples.
            for (int i = 0; i < FringeTips.Length; i++)
            {
                double left = FringePartings[i];
                double right = FringePartings[i + 1];
                double from = Math.Max(left, visibleFrom);
                double to = Math.Min(right, visibleTo);
                if (to - from < 0.003)
                    continue;

                float x1 = ShellPoint(from, 26).X;
                float x2 = ShellPoint(to, 26).X;
                float span = x2 - x1;
                double point = Math.Max(from, Math.Min(to, left + (right - left) * FringeLean[i]));
                var tip = new PointF(ShellPoint(point, 26).X, FringeTips[i]);
                var a = new PointF(x1, FringeRoots[i]);
                var b = new PointF(x2, FringeRoots[i + 1]);
                bangsEdge.StartFigure();
                bangsEdge.AddBezier(a, Reposition(a, span * 0.16f, 10),
                    Reposition(tip, -span * 0.23f, -5), tip);
                bangsEdge.AddBezier(tip, Reposition(tip, span * 0.04f, -6),
                    Reposition(b, -span * 0.06f, 8), b);
                // Close each tuft inside the cap, keeping the joins free of ink.
                bangs.StartFigure();
                bangs.AddBezier(a, Reposition(a, span * 0.16f, 10),
                    Reposition(tip, -span * 0.23f, -5), tip);
                bangs.AddBezier(tip, Reposition(tip, span * 0.04f, -6),
                    Reposition(b, -span * 0.06f, 8), b);
                bangs.AddLine(b.X, b.Y, b.X, 17);
                bangs.AddLine(b.X, 17, a.X, 17);
                bangs.CloseFigure();
            }
        }

        private static PointF Reposition(PointF point, float x, float y)
        {
            return new PointF(point.X + x, point.Y + y);
        }

        private static GraphicsPath CreateShade(float left, float middle, float right)
        {
            var path = new GraphicsPath();
            path.AddBezier(13, left, 88, middle + 5, 216, middle + 11, 294, right);
            path.AddLine(294, right, 294, 263);
            path.AddLine(294, 263, 13, 263);
            path.CloseFigure();
            return path;
        }

        public void Dispose()
        {
            highlightColor.Dispose();
            tipColor.Dispose();
            curtainColor.Dispose();
            topColor.Dispose();
            ink.Dispose();
            tipShade.Dispose();
            sheenMask.Dispose();
            visibleSleeves.Dispose();
            sleeveOpenings.Dispose();
            rainMask.Dispose();
            panelEdge.Dispose();
            curtainEdge.Dispose();
            curtain.Dispose();
            locks.Dispose();
            bangsEdge.Dispose();
            bangs.Dispose();
            returningHighlight.Dispose();
            highlight.Dispose();
            frontLimit.Dispose();
            capEdge.Dispose();
            cap.Dispose();
        }
    }
}
