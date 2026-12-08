using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace ElizabethDesktopPet
{
    internal static class CoatOutline
    {
        private static readonly Curve LeftCrown = new Curve(new PointF(74, 29), new PointF(92, 2), new PointF(122, -12), new PointF(155, -12));
        private static readonly Curve RightCrown = new Curve(new PointF(155, -12), new PointF(189, -12), new PointF(219, 4), new PointF(236, 32));

        internal static PointF CrownContact(int side, float along, float head, out float rotation)
        {
            Curve crown = side < 0 ? LeftCrown : RightCrown;
            float parameter = side < 0 ? 1 - along : along;
            PointF tangent = crown.Tangent(parameter);
            rotation = (float)(Math.Atan2(-side * tangent.X, side * tangent.Y) * 180 / Math.PI);
            return Shift(crown.At(parameter), head, 0);
        }

        internal static void Trace(GraphicsPath path, Pose pose, int signSide, float head, GraphicsPath sleeves = null)
        {
            float liftedHem = 10 * pose.Pickup;
            float rightHip = 246 - 0.35f * liftedHem;
            float leftHip = 255 - 0.45f * liftedHem;
            var right = new Curve(new PointF(236 + head, 32), new PointF(261.5f + head, 74),
                                  new PointF(225, 177), new PointF(255, rightHip));
            var left = new Curve(new PointF(74 + head, 29), new PointF(47 + head, 69.5f),
                                 new PointF(85, 180), new PointF(54, leftHip));
            float swing = pose.WalkDirection == 0 ? 12 * pose.Sway :
                pose.Stride * (float)Math.Cos(2 * Math.PI * pose.StepPhase) * (pose.Running ? 11 : 6);

            path.Reset();
            if (sleeves != null)
                sleeves.Reset();
            LeftCrown.Append(path, head);
            RightCrown.Append(path, head);
            TraceSide(path, right, pose, 1, signSide, swing, sleeves);
            path.AddBezier(255, rightHip, 263, rightHip + (rightHip - 177) * (8f / 30),
                           249, 282 - liftedHem, 229, 285 - liftedHem);
            path.AddBezier(229, 285 - liftedHem, 204, 288.75f - liftedHem,
                           177, 290 - liftedHem, 153, 287 - liftedHem);
            path.AddBezier(153, 287 - liftedHem, 129, 284 - liftedHem,
                           111, 281 - liftedHem, 91, 283 - liftedHem);
            path.AddBezier(91, 283 - liftedHem, 71, 285 - liftedHem,
                           46.56f, leftHip + (leftHip - 180) * 0.24f, 54, leftHip);
            TraceSide(path, left, pose, -1, signSide, swing, sleeves);
            path.CloseFigure();
        }

        internal static bool ProjectWings(Pose pose)
        {
            return pose.Headwear == Headwear.Katsura && !pose.Settings && pose.Placard < 0.03f;
        }

        internal static bool WingInFront(Pose pose, int side)
        {
            double depth = -side * Math.Sin(pose.KatsuraYaw) + 0.18 * Math.Cos(pose.KatsuraYaw);
            return depth >= 0;
        }

        internal static void TraceWing(GraphicsPath path, Pose pose, int side, bool closeRoot)
        {
            float cos = (float)Math.Cos(pose.KatsuraYaw);
            float sin = (float)Math.Sin(pose.KatsuraYaw);
            bool holding = pose.Umbrella && side < 0;
            // Root and wrist rotate on the same side of the body. The shoulder
            // sits under the temple instead of crossing the back of the wig.
            float shoulder = 155 + side * 80 * cos + 43 * sin;
            float wrist = holding ? UmbrellaArt.GripX(pose) :
                155 + side * 111 * cos + (60 + pose.Stride * 5 * (float)Math.Cos(2 * Math.PI * pose.StepPhase)) * sin;
            float endY = holding ? UmbrellaArt.GripY(pose) : 200 + side * 7 * pose.Sway;
            float rear = Math.Min(1, Math.Max(0, -1.4f * cos));
            if (!holding)
                wrist += rear * rear * (3 - 2 * rear) * (shoulder - wrist - 6 * sin);
            float shoulderY = 143 - 17 * Math.Abs(sin);
            float dx = wrist - shoulder;
            float dy = endY - shoulderY;
            float length = (float)Math.Sqrt(dx * dx + dy * dy);
            float normalX = -dy / length;
            float normalY = dx / length;
            float breadth = holding ? 13 : 15;
            var upper = new PointF(shoulder + normalX * breadth, shoulderY + normalY * breadth);
            var lower = new PointF(shoulder - normalX * breadth, shoulderY - normalY * breadth);
            var tip = new PointF(wrist, endY);
            path.StartFigure();
            path.AddBezier(upper, new PointF(upper.X + dx * 0.35f, upper.Y + dy * 0.35f),
                           new PointF(wrist + normalX * 5, endY + normalY * 5), tip);
            path.AddBezier(tip, new PointF(wrist - normalX * 6, endY - normalY * 6),
                           new PointF(lower.X + dx * 0.43f, lower.Y + dy * 0.43f), lower);
            if (closeRoot)
            {
                path.AddBezier(lower, new PointF(lower.X - 9 * dx / length, lower.Y - 9 * dy / length),
                               new PointF(upper.X - 9 * dx / length, upper.Y - 9 * dy / length), upper);
                path.CloseFigure();
            }
        }

        private static void TraceSide(GraphicsPath path, Curve side, Pose pose, int direction, int signSide, float swing,
                                      GraphicsPath sleeves)
        {
            if (ProjectWings(pose))
            {
                side.Append(path, direction > 0 ? 0 : 1, direction > 0 ? 1 : 0);
                return;
            }
            bool holdingUmbrella = pose.Umbrella && direction < 0;
            float raised = !pose.Umbrella && direction == signSide ? pose.Placard : 0;
            float shoulder = holdingUmbrella ? 0.48f : 0.50f;
            float underarm = 0.71f;
            float farSide = Math.Max(0, direction * pose.BodyTurn);
            float wingScale = 1;
            var tip = holdingUmbrella
                ? new PointF(29, UmbrellaArt.GripY(pose) + 5)
                : new PointF(PlacardArt.GripX(direction, raised) + direction * (8 - 4 * farSide),
                             PlacardArt.GripY(raised, pose.Settings && direction == signSide) - 4 * (1 - raised) + direction * swing);

            if (sleeves != null && !holdingUmbrella && raised == 0)
            {
                // In a rear three-quarter view the far wing turns behind the
                // coat. Shorten its projected outline before masking the hair.
                double yaw = pose.KatsuraYaw;
                float hidden = (float)(Math.Min(1, Math.Max(0, -2.2 * Math.Cos(yaw))) *
                                       Math.Min(1, Math.Max(0, -2 * direction * Math.Sin(yaw))));
                if (hidden >= 1)
                {
                    side.Append(path, direction > 0 ? 0 : 1, direction > 0 ? 1 : 0);
                    return;
                }
                wingScale = 1 - hidden;
                shoulder += (0.62f - shoulder) * hidden;
                underarm += (0.62f - underarm) * hidden;
                PointF flank = side.At(0.62f);
                tip = new PointF(tip.X + (flank.X - tip.X) * hidden,
                                 tip.Y + (flank.Y - tip.Y) * hidden);
            }

            // The uninterrupted flank determines both joins and the direction of the sleeve at each join.
            PointF upperJoin = side.At(shoulder);
            PointF lowerJoin = side.At(underarm);
            float tipWidth = (holdingUmbrella ? 4 : 5) * wingScale;
            var upper = new Curve(upperJoin, side.AlongTangent(shoulder, (holdingUmbrella ? 9 : 12) * wingScale),
                                  Shift(tip, tipWidth * direction, -10 * wingScale), tip);
            var lower = new Curve(tip, Shift(tip, -tipWidth * direction, 10 * wingScale),
                                  side.AlongTangent(underarm, -10 * wingScale), lowerJoin);
            if (direction > 0)
            {
                side.Append(path, 0, shoulder);
                upper.Append(path, 0, 1);
                lower.Append(path, 0, 1);
                side.Append(path, underarm, 1);
            }
            else
            {
                side.Append(path, 1, underarm);
                lower.Append(path, 1, 0);
                upper.Append(path, 1, 0);
                side.Append(path, shoulder, 0);
            }

            if (sleeves != null)
            {
                sleeves.StartFigure();
                upper.Append(sleeves, 0, 1);
                lower.Append(sleeves, 0, 1);
                // Round the inner shoulder where the wig reveals the wing.
                sleeves.AddBezier(lowerJoin, Shift(lowerJoin, -13 * direction * wingScale, wingScale),
                                  Shift(upperJoin, -9 * direction * wingScale, -3 * wingScale), upperJoin);
                sleeves.CloseFigure();
            }
        }

        private static PointF Shift(PointF point, float x, float y)
        {
            return new PointF(point.X + x, point.Y + y);
        }

        private struct Curve
        {
            private readonly PointF start;
            private readonly PointF first;
            private readonly PointF second;
            private readonly PointF end;

            internal Curve(PointF start, PointF first, PointF second, PointF end)
            {
                this.start = start;
                this.first = first;
                this.second = second;
                this.end = end;
            }

            internal PointF At(float t)
            {
                float rest = 1 - t;
                float a = rest * rest * rest;
                float b = 3 * rest * rest * t;
                float c = 3 * rest * t * t;
                float d = t * t * t;
                return new PointF(a * start.X + b * first.X + c * second.X + d * end.X,
                                  a * start.Y + b * first.Y + c * second.Y + d * end.Y);
            }

            internal PointF Tangent(float t)
            {
                float rest = 1 - t;
                float a = 3 * rest * rest;
                float b = 6 * rest * t;
                float c = 3 * t * t;
                return new PointF(a * (first.X - start.X) + b * (second.X - first.X) + c * (end.X - second.X),
                                  a * (first.Y - start.Y) + b * (second.Y - first.Y) + c * (end.Y - second.Y));
            }

            internal PointF AlongTangent(float t, float distance)
            {
                PointF direction = Tangent(t);
                float scale = distance / (float)Math.Sqrt(direction.X * direction.X + direction.Y * direction.Y);
                return Shift(At(t), direction.X * scale, direction.Y * scale);
            }

            internal void Append(GraphicsPath path, float head)
            {
                path.AddBezier(Shift(start, head, 0), Shift(first, head, 0), Shift(second, head, 0), Shift(end, head, 0));
            }

            internal void Append(GraphicsPath path, float from, float to)
            {
                PointF firstPoint = At(from);
                PointF lastPoint = At(to);
                PointF firstDirection = Tangent(from);
                PointF lastDirection = Tangent(to);
                float span = (to - from) / 3;
                path.AddBezier(firstPoint, Shift(firstPoint, firstDirection.X * span, firstDirection.Y * span),
                               Shift(lastPoint, -lastDirection.X * span, -lastDirection.Y * span), lastPoint);
            }
        }
    }
}
