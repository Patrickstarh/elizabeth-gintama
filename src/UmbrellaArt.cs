using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace ElizabethDesktopPet
{
    internal sealed class UmbrellaArt : IDisposable
    {
        private const float WristX = 47;
        private const float WristY = 149;
        private const float TipX = 175;
        private const float TipY = -173;
        private const float ReferenceScale = 0.58f;
        private const float CanopyWidthScale = 1.06f;
        private const float CostumeScale = 1.06f;
        private static readonly PointF LowerTip = new PointF(628, 382);
        private static readonly PointF UpperTip = new PointF(593, 367);
        private readonly GraphicsPath canopy = CreateCanopy();
        private readonly GraphicsPath undersideShape = CreateUnderside();
        private readonly GraphicsPath rightPanel = CreateRightPanel();
        private readonly GraphicsPath hook = CreateHook();
        private readonly GraphicsPath grip = CreateGrip();
        private readonly Matrix referenceFrame = new Matrix();
        private readonly Matrix wristFrame = new Matrix();
        private readonly LinearGradientBrush fabric = new LinearGradientBrush(new Point(142, 53), new Point(659, 403),
            Color.FromArgb(249, 111, 124), Color.FromArgb(191, 42, 71));
        private readonly SolidBrush underside = new SolidBrush(Color.FromArgb(145, 59, 77));
        private readonly SolidBrush panelShade = new SolidBrush(Color.FromArgb(48, 110, 22, 46));
        private readonly Pen trim = new Pen(Color.FromArgb(59, 25, 34), 5.3f) { LineJoin = LineJoin.Round };
        private readonly Pen ribs = new Pen(Color.FromArgb(214, 102, 33, 49), 4f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        private readonly Pen glint = new Pen(Color.FromArgb(100, 255, 199, 201), 5f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        private readonly Pen shaftOutline = new Pen(ElizabethArt.Ink, 7.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        private readonly Pen shaft = new Pen(Color.FromArgb(183, 190, 202), 4.3f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        private readonly Pen handleOutline = new Pen(Color.FromArgb(81, 35, 50), 12f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        private readonly Pen handle = new Pen(Color.FromArgb(225, 126, 147), 7.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        private readonly SolidBrush fingers = new SolidBrush(Color.FromArgb(247, 249, 253));
        private readonly Pen fingerLine = new Pen(Color.FromArgb(80, 76, 85), 1.65f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        private float clearance = float.NaN;
        private bool enlargedCanopy;

        internal static float GripX(Pose pose)
        {
            if (pose.Headwear != Headwear.Katsura)
                return WristX;
            return 155 - 108 * (float)Math.Cos(pose.KatsuraYaw) + 123 * (float)Math.Sin(pose.KatsuraYaw);
        }

        internal static float GripY(Pose pose) { return WristY + 4 * pose.Sway; }

        internal void SetPose(Pose pose)
        {
            PlaceWrist(wristFrame, pose);
            float height = HeadwearArt.UmbrellaClearance(pose.Headwear, pose.Sway);
            bool enlarged = pose.Headwear != Headwear.None;
            if (clearance == height && enlargedCanopy == enlarged)
                return;

            clearance = height;
            enlargedCanopy = enlarged;
            referenceFrame.Reset();
            PlaceCanopy(referenceFrame, clearance, enlargedCanopy);
        }

        internal void DrawShaft(Graphics canvas)
        {
            GraphicsState frame = canvas.Save();
            canvas.MultiplyTransform(wristFrame);
            canvas.DrawLine(shaftOutline, TipX, TipY - clearance, WristX, WristY);
            canvas.DrawLine(shaft, TipX, TipY - clearance, WristX, WristY);
            canvas.Restore(frame);
        }

        internal void DrawCanopy(Graphics canvas)
        {
            GraphicsState frame = canvas.Save();
            canvas.MultiplyTransform(wristFrame);
            canvas.MultiplyTransform(referenceFrame);
            canvas.FillPath(underside, undersideShape);
            canvas.DrawPath(trim, undersideShape);
            canvas.FillPath(fabric, canopy);
            GraphicsState surface = canvas.Save();
            canvas.SetClip(canopy);
            canvas.FillPath(panelShade, rightPanel);
            canvas.DrawBezier(ribs, 467, 97, 404, 64, 276, 129, 185, 217);
            canvas.DrawBezier(ribs, 467, 97, 400, 119, 341, 218, 307, 271);
            canvas.DrawBezier(ribs, 467, 97, 490, 158, 536, 276, 496, 351);
            canvas.DrawBezier(ribs, 546, 145, 585, 195, 608, 288, 593, 367);
            canvas.DrawBezier(glint, 175, 177, 220, 124, 287, 94, 331, 89);
            canvas.Restore(surface);
            canvas.DrawPath(trim, canopy);
            canvas.Restore(frame);
        }

        private static GraphicsPath CreateUnderside()
        {
            var folds = new GraphicsPath();
            folds.AddBezier(232, 205, 246, 213, 253, 225, 261, 245);
            folds.AddBezier(261, 245, 275, 241, 285, 244, 295, 252);
            folds.AddLine(295, 252, 288, 218);
            folds.CloseFigure();
            folds.StartFigure();
            folds.AddBezier(392, 281, 401, 293, 409, 302, 412, 312);
            folds.AddBezier(412, 312, 434, 310, 452, 312, 475, 323);
            folds.AddLine(475, 323, 458, 292);
            folds.CloseFigure();
            folds.StartFigure();
            folds.AddBezier(548, 328, 552, 334, 557, 342, 558, 347);
            folds.AddBezier(558, 347, 566, 342, 576, 342, 581, 346);
            folds.AddLine(581, 346, 570, 327);
            folds.CloseFigure();
            return folds;
        }

        private static GraphicsPath CreateRightPanel()
        {
            var panel = new GraphicsPath();
            panel.AddBezier(546, 145, 600, 187, 637, 252, 636, 328);
            panel.AddBezier(636, 328, 637, 350, 634, 370, 628, 382);
            panel.AddBezier(628, 382, 613, 365, 606, 364, 593, 367);
            panel.AddBezier(593, 367, 608, 288, 585, 195, 546, 145);
            panel.CloseFigure();
            return panel;
        }

        internal void DrawHandle(Graphics canvas)
        {
            GraphicsState frame = canvas.Save();
            canvas.MultiplyTransform(wristFrame);
            float slope = (TipX - WristX) / (WristY - TipY + clearance);
            canvas.DrawLine(shaftOutline, WristX + 14 * slope, WristY - 14, WristX, WristY);
            canvas.DrawLine(shaft, WristX + 14 * slope, WristY - 14, WristX, WristY);
            canvas.DrawPath(handleOutline, hook);
            canvas.DrawPath(handle, hook);
            canvas.FillPath(fingers, grip);
            canvas.DrawBezier(fingerLine, 51, 144, 57, 145, 57, 151, 53, 155);
            canvas.DrawBezier(fingerLine, 53, 155, 49, 160, 42, 161, 38, 157);
            canvas.Restore(frame);
        }

        private static GraphicsPath CreateHook()
        {
            var path = new GraphicsPath();
            path.AddBezier(WristX, WristY, 43, 159, 40, 172, 51, 174);
            path.AddBezier(51, 174, 58, 175, 62, 170, 64, 165);
            return path;
        }

        private static GraphicsPath CreateGrip()
        {
            var path = new GraphicsPath();
            path.AddBezier(38, 150, 41, 145, 46, 142, 51, 144);
            path.AddBezier(51, 144, 57, 145, 57, 151, 53, 155);
            path.AddBezier(53, 155, 49, 160, 42, 161, 38, 157);
            path.CloseFigure();
            return path;
        }

        internal static void GetRunoffTips(Matrix canopyFrame, PointF[] tips)
        {
            tips[0] = LowerTip;
            tips[1] = UpperTip;
            canopyFrame.TransformPoints(tips);
        }

        internal static void PlaceWrist(Matrix frame, Pose pose)
        {
            frame.Reset();
            float step = pose.Stride * (float)Math.Sin(pose.StepPhase * 2 * Math.PI);
            float x = GripX(pose);
            frame.Translate(x, GripY(pose));
            if (pose.Headwear == Headwear.Katsura)
            {
                // Keep the rigid shaft aimed over the crown as the hand turns.
                float height = WristY - TipY + HeadwearArt.UmbrellaClearance(pose.Headwear, pose.Sway);
                double dx = TipX - WristX;
                double length = Math.Sqrt(dx * dx + height * height);
                double crownX = TipX + 46 * Math.Max(0, Math.Sin(pose.KatsuraYaw));
                double target = Math.Asin((crownX - x) / length);
                frame.Rotate((float)((target - Math.Atan2(dx, height)) * 180 / Math.PI));
            }
            float shake = 7 * (float)(Math.Sin(Math.PI * pose.UmbrellaShake) * Math.Sin(5 * Math.PI * pose.UmbrellaShake));
            frame.Rotate(1.5f * pose.BodyTurn + 4 * pose.Sway + (pose.Running ? 1.6f : 0.8f) * step + shake);
            frame.Translate(-WristX, -WristY);
        }

        internal static void PlaceCanopy(Matrix frame, float clearance, bool enlarged)
        {
            // The reference tip and the end of the metal shaft use the same anchor.
            frame.Translate(TipX, TipY - clearance);
            float scale = ReferenceScale * (enlarged ? CostumeScale : 1);
            frame.Scale(CanopyWidthScale * scale, scale);
            frame.Translate(-480, -70);
        }

        internal static GraphicsPath CreateCanopy()
        {
            var path = new GraphicsPath();
            path.AddBezier(158, 188, 203, 137, 273, 77, 352, 77);
            path.AddBezier(352, 77, 394, 74, 434, 82, 467, 97);
            path.AddBezier(467, 97, 498, 110, 523, 126, 546, 145);
            path.AddBezier(546, 145, 600, 187, 637, 252, 636, 328);
            path.AddBezier(636, 328, 637, 350, 634, 370, LowerTip.X, LowerTip.Y);
            path.AddBezier(LowerTip.X, LowerTip.Y, 613, 365, 606, 364, UpperTip.X, UpperTip.Y);
            path.AddBezier(593, 367, 573, 336, 532, 318, 496, 351);
            path.AddBezier(496, 351, 480, 317, 438, 296, 395, 287);
            path.AddBezier(395, 287, 357, 277, 332, 281, 309, 287);
            path.AddBezier(309, 287, 307, 252, 279, 212, 241, 212);
            path.AddBezier(241, 212, 218, 209, 198, 214, 185, 217);
            path.AddBezier(185, 217, 181, 202, 173, 191, 158, 188);
            path.CloseFigure();
            return path;
        }

        public void Dispose()
        {
            wristFrame.Dispose();
            referenceFrame.Dispose();
            grip.Dispose();
            hook.Dispose();
            rightPanel.Dispose();
            undersideShape.Dispose();
            fingerLine.Dispose();
            fingers.Dispose();
            handle.Dispose();
            handleOutline.Dispose();
            shaft.Dispose();
            shaftOutline.Dispose();
            glint.Dispose();
            ribs.Dispose();
            trim.Dispose();
            panelShade.Dispose();
            underside.Dispose();
            fabric.Dispose();
            canopy.Dispose();
        }
    }
}
