using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace ElizabethDesktopPet
{
    internal sealed class ElizabethArt : IDisposable
    {
        internal const int Width = 386;
        internal const int Height = 398;
        internal const int BodyLeft = 106;
        internal const int BodyRight = 280;
        internal const int BodyTop = 175;
        internal const int BodyBottom = 391;
        internal const int UmbrellaLeft = 17;
        internal const int UmbrellaRight = 332;
        internal const int Footline = 384;
        private const float Center = Width / 2f;
        private const float ModelScale = 0.625f;
        private static readonly PointF[] FrontFoot =
        {
            new PointF(-19,-12), new PointF(-28,-6), new PointF(-32,6), new PointF(-34,13),
            new PointF(-25,12), new PointF(-17,16), new PointF(-13,24),
            new PointF(-4,18), new PointF(10,19), new PointF(17,29),
            new PointF(27,26), new PointF(33,19), new PointF(32,11),
            new PointF(30,-2), new PointF(22,-13), new PointF(13,-15),
            new PointF(3,-18), new PointF(-9,-18), new PointF(-19,-12),
        };
        private static readonly PointF[] SideFoot =
        {
            new PointF(-19,-10), new PointF(-27,-7), new PointF(-28,6), new PointF(-21,12),
            new PointF(-14,14), new PointF(-10,16), new PointF(-4,21),
            new PointF(2,17), new PointF(12,17), new PointF(17,23),
            new PointF(25,15), new PointF(31,14), new PointF(38,13),
            new PointF(35,7), new PointF(26,1), new PointF(19,-2),
            new PointF(9,-12), new PointF(-7,-15), new PointF(-19,-10),
        };
        private static readonly PointF[] FrontWebbing =
        {
            new PointF(-10,16), new PointF(-9,7), new PointF(-17,5), new PointF(-24,7),
            new PointF(16,17), new PointF(13,8), new PointF(7,7), new PointF(2,9),
        };
        private static readonly PointF[] SideWebbing =
        {
            new PointF(-4,18), new PointF(-2,13), new PointF(-9,9), new PointF(-15,9),
            new PointF(17,19), new PointF(20,13), new PointF(15,7), new PointF(8,7),
        };
        internal static readonly Color Ink = Color.FromArgb(36, 34, 38);
        private readonly LinearGradientBrush coat = CreateCoatPaint();
        private readonly SolidBrush sleeve = new SolidBrush(Color.FromArgb(239, 242, 249));
        private readonly SolidBrush fold = new SolidBrush(Color.FromArgb(34, 92, 104, 132));
        private readonly LinearGradientBrush bill = new LinearGradientBrush(new Point(155, 89), new Point(155, 133),
            Color.FromArgb(255, 224, 147), Color.FromArgb(248, 181, 74));
        private readonly LinearGradientBrush foot = new LinearGradientBrush(new Point(-16, -15), new Point(21, 30),
            Color.FromArgb(255, 219, 139), Color.FromArgb(235, 163, 65));
        private readonly SolidBrush ochre = new SolidBrush(Color.FromArgb(45, 161, 89, 19));
        private readonly LinearGradientBrush skin = new LinearGradientBrush(new Point(-14, -42), new Point(16, -5),
            Color.FromArgb(229, 179, 145), Color.FromArgb(171, 111, 86));
        private readonly Pen stubble = new Pen(Color.FromArgb(103, 62, 50), 1.55f) { EndCap = LineCap.Round };
        private readonly Pen settingsPostEdge = new Pen(Color.FromArgb(83, 52, 38), 10) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        private readonly Pen settingsPostWood = new Pen(Color.FromArgb(185, 129, 85), 6) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        private readonly Pen outline = new Pen(Ink, 2.35f) { LineJoin = LineJoin.Round };
        private readonly Pen faceLine = new Pen(Ink, 1.85f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        private readonly Pen sleepyLine = new Pen(Color.FromArgb(67, 64, 67), 1.65f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        private readonly Pen foldLine = new Pen(Color.FromArgb(108, 103, 107, 120), 1.7f)
        {
            StartCap = LineCap.Round, EndCap = LineCap.Round,
        };
        private readonly GraphicsPath body = new GraphicsPath();
        private GraphicsPath sleeveMask;
        private readonly GraphicsPath shade = new GraphicsPath();
        private readonly GraphicsPath rightCoatShade = CreateRightCoatShade();
        private readonly GraphicsPath hemShade = CreateHemShade();
        private readonly GraphicsPath toes = new GraphicsPath();
        private readonly GraphicsPath billShape = CreateBillShape();
        private readonly GraphicsPath lowerBill = CreateLowerBill();
        private readonly GraphicsPath calf = CreateCalf();
        private readonly GraphicsPath shadowShape = CreateGroundShape();
        private readonly PathGradientBrush groundShadow;
        private readonly Matrix modelFrame = new Matrix();
        private readonly PointF[] projectedFoot = new PointF[FrontFoot.Length];
        private readonly PlacardArt placard = new PlacardArt();
        private UmbrellaArt umbrella;
        private HeadwearArt hats;
        private Font sleepFont;
        private readonly SolidBrush sleepInk = new SolidBrush(Color.Transparent);

        internal HeadwearArt Hats { get { return hats ?? (hats = new HeadwearArt()); } }

        internal ElizabethArt()
        {
            groundShadow = new PathGradientBrush(shadowShape)
            {
                SurroundColors = new[] { Color.FromArgb(0, 35, 41, 54) },
            };
        }

        internal void Draw(Graphics canvas, Size size, Pose pose, PointF settingsPost = default(PointF))
        {
            canvas.ResetTransform();
            canvas.Clear(Color.Transparent);
            canvas.SmoothingMode = SmoothingMode.AntiAlias;
            canvas.PixelOffsetMode = PixelOffsetMode.HighQuality;
            canvas.ScaleTransform(size.Width / (float)Width, size.Height / (float)Height);
            DrawGroundShadow(canvas, pose.Lift);
            PlaceModel(modelFrame, pose);
            canvas.MultiplyTransform(modelFrame);

            int side = pose.PlacardLeft ? -1 : 1;
            int farFoot = pose.BodyTurn > 0 ? 1 : -1;
            bool projected = CoatOutline.ProjectWings(pose);
            bool shaftInFront = projected ? CoatOutline.WingInFront(pose, -1) : pose.BodyTurn > 0;
            bool canopyInFront = shaftInFront || pose.Headwear == Headwear.Gintoki || pose.Headwear == Headwear.Katsura;
            if (pose.Umbrella)
            {
                if (umbrella == null)
                    umbrella = new UmbrellaArt();
                umbrella.SetPose(pose);
                if (!shaftInFront)
                    umbrella.DrawShaft(canvas);
                if (!canopyInFront)
                    umbrella.DrawCanopy(canvas);
            }
            if (pose.Pickup >= 0.03f)
            {
                DrawCalf(canvas, farFoot, pose);
                DrawCalf(canvas, -farFoot, pose);
            }
            DrawFoot(canvas, farFoot, pose);
            DrawFoot(canvas, -farFoot, pose);
            if (pose.Headwear == Headwear.Kagura)
                Hats.DrawBehindCoat(canvas, pose);
            GraphicsPath sleeves = null;
            if (pose.Headwear == Headwear.Katsura)
                sleeves = sleeveMask ?? (sleeveMask = new GraphicsPath());

            if (projected)
                DrawProjectedWings(canvas, pose, false);
            DrawCoat(canvas, pose, side, sleeves);

            bool katsura = pose.Headwear == Headwear.Katsura;
            float yaw = 0.70f * pose.Turn;
            if (katsura)
                yaw = pose.KatsuraYaw;
            bool faceVisible = !katsura || Math.Abs(yaw) < Math.PI * 0.89;
            if (faceVisible)
            {
                if (!katsura || Math.Cos(yaw - 0.43f) > 0.04)
                    DrawEye(canvas, yaw - 0.43f, pose);
                if (!katsura || Math.Cos(yaw + 0.43f) > 0.04)
                    DrawEye(canvas, yaw + 0.43f, pose);
                if (katsura)
                    DrawBill(canvas, yaw, pose);
            }

            if (sleeves != null)
                Hats.DrawKatsuraCurtain(canvas, pose, sleeves);
            if (projected)
            {
                if (pose.Umbrella && shaftInFront)
                    umbrella.DrawShaft(canvas);
                GraphicsState wingLayer = canvas.Save();
                Hats.ClipBehindKatsuraCurtain(canvas);
                DrawProjectedWings(canvas, pose, true);
                canvas.Restore(wingLayer);
                if (pose.Umbrella && shaftInFront)
                    umbrella.DrawHandle(canvas);
            }
            if (pose.Headwear != Headwear.None)
                Hats.Draw(canvas, pose);
            if (!katsura)
                DrawBill(canvas, yaw, pose);

            if (pose.Umbrella)
            {
                if (shaftInFront && !projected)
                    umbrella.DrawShaft(canvas);
                if (canopyInFront)
                    umbrella.DrawCanopy(canvas);
                if (!projected)
                    umbrella.DrawHandle(canvas);
            }
            else if (pose.Settings)
            {
                float x = PlacardArt.GripX(side, pose.Placard);
                float y = PlacardArt.GripY(pose.Placard, true);
                canvas.DrawLine(settingsPostEdge, x - 6 * side, y + 5, settingsPost.X, settingsPost.Y);
                canvas.DrawLine(settingsPostWood, x - 6 * side, y + 5, settingsPost.X, settingsPost.Y);
                DrawGrip(canvas, side, pose.Placard, y);
            }
            else if (pose.Placard >= 0.03f)
            {
                placard.Draw(canvas, side, pose.Placard, pose.PlacardIndex, pose.PlacardLanguage, pose.PlacardText);
                DrawGrip(canvas, side, pose.Placard, PlacardArt.GripY(pose.Placard));
            }

            if (pose.Sleep > 0)
            {
                canvas.ResetTransform();
                canvas.ScaleTransform(size.Width / (float)Width, size.Height / (float)Height);
                DrawSleepLetters(canvas, pose);
            }

            canvas.Flush(FlushIntention.Sync);
        }

        private void DrawSleepLetters(Graphics canvas, Pose pose)
        {
            if (sleepFont == null)
                sleepFont = new Font("Segoe UI", 17, FontStyle.Bold, GraphicsUnit.Pixel);

            canvas.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            for (int i = 0; i < 3; i++)
            {
                float age = ((pose.SleepPhase + i * (2.5f / 3)) % 2.5f) / 2.5f;
                float opacity = pose.Sleep * Math.Min(1, Math.Min(7 * age, 4 * (1 - age)));
                int alpha = (int)(240 * opacity);
                float scale = 0.8f + 0.43f * age;
                GraphicsState slot = canvas.Save();
                canvas.TranslateTransform(249 + 44 * age, 177 - 55 * age);
                canvas.ScaleTransform(scale, scale);
                sleepInk.Color = Color.FromArgb(alpha, 246, 250, 254);
                canvas.DrawString("z", sleepFont, sleepInk, 1, 1);
                sleepInk.Color = Color.FromArgb(alpha, 52, 74, 92);
                canvas.DrawString("z", sleepFont, sleepInk, 0, 0);
                canvas.Restore(slot);
            }
        }

        internal static void PlaceModel(Matrix frame, Pose pose)
        {
            frame.Reset();
            frame.Translate(Center + 7 * pose.Sway, Footline - pose.Lift);
            frame.Rotate(pose.Tilt);
            frame.Scale(ModelScale * (1 + pose.Squash * 0.45f), ModelScale * (1 - pose.Squash));
            frame.Translate(-155, -319);
        }

        private static LinearGradientBrush CreateCoatPaint()
        {
            var lighting = new LinearGradientBrush(new Point(53, -28), new Point(266, 282), Color.White, Color.Gainsboro);
            lighting.InterpolationColors = new ColorBlend
            {
                Colors = new[] { Color.FromArgb(255, 253, 250), Color.White, Color.FromArgb(248, 250, 254),
                                 Color.FromArgb(228, 234, 244), Color.FromArgb(200, 210, 224) },
                Positions = new[] { 0f, 0.26f, 0.57f, 0.80f, 1f },
            };
            return lighting;
        }

        private static GraphicsPath CreateGroundShape()
        {
            var shape = new GraphicsPath();
            shape.AddEllipse(Center - 50, Footline - 6, 100, 12);
            return shape;
        }

        private void DrawGroundShadow(Graphics canvas, float lift)
        {
            groundShadow.CenterColor = Color.FromArgb((int)Math.Max(12, 49 - lift), 35, 41, 54);
            canvas.FillPath(groundShadow, shadowShape);
        }

        private void DrawCoat(Graphics canvas, Pose pose, int signSide, GraphicsPath sleeves)
        {
            float head = 5 * pose.Turn;
            CoatOutline.Trace(body, pose, signSide, head, sleeves);
            canvas.FillPath(coat, body);
            DrawCoatFolds(canvas, head);
            canvas.DrawPath(outline, body);
        }

        private void DrawCoatFolds(Graphics canvas, float head)
        {
            GraphicsState inside = canvas.Save();
            canvas.SetClip(body);
            shade.Reset();
            shade.AddBezier(167 + head, -13, 213 + head, -12, 248 + head, 20, 253 + head, 68);
            shade.AddBezier(253 + head, 68, 261 + head, 94, 252 + head, 122, 245 + head, 139);
            shade.AddBezier(245 + head, 139, 239 + head, 142, 232 + head, 134, 235 + head, 122);
            shade.AddBezier(235 + head, 122, 252 + head, 62, 225 + head, 6, 167 + head, -13);
            shade.CloseFigure();
            canvas.FillPath(fold, shade);

            canvas.FillPath(fold, rightCoatShade);
            canvas.FillPath(fold, hemShade);

            canvas.DrawBezier(foldLine, 89, 222, 112, 229, 129, 246, 149, 251);
            canvas.Restore(inside);
        }

        private static GraphicsPath CreateRightCoatShade()
        {
            var path = new GraphicsPath();
            path.AddBezier(231, 171, 243, 202, 244, 230, 247, 250);
            path.AddBezier(247, 250, 252, 272, 234, 283, 210, 286);
            path.AddBezier(210, 286, 253, 287, 264, 270, 254, 246);
            path.AddBezier(254, 246, 252, 222, 245, 198, 243, 176);
            path.AddLine(243, 176, 231, 171);
            path.CloseFigure();
            return path;
        }

        private static GraphicsPath CreateHemShade()
        {
            var path = new GraphicsPath();
            path.AddBezier(89, 222, 110, 227, 128, 244, 153, 254);
            path.AddBezier(153, 254, 158, 258, 140, 254, 126, 248);
            path.AddBezier(126, 248, 111, 239, 100, 230, 89, 222);
            path.CloseFigure();
            return path;
        }

        private void DrawEye(Graphics canvas, float angle, Pose pose)
        {
            float visible = (float)Math.Cos(angle);
            float x = 155 + 5 * pose.Turn + 84 * (float)Math.Sin(angle);
            float y = 62 - 4 * (1 - visible);
            float width = 21 * visible;
            if (pose.Headwear == Headwear.Gintoki)
            {
                DrawSleepyEye(canvas, x, y, width, pose);
                return;
            }
            if (pose.Eyes < 0.23f)
            {
                canvas.DrawLine(faceLine, x - width * 0.8f, y, x + width * 0.8f, y);
                return;
            }

            float height = (16.5f + 3f * visible) * pose.Eyes;
            canvas.DrawLine(faceLine, x - width * 0.55f, y - height + 3, x - width * 0.72f, y - height - 3);
            canvas.DrawLine(faceLine, x, y - height, x, y - height - 6);
            canvas.DrawLine(faceLine, x + width * 0.55f, y - height + 3, x + width * 0.72f, y - height - 3);
            if (pose.Headwear == Headwear.Kagura)
            {
                float root = y + height * 0.79f;
                canvas.DrawLine(faceLine, x - width * 0.57f, root, x - width * 0.82f, root + 5);
                canvas.DrawLine(faceLine, x, y + height, x, y + height + 5.5f);
                canvas.DrawLine(faceLine, x + width * 0.57f, root, x + width * 0.82f, root + 5);
            }
            canvas.FillEllipse(Brushes.White, x - width, y - height, width * 2, height * 2);
            canvas.DrawEllipse(faceLine, x - width, y - height, width * 2, height * 2);
            float pupil = x + 1.8f * pose.Turn;
            float pupilWidth = 4 + 1.3f * visible;
            canvas.FillEllipse(Brushes.Black, pupil - pupilWidth / 2, y - 2.6f * pose.Eyes, pupilWidth, 5.2f * pose.Eyes);
        }

        private void DrawSleepyEye(Graphics canvas, float x, float y, float width, Pose pose)
        {
            y += 2.4f;
            width *= 1.08f;
            if (pose.Eyes < 0.23f)
            {
                canvas.DrawLine(sleepyLine, x - width * 0.82f, y, x + width * 0.82f, y);
                return;
            }

            float height = (15.5f + 0.23f * width) * pose.Eyes;
            canvas.FillEllipse(Brushes.White, x - width, y - height, width * 2, height * 2);
            canvas.DrawEllipse(sleepyLine, x - width, y - height, width * 2, height * 2);
            float lid = y + 1.5f * pose.Eyes;
            float pupil = x + 1.3f * pose.Turn;
            float radius = 0.55f + 0.135f * width;
            canvas.FillEllipse(Brushes.Black, pupil - radius, lid - 0.65f, 2 * radius, 4.1f * pose.Eyes);
            canvas.DrawLine(sleepyLine, x - width + 0.6f, lid, x + width - 0.6f, lid);
        }

        private void DrawProjectedWings(Graphics canvas, Pose pose, bool front)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                if (CoatOutline.WingInFront(pose, side) != front)
                    continue;
                shade.Reset();
                CoatOutline.TraceWing(shade, pose, side, true);
                canvas.FillPath(coat, shade);
                shade.Reset();
                CoatOutline.TraceWing(shade, pose, side, false);
                canvas.DrawPath(outline, shade);
                if (pose.Umbrella && side < 0 && !front)
                    umbrella.DrawHandle(canvas);
            }
        }

        private void DrawBill(Graphics canvas, float yaw, Pose pose)
        {
            GraphicsState face = canvas.Save();
            canvas.TranslateTransform(155 + 5 * pose.Turn + 83 * (float)Math.Sin(yaw), 0);
            canvas.ScaleTransform(1 - 0.18f * Math.Abs(pose.Turn), 1);
            canvas.TranslateTransform(-155, 0);
            if (pose.Headwear == Headwear.Katsura && Math.Abs(yaw) > Math.PI / 2)
            {
                // Seen from behind, only the lip beyond the facial outline is visible.
                float rear = Math.Min(1, ((float)Math.Abs(yaw) - (float)Math.PI / 2) / 0.66f);
                float edge = 155 + Math.Sign(yaw) * (-50 + 75 * rear);
                canvas.IntersectClip(new RectangleF(yaw > 0 ? edge : edge - 120, 74, 120, 80));
            }
            canvas.FillEllipse(fold, 109, 108, 96, 31);
            canvas.FillPath(bill, billShape);
            canvas.FillPath(ochre, lowerBill);
            canvas.DrawPath(outline, billShape);
            canvas.DrawBezier(faceLine, 107, 109, 134, 102, 176, 102, 203, 109);
            if (pose.Headwear == Headwear.Beret)
                Hats.DrawMouthBrush(canvas);
            canvas.Restore(face);
        }

        private static GraphicsPath CreateBillShape()
        {
            var path = new GraphicsPath();
            path.AddBezier(106, 109, 115, 95, 136, 91, 155, 91);
            path.AddBezier(155, 91, 174, 91, 195, 95, 204, 109);
            path.AddBezier(204, 109, 201, 121, 177, 130, 155, 130);
            path.AddBezier(155, 130, 133, 130, 109, 121, 106, 109);
            path.CloseFigure();
            return path;
        }

        private static GraphicsPath CreateLowerBill()
        {
            var path = new GraphicsPath();
            path.AddBezier(107, 110, 134, 102, 176, 102, 203, 110);
            path.AddBezier(203, 110, 199, 122, 175, 130, 155, 130);
            path.AddBezier(155, 130, 134, 130, 112, 122, 107, 110);
            path.CloseFigure();
            return path;
        }

        private void DrawFoot(Graphics canvas, int side, Pose pose)
        {
            float direction = pose.BodyTurn;
            float profile = Math.Abs(direction);
            float depth = side * direction;
            float x = FootHomeX(pose, side);
            float bend = 4 * direction;
            var movement = new FootStep { Lift = pose.Feet * side };
            bool onGround = profile > 0 && pose.Pickup == 0;
            if (pose.WalkDirection != 0)
            {
                float ankle;
                movement = WalkStep(pose, side, out ankle);
                bend += ankle;
                onGround = true;
            }
            else if (pose.Dancing)
            {
                movement = side < 0 ? pose.LeftStep : pose.RightStep;
                bend += movement.Offset * 0.29f;
                onGround = !pose.DanceAirborne;
                if (onGround)
                    movement.Offset -= 7 * pose.Sway / ModelScale;
                else
                    movement.Offset += side * 0.3f * pose.Lift;
            }

            x += movement.Offset;
            float y = FootHomeY(pose, side) - movement.Lift;
            if (onGround)
                y = GroundedFootY(pose, x, y);

            for (int i = 0; i < FrontFoot.Length; i++)
                projectedFoot[i] = BlendFootPoint(OutlinePoint(FrontFoot, i, side > 0),
                                                 OutlinePoint(SideFoot, i, direction < 0), profile);
            toes.Reset();
            toes.AddBeziers(projectedFoot);
            toes.CloseFigure();

            GraphicsState frame = canvas.Save();
            canvas.TranslateTransform(x, y);
            canvas.TranslateTransform(16 * direction, 14);
            canvas.RotateTransform(bend);
            canvas.TranslateTransform(-16 * direction, -14);
            canvas.ScaleTransform(1 - depth * 0.12f, 1 - depth * 0.10f);
            canvas.FillPath(foot, toes);
            canvas.DrawPath(outline, toes);
            canvas.SetClip(toes, CombineMode.Intersect);
            for (int i = 0; i < FrontWebbing.Length; i += 4)
            {
                canvas.DrawBezier(faceLine, WebbingPoint(i, side, direction), WebbingPoint(i + 1, side, direction),
                                  WebbingPoint(i + 2, side, direction), WebbingPoint(i + 3, side, direction));
            }
            canvas.Restore(frame);
        }

        private void DrawCalf(Graphics canvas, int side, Pose pose)
        {
            GraphicsState frame = canvas.Save();
            canvas.TranslateTransform(FootHomeX(pose, side), FootHomeY(pose, side) - pose.Feet * side);
            canvas.FillPath(skin, calf);
            canvas.DrawPath(outline, calf);
            canvas.SetClip(calf, CombineMode.Intersect);

            for (int i = 0; i < 10; i++)
            {
                float x = -8 + 6 * (i % 4);
                float y = -35 + 7 * (i / 4) + (i % 2 == 0 ? 0 : 3);
                float curl = i % 2 == 0 ? -3.3f : 3.1f;
                canvas.DrawBezier(stubble, x, y, x + curl * 0.35f, y + 1, x + curl, y + 3, x + curl, y + 4.3f);
            }
            canvas.Restore(frame);
        }

        private static GraphicsPath CreateCalf()
        {
            var path = new GraphicsPath();
            path.AddBezier(-13, -44, -16, -34, -14, -21, -10, -11);
            path.AddBezier(-10, -11, -7, -5, 7, -4, 10, -11);
            path.AddBezier(10, -11, 12, -21, 13, -32, 12, -43);
            path.CloseFigure();
            return path;
        }

        private static float FootHomeX(Pose pose, int side)
        {
            return 155 + side * (48 * (1 - 0.28f * Math.Abs(pose.BodyTurn)) + 3 * pose.Pickup) + 10 * pose.BodyTurn;
        }

        private static float FootHomeY(Pose pose, int side)
        {
            return 290 + 7 * Math.Abs(pose.BodyTurn) - 4 * side * pose.BodyTurn + 13 * pose.Pickup;
        }

        private static FootStep WalkStep(Pose pose, int side, out float ankle)
        {
            float phase = (pose.StepPhase + (side < 0 ? 0 : 0.5f)) % 1;
            float stanceEnd = pose.Running ? 0.49f : 0.57f;
            float reach = pose.Stride * (pose.Running ? 20 : 16) * pose.WalkDirection;
            if (phase < stanceEnd)
            {
                float contact = phase / stanceEnd;
                float heel = Math.Max(0, 1 - contact / 0.24f);
                float push = Math.Max(0, (contact - 0.73f) / 0.27f);
                ankle = pose.Stride * pose.WalkDirection * (12 * push - 8 * heel);
                return new FootStep { Offset = reach * (1 - 2 * contact) };
            }

            float swing = (phase - stanceEnd) / (1 - stanceEnd);
            float advance = swing * swing * (3 - 2 * swing);
            ankle = pose.Stride * pose.WalkDirection * (12 - 20 * advance);
            return new FootStep
            {
                Offset = reach * (2 * advance - 1),
                Lift = pose.Stride * (pose.Running ? 17 : 12) * (float)Math.Sin(Math.PI * swing),
            };
        }

        private static float GroundedFootY(Pose pose, float x, float y)
        {
            double radians = pose.Tilt * Math.PI / 180;
            float lean = (float)Math.Sin(radians) * (x - 155) * ModelScale * (1 + pose.Squash * 0.45f);
            float verticalScale = (float)Math.Cos(radians) * ModelScale * (1 - pose.Squash);
            return 319 + ((y - 319) * ModelScale + pose.Lift - lean) / verticalScale;
        }

        private static PointF OutlinePoint(PointF[] shape, int index, bool mirrored)
        {
            if (!mirrored)
                return shape[index];

            // Start at the new top-left corner so the two outlines follow the same direction.
            int pointCount = shape.Length - 1;
            PointF reflected = shape[(2 * pointCount - 3 - index) % pointCount];
            return new PointF(-reflected.X, reflected.Y);
        }

        private static PointF WebbingPoint(int index, int side, float turn)
        {
            PointF front = FrontWebbing[side > 0 ? (index + 4) % FrontWebbing.Length : index];
            PointF profile = SideWebbing[turn < 0 ? (index + 4) % SideWebbing.Length : index];
            if (side > 0)
                front.X = -front.X;
            if (turn < 0)
                profile.X = -profile.X;
            return BlendFootPoint(front, profile, Math.Abs(turn));
        }

        private static PointF BlendFootPoint(PointF front, PointF profile, float amount)
        {
            return new PointF(front.X + (profile.X - front.X) * amount, front.Y + (profile.Y - front.Y) * amount);
        }

        private void DrawGrip(Graphics canvas, int side, float raised, float y)
        {
            float x = PlacardArt.GripX(side, raised) + 2 * side;
            // The hand travels with the board. Its outline always has a real size.
            canvas.FillEllipse(sleeve, x - 9, y - 11, 18, 22);
            canvas.DrawEllipse(outline, x - 9, y - 11, 18, 22);
        }

        public void Dispose()
        {
            if (umbrella != null)
                umbrella.Dispose();
            if (hats != null)
                hats.Dispose();
            if (sleepFont != null)
                sleepFont.Dispose();
            sleepInk.Dispose();
            placard.Dispose();
            modelFrame.Dispose();
            groundShadow.Dispose();
            shadowShape.Dispose();
            calf.Dispose();
            lowerBill.Dispose();
            billShape.Dispose();
            toes.Dispose();
            hemShade.Dispose();
            rightCoatShade.Dispose();
            shade.Dispose();
            if (sleeveMask != null)
                sleeveMask.Dispose();
            body.Dispose();
            foldLine.Dispose();
            sleepyLine.Dispose();
            faceLine.Dispose();
            outline.Dispose();
            settingsPostWood.Dispose();
            settingsPostEdge.Dispose();
            stubble.Dispose();
            skin.Dispose();
            ochre.Dispose();
            foot.Dispose();
            bill.Dispose();
            fold.Dispose();
            sleeve.Dispose();
            coat.Dispose();
        }
    }
}
