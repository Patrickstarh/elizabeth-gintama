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

        private static void TraceSide(GraphicsPath path, Curve side, Pose pose, int direction, int signSide, float swing,
                                      GraphicsPath sleeves)
        {
            bool holdingUmbrella = pose.Umbrella && direction < 0;
            float raised = !pose.Umbrella && direction == signSide ? pose.Placard : 0;
            float shoulder = holdingUmbrella ? 0.48f : 0.50f;
            const float underarm = 0.71f;
            float farSide = Math.Max(0, direction * pose.BodyTurn);
            var tip = holdingUmbrella
                ? new PointF(29, UmbrellaArt.GripY(pose) + 5)
                : new PointF(PlacardArt.GripX(direction, raised) + direction * (8 - 4 * farSide),
                             PlacardArt.GripY(raised, pose.Settings && direction == signSide) - 4 * (1 - raised) + direction * swing);

            // The uninterrupted flank determines both joins and the direction of the sleeve at each join.
            PointF upperJoin = side.At(shoulder);
            PointF lowerJoin = side.At(underarm);
            float tipWidth = holdingUmbrella ? 4 : 5;
            var upper = new Curve(upperJoin, side.AlongTangent(shoulder, holdingUmbrella ? 9 : 12),
                                  Shift(tip, tipWidth * direction, -10), tip);
            var lower = new Curve(tip, Shift(tip, -tipWidth * direction, 10),
                                  side.AlongTangent(underarm, -10), lowerJoin);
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
                sleeves.AddBezier(lowerJoin, Shift(lowerJoin, -13 * direction, 1),
                                  Shift(upperJoin, -9 * direction, -3), upperJoin);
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
