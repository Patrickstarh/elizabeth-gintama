using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace ElizabethDesktopPet
{
    internal sealed class KatsuraHair : IDisposable
    {
        // Controls whether the Katsura costume appears on the settings placard.
        internal static readonly bool Enabled = true;

        private const double HalfTurn = Math.PI;
        private const double QuarterTurn = Math.PI / 2;
        private const float BrimHeight = 38;
        private const float CrownRadius = 100;
        private const int TeethAroundHead = 24;
        private static readonly float[] FringeTips = { 66, 47, 51, 43, 51, 59, 45, 54, 48, 65 };

        private static readonly double[] FringePartings = { -1.16, -0.91, -0.72, -0.51, -0.34, -0.09, 0.19, 0.34, 0.57, 0.81, 1.16 };
        private static readonly float[] FringeRoots = { 32, 25, 22, 17, 24, 15, 20, 17, 23, 26, 32 };
        private static readonly double[] FringeLean = { 0.12, 0.24, 0.29, 0.76, 1.05, 1.11, 0.78, 0.25, 0.61, 0.90 };

        private readonly GraphicsPath cap = new GraphicsPath();
        private readonly GraphicsPath frontLimit = new GraphicsPath();
        private readonly GraphicsPath capEdge = new GraphicsPath();
        private readonly GraphicsPath crownShade = new GraphicsPath();
        private readonly GraphicsPath highlight = new GraphicsPath();
        private readonly GraphicsPath bangs = new GraphicsPath();
        private readonly GraphicsPath bangsEdge = new GraphicsPath();
        private readonly GraphicsPath locks = new GraphicsPath();
        private readonly GraphicsPath lining = new GraphicsPath();
        private readonly GraphicsPath curtain = new GraphicsPath();
        private readonly GraphicsPath curtainEdge = new GraphicsPath();
        private readonly GraphicsPath panelEdge = new GraphicsPath();
        private readonly GraphicsPath rainMask = new GraphicsPath();
        private readonly Region sheenMask = new Region();
        private readonly GraphicsPath tipShade = new GraphicsPath();
        private readonly Pen ink = new Pen(Color.FromArgb(18, 16, 20), 2.95f) { LineJoin = LineJoin.Round };
        private readonly SolidBrush crownColor = new SolidBrush(Color.FromArgb(34, 33, 36));
        private readonly SolidBrush topColor = new SolidBrush(Color.FromArgb(45, 43, 46));
        private readonly SolidBrush curtainColor = new SolidBrush(Color.FromArgb(45, 43, 46));
        private readonly SolidBrush tipColor = new SolidBrush(Color.FromArgb(26, 25, 28));
        private readonly SolidBrush highlightColor = new SolidBrush(Color.FromArgb(112, 109, 117));

        private float preparedTurn = float.NaN;
        private float preparedSwing;
        private float preparedBounce;
        private float center;
        private float tailSwing;
        private float tailBounce;
        private float sideDepth;
        private float horizontalTurn;
        private double opening;
        private double yaw;
        private double visibleFrom;
        private double visibleTo;

        internal void DrawBehindCoat(Graphics canvas, Pose pose)
        {
            Prepare(pose);
            if (lining.PointCount > 0)
            {
                canvas.FillPath(tipColor, lining);
                canvas.DrawPath(ink, lining);
            }
        }

        internal void DrawCurtain(Graphics canvas, Pose pose, GraphicsPath sleeves)
        {
            Prepare(pose);
            if (curtain.PointCount == 0)
                return;

            GraphicsState layer = canvas.Save();
            canvas.SetClip(frontLimit, CombineMode.Intersect);
            if (sleeves != null && sleeves.PointCount > 0)
                canvas.SetClip(sleeves, CombineMode.Exclude);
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
            GraphicsState crown = canvas.Save();
            canvas.SetClip(cap, CombineMode.Intersect);
            canvas.FillPath(crownColor, crownShade);
            canvas.Restore(crown);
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
            highlightColor.Color = Color.FromArgb((int)(192 + 63 * arcVisibility), 107, 105, 109);
            canvas.FillPath(highlightColor, highlight);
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
            AddMask(lining);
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
            if (preparedTurn == pose.Turn && preparedSwing == pose.HeadwearSwing && preparedBounce == pose.HeadwearBounce)
                return;

            preparedTurn = pose.Turn;
            preparedSwing = pose.HeadwearSwing;
            preparedBounce = pose.HeadwearBounce;
            // Follow the shared face turn; the wig just projects its own shape.
            yaw = 0.70 * pose.Turn;
            horizontalTurn = (float)Math.Sin(yaw);
            sideDepth = Smooth((float)(Math.Abs(yaw) / QuarterTurn));
            center = 155 - 8 * horizontalTurn;
            opening = 0.94 + 0.13 * sideDepth;
            tailSwing = 5 * pose.HeadwearSwing;
            tailBounce = 2 * pose.HeadwearBounce;
            visibleFrom = -QuarterTurn - yaw;
            visibleTo = QuarterTurn - yaw;
            BuildCap();
            BuildLining();

            tipShade.Reset();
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
            double lockWidth = 0.34 + 0.07 * sideDepth;
            BuildLock(-opening - lockWidth, -opening);
            BuildLock(opening, opening + lockWidth);
            BuildBangs();
        }

        private void BuildLining()
        {
            lining.Reset();
            if (preparedTurn == 0)
                return;

            // The far surface of the wig hangs behind the entire coat. The
            // shoulder and the flank determine which part of its hem is visible.
            int side = preparedTurn > 0 ? -1 : 1;
            float reveal = Smooth(Math.Abs(preparedTurn));
            double rim = side < 0 ? visibleFrom : visibleTo;
            float hidden = 38 * (1 - reveal);
            PointF shoulder = ShellPoint(rim, 96);
            PointF hem = ShellPoint(rim, 210);
            shoulder.X -= side * (hidden + 5);
            hem.X -= side * hidden;
            PointF outerTip = Reposition(hem, side * 7, 2);
            PointF innerTip = Reposition(hem, -side * 4, 12);
            lining.StartFigure();
            lining.AddBezier(shoulder, Reposition(shoulder, side * 4, 35),
                             Reposition(outerTip, side * 6, -29), outerTip);
            lining.AddLine(outerTip, Reposition(hem, side * 2, -8));
            lining.AddLine(lining.GetLastPoint(), innerTip);
            lining.AddBezier(innerTip, Reposition(innerTip, -side * 4, -4),
                             Reposition(hem, -side * 18, -8), Reposition(hem, -side * 30, -14));
            lining.AddLine(lining.GetLastPoint(), Reposition(shoulder, -side * 30, 0));
            lining.CloseFigure();
        }

        private void BuildCap()
        {
            PointF left = ShellPoint(visibleFrom, BrimHeight);
            PointF right = ShellPoint(visibleTo, BrimHeight);
            float summit = center - 5 * horizontalTurn;
            var top = new PointF(summit, -50);
            capEdge.Reset();
            // Match the curtain tangents at both ends of the dome.
            capEdge.AddBezier(left, AlongCurtain(visibleFrom, BrimHeight, -40),
                              new PointF(summit - 59, top.Y), top);
            capEdge.AddBezier(top, new PointF(summit + 59, top.Y),
                              AlongCurtain(visibleTo, BrimHeight, -40), right);

            frontLimit.Reset();
            frontLimit.AddPath(capEdge, false);
            frontLimit.AddLine(right.X, right.Y, 330, 100);
            frontLimit.AddLine(330, 100, 330, 270);
            frontLimit.AddLine(330, 270, -20, 270);
            frontLimit.AddLine(-20, 270, -20, 100);
            frontLimit.CloseFigure();

            cap.Reset();
            cap.AddPath(capEdge, false);
            cap.AddBezier(right, new PointF(center + 67, 8), new PointF(center - 67, 8), left);
            cap.CloseFigure();

            float depth = Math.Abs(horizontalTurn);
            float thickness = 10 + 4 * sideDepth;
            float leftX = left.X + 8 - 10 * Math.Max(0, horizontalTurn);
            float rightX = right.X - 9 + 10 * Math.Max(0, -horizontalTurn);
            float slope = 28 * horizontalTurn;
            float leftY = -6 + 15 * depth + slope;
            float rightY = -6 + 15 * depth - slope;
            var start = new PointF(leftX, leftY);
            var end = new PointF(rightX, rightY);
            var endLow = new PointF(rightX - 2, rightY + thickness * 0.17f);
            var startLow = new PointF(leftX + 2, leftY + thickness * 0.17f);
            float bend = 7 + 17 * depth;

            highlight.Reset();
            highlight.AddBezier(start, new PointF(center - 55, bend + 10 * horizontalTurn),
                                new PointF(center + 55, bend - 10 * horizontalTurn), end);
            crownShade.Reset();
            crownShade.AddPath(highlight, false);
            crownShade.AddLine(end.X, end.Y, right.X + 5, -60);
            crownShade.AddLine(right.X + 5, -60, left.X - 5, -60);
            crownShade.CloseFigure();
            highlight.AddLine(end, endLow);
            highlight.AddBezier(endLow, new PointF(center + 64, bend + thickness - 10 * horizontalTurn),
                                new PointF(center - 64, bend + thickness + 10 * horizontalTurn), startLow);
            highlight.CloseFigure();

        }

        private void BuildCurtainPanel(double from, double to)
        {
            curtain.StartFigure();
            PointF firstTop = CurtainPoint(from, BrimHeight);
            PointF lastTop = CurtainPoint(to, BrimHeight);
            curtain.AddBezier(firstTop, Reposition(firstTop, (lastTop.X - firstTop.X) * 0.33f, -53),
                              Reposition(lastTop, (firstTop.X - lastTop.X) * 0.33f, -53), lastTop);
            // The darker underside belongs to the same locks as the hem.
            // Anchor its uneven upper boundary to their longitudes as the head turns.
            tipShade.StartFigure();
            PointF shadeStart = CurtainPoint(to, HemHeight(to) - 28);
            tipShade.AddLine(CurtainPoint(to, 240), shadeStart);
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
                double ridge = baseAngle + spacing * 0.24;
                if (cusp < to && cusp > from)
                    tipShade.AddLine(tipShade.GetLastPoint(), CurtainPoint(cusp, HemHeight(cusp) - 21));
                if (ridge < to && ridge > from)
                    tipShade.AddLine(tipShade.GetLastPoint(), CurtainPoint(ridge, HemHeight(ridge) - 36));
                TraceHemInterval(Math.Max(from, cusp), Math.Min(to, baseAngle + spacing));
                TraceHemInterval(Math.Max(from, baseAngle), Math.Min(to, cusp));
            }
            PointF shadeEnd = CurtainPoint(from, HemHeight(from) - 28);
            tipShade.AddLine(tipShade.GetLastPoint(), shadeEnd);
            tipShade.AddLine(shadeEnd, CurtainPoint(from, 240));
            tipShade.CloseFigure();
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
            return 174 + 10 * (float)Math.Cos(2.45 * LockIndex(k));
        }

        private static float Cubic(float a, float b, float c, float d, float t)
        {
            float r = 1 - t;
            return r * r * (r * a + 3 * t * b) + t * t * (3 * r * c + t * d);
        }

        private float HemHeight(double angle)
        {
            double slot = angle * TeethAroundHead / (2 * Math.PI);
            int k = (int)Math.Floor(slot);
            double t = slot - k;
            double split = TipFraction(k);
            float tip = 207 + 9 * (float)Math.Sin(1.8 * LockIndex(k));
            float root = PartingHeight(k);
            float next = PartingHeight(k + 1);
            // The middle of the back sheet hangs below the two temple locks.
            double distance = Math.Acos(Math.Cos(angle));
            float backLength = 22 * Smooth((float)((distance - 1.4) / (Math.PI - 1.4)));
            float height = backLength + (t < split ? Cubic(root, root + 10, tip - 8, tip, (float)(t / split)) :
                Cubic(tip, tip - 10, next + 10, next, (float)((t - split) / (1 - split))));
            // The edge tucked behind the wing reads as one continuous sheet.
            float tucked = Smooth((float)(-1.6 * Math.Sin(angle) * preparedTurn))
                         * (1 - Smooth((float)((distance - 1.65) / 0.64)));
            float edge = 182 + 23 * Smooth((float)((distance - 1.02) / 0.65));
            height += (edge - height) * tucked;
            // The visible hair folds over the darker back surface at the rim.
            float rim = Smooth((float)((Math.Abs(Math.Sin(angle + yaw)) - 0.82) / 0.18))
                      * Smooth((float)(-Math.Sin(angle) * preparedTurn));
            return height - Math.Max(0, height - 199) * rim;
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
            double setback = Math.Exp(-distance * distance) * depth * Math.Abs(facing) * Math.Sin(heading);
            // In three-quarter view the near curtain falls behind the shoulder.
            // Compress its visible arc towards the outer silhouette rather than
            // cutting a second, sleeve-shaped notch through a full-width panel.
            float near = Smooth((float)(-Math.Sin(heading) * preparedTurn));
            double local = heading + yaw;
            double rim = Math.Sin(heading) < 0 ? -QuarterTurn : QuarterTurn;
            double tuck = (rim - local) * near * Smooth((y - 43) / 118) * 0.37;
            return ShellPoint(heading + setback + tuck, y);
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
            float radius = CrownRadius + (10 - 7 * sideDepth) * fullness - 4 * fall * fall;
            float midpoint = center - horizontalTurn * (8 * fall + 4 * fullness) + tailSwing * fall;
            // The forward edge of the back panel slopes away from the cheek.
            double sweep = Math.Sin(heading) * sideDepth * fall * 0.09;
            float x = midpoint + radius * (float)Math.Sin(heading + yaw + sweep);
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
            float length = left ? 183 : 189;
            PointF tip = ShellPoint(tipAngle, length);
            PointF inside = left ? end : start;
            PointF outside = left ? start : end;
            float profile = (float)Math.Abs(horizontalTurn) * sideDepth;
            float direction = (left ? 1 : -1) * profile * Smooth((float)((to - from) / fullSpan));
            // In profile the strand runs forward down the cheek. Its back
            // edge leaves the curtain at cheek height and tapers below the arm.
            float near = Smooth((left ? 1 : -1) * preparedTurn);
            float toShoulder = (left ? -1 : 1) * 38 * near;
            tip.X += direction * 45 + (left ? 3 : -3) + toShoulder;
            locks.StartFigure();
            locks.AddLine(outside, inside);
            locks.AddBezier(inside, Reposition(ShellPoint(innerAngle, 63), 14 * direction + 0.74f * toShoulder, 0),
                            Reposition(ShellPoint(innerAngle, 144), 39 * direction + toShoulder, 0), tip);
            locks.AddBezier(tip, Reposition(ShellPoint(middle, length - 32), 45 * direction + toShoulder, 0),
                            Reposition(ShellPoint(outerAngle, 94), 32 * direction + toShoulder, 0), outside);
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
            // One connected hairline leaves clean, tapered notches above the eyes.
            for (int i = 0; i < FringeTips.Length; i++)
            {
                double left = FringePartings[i];
                double right = FringePartings[i + 1];
                if (right <= visibleFrom || left >= visibleTo)
                    continue;
                double from = Math.Max(left, visibleFrom);
                double to = Math.Min(right, visibleTo);
                var a = new PointF(ShellPoint(from, 26).X, FringeRoots[i]);
                var b = new PointF(ShellPoint(to, 26).X, FringeRoots[i + 1]);
                float width = b.X - a.X;
                double lean = left + (right - left) * FringeLean[i] - 0.05 * horizontalTurn;
                lean = Math.Max(visibleFrom, Math.Min(visibleTo, lean));
                var tip = new PointF(ShellPoint(lean, 26).X, FringeTips[i]);
                bangsEdge.AddBezier(a, Reposition(a, width * 0.08f, 9),
                                    Reposition(tip, -width * 0.32f, -7), tip);
                bangsEdge.AddBezier(tip, Reposition(tip, width * 0.17f, -9),
                                    Reposition(b, -width * 0.10f, 8), b);
            }
            if (bangsEdge.PointCount == 0)
                return;
            bangs.AddPath(bangsEdge, false);
            PointF last = bangs.GetLastPoint();
            float firstX = ShellPoint(Math.Max(visibleFrom, FringePartings[0]), 26).X;
            bangs.AddLine(last, new PointF(last.X, 5));
            bangs.AddLine(last.X, 5, firstX, 5);
            bangs.CloseFigure();
        }

        private static PointF Reposition(PointF point, float x, float y)
        {
            return new PointF(point.X + x, point.Y + y);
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
            rainMask.Dispose();
            panelEdge.Dispose();
            curtainEdge.Dispose();
            curtain.Dispose();
            lining.Dispose();
            locks.Dispose();
            bangsEdge.Dispose();
            bangs.Dispose();
            crownColor.Dispose();
            crownShade.Dispose();
            highlight.Dispose();
            frontLimit.Dispose();
            capEdge.Dispose();
            cap.Dispose();
        }
    }
}
