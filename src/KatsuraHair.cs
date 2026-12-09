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
        private static readonly float[] FringeTips = { 67, 52, 43, 47, 37, 57, 44, 48, 42, 54, 66 };

        private static readonly double[] FringePartings = { -1.16, -0.91, -0.73, -0.57, -0.42, -0.29, -0.025, 0.19, 0.40, 0.61, 0.79, 1.16 };
        private static readonly float[] FringeRoots = { 34, 29, 25, 16, 23, 12, 17, 19, 16, 24, 23, 33 };
        private static readonly double[] FringeLean = { 0.08, -0.12, 0.02, 0.16, -0.04, 0.08, 0.73, 0.88, 0.96, 0.94, 0.92 };

        private readonly GraphicsPath cap = new GraphicsPath();
        private readonly GraphicsPath frontLimit = new GraphicsPath();
        private readonly GraphicsPath capEdge = new GraphicsPath();
        private readonly GraphicsPath crownShade = new GraphicsPath();
        private readonly GraphicsPath highlight = new GraphicsPath();
        private readonly GraphicsPath bangs = new GraphicsPath();
        private readonly GraphicsPath bangsEdge = new GraphicsPath();
        private readonly GraphicsPath locks = new GraphicsPath();
        private readonly GraphicsPath lockEdges = new GraphicsPath();
        private readonly GraphicsPath strandEdge = new GraphicsPath();
        private readonly GraphicsPath lockUnderside = new GraphicsPath();
        private readonly GraphicsPath lining = new GraphicsPath();
        private readonly GraphicsPath curtain = new GraphicsPath();
        private readonly GraphicsPath curtainEdge = new GraphicsPath();
        private readonly GraphicsPath panelEdge = new GraphicsPath();
        private readonly GraphicsPath rainMask = new GraphicsPath();
        private readonly Matrix lockProjection = new Matrix();
        private readonly Region sheenMask = new Region();
        private readonly GraphicsPath tipShade = new GraphicsPath();
        private readonly Pen fringeInk = new Pen(Color.FromArgb(24, 21, 26), 2.05f) { LineJoin = LineJoin.Round };
        private readonly Pen ink = new Pen(Color.FromArgb(18, 16, 20), 2.95f) { LineJoin = LineJoin.Round };
        private readonly SolidBrush crownColor = new SolidBrush(Color.FromArgb(34, 33, 36));
        private readonly SolidBrush undersideColor = new SolidBrush(Color.FromArgb(36, 33, 39));
        private readonly SolidBrush topColor = new SolidBrush(Color.FromArgb(50, 47, 51));
        private readonly SolidBrush curtainColor = new SolidBrush(Color.FromArgb(50, 47, 51));
        private readonly SolidBrush tipColor = new SolidBrush(Color.FromArgb(26, 25, 28));
        private readonly LinearGradientBrush highlightColor = new LinearGradientBrush(
            new PointF(40, 0), new PointF(270, 0), Color.FromArgb(69, 67, 72), Color.FromArgb(103, 101, 106));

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

        internal KatsuraHair()
        {
            // Light from above-left catches the broad face of the ring and falls off at its edges.
            highlightColor.SetSigmaBellShape(0.42f);
        }

        internal void DrawBehindCoat(Graphics canvas, Pose pose)
        {
            Prepare(pose);
            if (lining.PointCount > 0)
                canvas.FillPath(tipColor, lining);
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
            if (locks.PointCount > 0)
            {
                // The temple lock casts onto the rear sheet, above the sleeve cutout.
                canvas.MultiplyTransform(lockProjection);
                canvas.FillPath(tipColor, locks);
            }
            canvas.Restore(inside);
            canvas.SetClip(cap, CombineMode.Exclude);
            if (locks.PointCount > 0)
                canvas.SetClip(locks, CombineMode.Exclude);
            canvas.DrawPath(ink, curtainEdge);
            canvas.Restore(layer);

            // Where the sleeve hides the rear sheet, the front lock still has a
            // visible outline. Finish that edge against the sleeve before the fill.
            if (sleeves != null && sleeves.PointCount > 0 && locks.PointCount > 0)
            {
                GraphicsState shoulder = canvas.Save();
                canvas.SetClip(sleeves, CombineMode.Intersect);
                canvas.SetClip(curtain, CombineMode.Intersect);
                canvas.DrawPath(ink, lockEdges);
                canvas.Restore(shoulder);
            }
        }

        internal void DrawFront(Graphics canvas, Pose pose)
        {
            Prepare(pose);
            GraphicsState front = canvas.Save();
            canvas.SetClip(frontLimit, CombineMode.Intersect);
            if (locks.PointCount > 0)
            {
                canvas.FillPath(topColor, locks);
                GraphicsState strand = canvas.Save();
                canvas.SetClip(locks, CombineMode.Intersect);
                canvas.FillPath(undersideColor, lockUnderside);
                canvas.Restore(strand);
                GraphicsState edge = canvas.Save();
                canvas.SetClip(curtain, CombineMode.Exclude);
                canvas.DrawPath(ink, lockEdges);
                canvas.Restore(edge);
            }
            if (bangs.PointCount > 0)
            {
                canvas.FillPath(topColor, bangs);
                canvas.SetClip(curtain, CombineMode.Exclude);
                if (locks.PointCount > 0)
                    canvas.SetClip(locks, CombineMode.Exclude);
                canvas.DrawPath(fringeInk, bangsEdge);
            }
            canvas.Restore(front);

            canvas.FillPath(topColor, cap);
            GraphicsState inCap = canvas.Save();
            canvas.SetClip(sheenMask, CombineMode.Intersect);
            canvas.FillPath(crownColor, crownShade);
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

            // At the roots the two sheets touch. Their shadow separates gradually
            // towards the shoulder as the front lock hangs away from the curtain.
            lockProjection.Reset();
            lockProjection.Translate(0, 26);
            lockProjection.Shear((1.5f - 9 * horizontalTurn) / 105, 0);
            lockProjection.Scale(1, 1.04f);
            lockProjection.Translate(0, -26);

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
            lockEdges.Reset();
            lockUnderside.Reset();
            // A temple lock turns edge-on in profile. The visibility interval
            // clips its far-side counterpart as the cheek turns away.
            double lockWidth = 0.34 + 0.07 * sideDepth;
            BuildLock(-opening - lockWidth, -opening);
            BuildLock(opening, opening + lockWidth);
            BuildBangs();

            // The clipping region changes with the hair paths, not with each repaint.
            sheenMask.MakeEmpty();
            sheenMask.Union(cap);
            sheenMask.Union(curtain);
            if (bangs.PointCount > 0)
                sheenMask.Union(bangs);
            if (locks.PointCount > 0)
                sheenMask.Union(locks);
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
            // Only a few tips of the back hem show below the near wing.
            PointF outerTip = Reposition(hem, side * 9, 1);
            PointF middleTip = Reposition(hem, side, 13);
            PointF innerTip = Reposition(hem, -side * 10, 8);
            lining.StartFigure();
            lining.AddBezier(shoulder, Reposition(shoulder, side * 4, 35),
                             Reposition(outerTip, side * 4, -28), outerTip);
            PointF outerNotch = Reposition(hem, side * 5, -12);
            PointF innerNotch = Reposition(hem, -side * 4, -6);
            lining.AddLine(outerTip, outerNotch);
            lining.AddBezier(outerNotch, Reposition(outerNotch, -side, 8),
                             Reposition(middleTip, side * 2, -6), middleTip);
            lining.AddLine(middleTip, innerNotch);
            lining.AddLine(innerNotch, innerTip);
            lining.AddBezier(innerTip, Reposition(innerTip, -side * 4, -4),
                             Reposition(hem, -side * 18, -8), Reposition(hem, -side * 30, -14));
            lining.AddLine(lining.GetLastPoint(), Reposition(shoulder, -side * 30, 0));
            lining.CloseFigure();
        }

        private void BuildCap()
        {
            PointF left = ShellPoint(visibleFrom, BrimHeight);
            PointF right = ShellPoint(visibleTo, BrimHeight);
            float profile = horizontalTurn * horizontalTurn;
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

            // Project the visible half of a ring around the dome. Both its
            // slope and its depth come from the same rotation as the forehead.
            float radius = 93 + 2 * profile;
            float axis = center + 3 * horizontalTurn;
            float level = -7 - 2 * profile;
            float slope = -1.5f - 11 * horizontalTurn;
            float arc = 12 * (float)Math.Cos(yaw);
            float thickness = 7 + 2 * profile;
            var start = new PointF(axis - radius, level - slope);
            var end = new PointF(axis + radius, level + slope);
            var middle = new PointF(axis, level + arc);
            const float quadrant = 0.552285f;
            float handle = quadrant * radius;

            highlight.Reset();
            highlight.AddBezier(start, Reposition(start, 0, quadrant * arc),
                                Reposition(middle, -handle, -quadrant * slope), middle);
            highlight.AddBezier(middle, Reposition(middle, handle, quadrant * slope),
                                Reposition(end, 0, quadrant * arc), end);
            crownShade.Reset();
            crownShade.AddPath(highlight, false);
            crownShade.AddLine(end, new PointF(right.X + 4, end.Y));
            crownShade.AddLine(right.X + 4, end.Y, right.X + 4, top.Y - 4);
            crownShade.AddLine(right.X + 4, top.Y - 4, left.X - 4, top.Y - 4);
            crownShade.AddLine(left.X - 4, top.Y - 4, left.X - 4, start.Y);
            crownShade.CloseFigure();

            var lowerMiddle = Reposition(middle, 0, thickness);
            highlight.AddBezier(end, Reposition(end, 0, quadrant * (arc + thickness)),
                                Reposition(lowerMiddle, handle, quadrant * slope), lowerMiddle);
            highlight.AddBezier(lowerMiddle, Reposition(lowerMiddle, -handle, -quadrant * slope),
                                Reposition(start, 0, quadrant * (arc + thickness)), start);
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
            float curl = u < split ? Cubic(0, 0.16f, 0.45f, 0.76f, (float)(u / split)) :
                Cubic(0.76f, 0.80f, 0.91f, 1, (float)((u - split) / (1 - split)));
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

        // The rear curtain stays under the temple lock down to the shoulder.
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
            // Ease the rear edge behind the cheek; the temple lock supplies
            // the visible outline here. This blend ends above the shoulder fork.
            float cheek = Smooth((y - 34) / 29) * (1 - Smooth((y - 82) / 38));
            double tuck = (rim - local) * near * (0.37 * Smooth((y - 43) / 118)
                          + 0.23 * cheek * Math.Exp(-distance * distance));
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
            float length = left ? 183 : 189;
            PointF inside = left ? end : start;
            PointF outside = left ? start : end;
            float profile = (float)Math.Abs(horizontalTurn) * sideDepth;
            float direction = (left ? 1 : -1) * profile * Smooth((float)((to - from) / fullSpan));
            // In profile the strand runs forward down the cheek. Its back
            // edge leaves the curtain at cheek height and tapers below the arm.
            float near = Smooth((left ? 1 : -1) * preparedTurn);
            float toShoulder = (left ? -1 : 1) * 38 * near;
            PointF nearTip = Reposition(ShellPoint(middle, length - 32), 45 * direction + toShoulder, 0);
            PointF nearRoot = Reposition(ShellPoint(outerAngle, 94), 32 * direction + toShoulder, 0);
            PointF cheekRoot = Reposition(ShellPoint(innerAngle, 63), 14 * direction + 0.74f * toShoulder, 0);
            PointF cheekTip = Reposition(ShellPoint(innerAngle, 144), 39 * direction + toShoulder, 0);

            // Leave a little clearance from the back curtain even at rest.
            float inward = (left ? 1 : -1) * (5 + 2 * near);
            nearTip.X += inward;
            cheekTip.X += inward;
            PointF innerLower = Between(nearTip, cheekTip, 0.46f);
            // Gravity brings the free end under the centre of the hanging ribbon.
            // Carry the remaining swing to the tip, independent of head direction.
            float drop = (length - BrimHeight) / 172;
            var tip = new PointF((nearTip.X + innerLower.X) / 2 + inward * 0.22f + tailSwing * 0.20f,
                                 length + tailBounce * drop);

            // The wide mass behind the ear is the curtain. Only this narrow
            // tapered ribbon descends on the face side of the wing.
            locks.StartFigure();
            PointF cheekStart = Between(outside, inside, 0.75f);
            int lastPart = left ? 1 : FringePartings.Length - 2;
            PointF fringeRoot = new PointF(ShellPoint(FringePartings[lastPart], 26).X, FringeRoots[lastPart]);
            cheekStart = Between(cheekStart, fringeRoot, near);
            float rootLift = 24 * near;
            locks.AddLine(outside, Reposition(outside, 0, -rootLift));
            locks.AddLine(locks.GetLastPoint(), Reposition(cheekStart, 0, -rootLift));
            locks.AddLine(locks.GetLastPoint(), cheekStart);
            strandEdge.Reset();
            strandEdge.AddBezier(cheekStart, Between(nearRoot, cheekRoot, 0.48f),
                            innerLower, tip);
            strandEdge.AddBezier(tip, nearTip, nearRoot, outside);
            locks.AddPath(strandEdge, true);
            lockEdges.AddPath(strandEdge, false);
            locks.CloseFigure();

            // Use the same outer curve on both surfaces. The shadow widens
            // through the middle of the lock and tapers into its existing point.
            float inset = (left ? 1 : -1) * width * 0.20f;
            lockUnderside.StartFigure();
            lockUnderside.AddBezier(outside, nearRoot, nearTip, tip);
            lockUnderside.AddBezier(tip, Reposition(nearTip, inset * 0.65f, 0),
                                    Reposition(nearRoot, inset, 0), outside);
            lockUnderside.CloseFigure();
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
            float firstX = 0;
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
                float tipY = FringeTips[i];
                float exposed = 1;
                if (i == 0 || i == FringeTips.Length - 1)
                {
                    float near = Smooth(i == 0 ? preparedTurn : -preparedTurn);
                    exposed = 1 - near;
                    if (i == 0)
                        a = Between(b, a, exposed);
                    else
                        b = Between(a, b, exposed);
                    width = b.X - a.X;
                    if (width < 0.04f)
                        continue;
                    PointF root = i == 0 ? b : a;
                    tipY += (root.Y - tipY) * near;
                    lean += ((i == 0 ? right : left) - lean) * near;
                }
                var tip = new PointF(ShellPoint(lean, 26).X, tipY);
                if (bangsEdge.PointCount == 0)
                    firstX = a.X;
                bangsEdge.AddBezier(a, Reposition(a, width * 0.19f, 7 * exposed),
                                    Reposition(tip, width * 0.10f, -8 * exposed), tip);
                bangsEdge.AddBezier(tip, Reposition(tip, width * 0.42f, -8 * exposed),
                                    Reposition(b, -width * 0.11f, 7 * exposed), b);
            }
            if (bangsEdge.PointCount == 0)
                return;
            bangs.AddPath(bangsEdge, false);
            PointF last = bangs.GetLastPoint();
            bangs.AddLine(last, new PointF(last.X, 5));
            bangs.AddLine(last.X, 5, firstX, 5);
            bangs.CloseFigure();
        }

        private static PointF Between(PointF a, PointF b, float t)
        {
            return new PointF(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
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
            fringeInk.Dispose();
            ink.Dispose();
            tipShade.Dispose();
            lockProjection.Dispose();
            sheenMask.Dispose();
            rainMask.Dispose();
            panelEdge.Dispose();
            curtainEdge.Dispose();
            curtain.Dispose();
            lining.Dispose();
            locks.Dispose();
            lockEdges.Dispose();
            strandEdge.Dispose();
            lockUnderside.Dispose();
            undersideColor.Dispose();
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
