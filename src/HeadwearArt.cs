using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace ElizabethDesktopPet
{
    internal enum Headwear { None, Gintoki, Kagura, Beret, Katsura }

    internal sealed class HeadwearArt : IDisposable
    {
        private static readonly PointF[] StrandLines =
        {
            new PointF(-93,20), new PointF(-106,31), new PointF(-103,38), new PointF(-115,46),
            new PointF(-64,21), new PointF(-69,35), new PointF(-83,48), new PointF(-95,59),
            new PointF(-38,13), new PointF(-46,34), new PointF(-61,47), new PointF(-77,61),
            new PointF(12,17), new PointF(15,32), new PointF(9,47), new PointF(4,57),
            new PointF(20,15), new PointF(21,31), new PointF(14,48), new PointF(8,55),
            new PointF(46,19), new PointF(54,28), new PointF(62,38), new PointF(66,48),
            new PointF(70,13), new PointF(72,25), new PointF(73,34), new PointF(72,44),
            new PointF(88,34), new PointF(92,48), new PointF(95,60), new PointF(94,69),
        };
        private readonly GraphicsPath silverHair = CreateSilverHair();
        private readonly GraphicsPath hairShade = CreateHairShade();
        private readonly GraphicsPath hairStrands = new GraphicsPath();
        private GintokiProfile gintokiProfile;
        private KatsuraHair katsuraHair;
        private float preparedTurn = float.NaN;
        private readonly GraphicsPath bun = CreateBun();
        private readonly GraphicsPath tassel = CreateTassel();
        private readonly GraphicsPath beret = CreateBeret();
        private readonly GraphicsPath beretTop = CreateBeretTop();
        private readonly Matrix part = new Matrix();
        private readonly Matrix tasselFrame = new Matrix();
        private readonly Matrix maskFrame = new Matrix();
        private readonly GraphicsPath mask = new GraphicsPath();
        private readonly PointF[] tasselRoot = new PointF[1];
        private readonly LinearGradientBrush silver = new LinearGradientBrush(new Point(0, -54), new Point(0, 83),
            Color.FromArgb(248, 252, 255), Color.FromArgb(172, 201, 229));
        private readonly LinearGradientBrush bunCloth = new LinearGradientBrush(new Point(-15, -24), new Point(16, 26),
            Color.FromArgb(72, 70, 67), Color.FromArgb(39, 38, 44));
        private readonly LinearGradientBrush felt = new LinearGradientBrush(new Point(-27, -27), new Point(26, 17),
            Color.FromArgb(177, 88, 79), Color.FromArgb(154, 70, 64));
        private readonly SolidBrush blueShade = new SolidBrush(Color.FromArgb(144, 173, 205));
        private readonly SolidBrush ribbon = new SolidBrush(Color.FromArgb(185, 176, 189));
        private readonly SolidBrush brim = new SolidBrush(Color.FromArgb(111, 54, 52));
        private readonly Pen outline = new Pen(ElizabethArt.Ink, 2.35f) { LineJoin = LineJoin.Round };
        private readonly Pen silverLine = Stroke(Color.FromArgb(57, 69, 83), 1.7f);
        private readonly Pen frontStrand = Stroke(Color.FromArgb(57, 69, 83), 1.7f);
        private readonly Pen gold = Stroke(Color.FromArgb(207, 174, 91), 3.5f);
        private readonly Pen goldLight = Stroke(Color.FromArgb(238, 209, 138), 1.3f);
        private readonly Pen stitch = Stroke(Color.FromArgb(98, 47, 45), 1.45f);
        private readonly Pen brushRim = Stroke(Color.FromArgb(65, 56, 46), 6.1f);
        private readonly Pen brushWood = Stroke(Color.FromArgb(170, 135, 75), 3.2f);
        private readonly Pen brushMetal = Stroke(Color.FromArgb(91, 91, 89), 4.4f);
        private readonly Pen brushTip = Stroke(Color.FromArgb(229, 192, 84), 4f);

        internal HeadwearArt()
        {
            for (int i = 0; i < StrandLines.Length; i += 4)
            {
                hairStrands.StartFigure();
                hairStrands.AddBezier(StrandLines[i], StrandLines[i + 1], StrandLines[i + 2], StrandLines[i + 3]);
            }
        }

        private KatsuraHair Katsura { get { return katsuraHair ?? (katsuraHair = new KatsuraHair()); } }

        private static Pen Stroke(Color color, float width)
        {
            return new Pen(color, width) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        }

        internal static float UmbrellaClearance(Headwear style, float sway = 0)
        {
            float extra = 9 * Math.Abs(sway);
            switch (style)
            {
                case Headwear.Gintoki: return 52 + extra;
                case Headwear.Katsura: return 22 + extra;
                case Headwear.Kagura: return 5 + extra;
                case Headwear.Beret: return 6 + extra;
                default: return 0;
            }
        }

        internal void Draw(Graphics canvas, Pose pose)
        {
            if (pose.Headwear == Headwear.Katsura)
            {
                Katsura.DrawFront(canvas, pose);
                return;
            }

            if (pose.Headwear == Headwear.Kagura)
            {
                int farSide = pose.Turn < 0 ? -1 : 1;
                DrawBun(canvas, pose, farSide);
                DrawBun(canvas, pose, -farSide);
                return;
            }

            GraphicsState saved = canvas.Save();
            Place(pose, 0);
            canvas.MultiplyTransform(part);
            if (pose.Headwear == Headwear.Gintoki)
            {
                PrepareHair(pose.Turn);
                canvas.FillPath(silver, silverHair);
                GraphicsState inside = canvas.Save();
                canvas.SetClip(silverHair, CombineMode.Intersect);
                int front = (int)(255 * (1 - Math.Abs(pose.Turn)));
                if (front > 0)
                {
                    blueShade.Color = Color.FromArgb(front, 144, 173, 205);
                    frontStrand.Color = Color.FromArgb(front, 57, 69, 83);
                    canvas.FillPath(blueShade, hairShade);
                    canvas.DrawPath(frontStrand, hairStrands);
                }
                gintokiProfile.DrawShading(canvas, pose.Turn);
                canvas.Restore(inside);
                canvas.DrawPath(outline, silverHair);
            }
            else
            {
                canvas.FillPath(brim, beret);
                canvas.FillPath(felt, beretTop);
                canvas.DrawPath(outline, beret);
                canvas.DrawBezier(stitch, -46, 8, -26, 23, 31, 21, 51, 6);
                canvas.DrawEllipse(stitch, -11, -22, 8, 6);
            }
            canvas.Restore(saved);
        }

        internal void DrawBehindCoat(Graphics canvas, Pose pose)
        {
            DrawBun(canvas, pose, pose.Turn < 0 ? -1 : 1, true);
        }

        internal void DrawKatsuraCurtain(Graphics canvas, Pose pose, GraphicsPath sleeves)
        {
            Katsura.DrawCurtain(canvas, pose, sleeves);
        }

        internal void ClipBehindKatsuraCurtain(Graphics canvas)
        {
            Katsura.ClipBehindCurtain(canvas);
        }

        private void PrepareHair(float turn)
        {
            if (preparedTurn == turn)
                return;

            if (gintokiProfile == null)
                gintokiProfile = new GintokiProfile(silverHair);
            gintokiProfile.ApplyOutline(silverHair, turn);
            preparedTurn = turn;
        }

        private void DrawBun(Graphics canvas, Pose pose, int side, bool behindCoat = false)
        {
            float exposure = BunExposure(pose, side);
            if (behindCoat ? exposure == 1 : exposure == 0)
                return;

            Place(pose, side);
            if (!behindCoat)
            {
                PlaceTassel(pose, side, exposure);
                GraphicsState ribbonState = canvas.Save();
                canvas.MultiplyTransform(tasselFrame);
                canvas.FillPath(ribbon, tassel);
                canvas.DrawPath(outline, tassel);
                canvas.DrawLine(silverLine, 0, 11, 0, 31);
                canvas.Restore(ribbonState);
            }

            GraphicsState saved = canvas.Save();
            canvas.MultiplyTransform(part);
            if (!behindCoat && exposure < 1)
                canvas.IntersectClip(new RectangleF(-31, -34, 56 * exposure, 69));
            canvas.FillPath(bunCloth, bun);
            canvas.DrawPath(outline, bun);
            canvas.DrawBezier(gold, 13, -27, 20, -14, 10, 14, 6, 29);
            canvas.DrawBezier(gold, -20, -2, -18, 18, 4, 13, 12, -5);
            canvas.DrawBezier(goldLight, -16, -16, -11, -22, -7, -23, -2, -24);
            canvas.Restore(saved);
        }

        private static float BunExposure(Pose pose, int side)
        {
            return 1 - SmoothStep((side * pose.Turn - 0.12f) / 0.43f);
        }

        private static float SmoothStep(float value)
        {
            value = Math.Max(0, Math.Min(1, value));
            return value * value * (3 - 2 * value);
        }

        private void Place(Pose pose, int side)
        {
            part.Reset();
            if (side != 0)
            {
                float near = Math.Max(0, -side * pose.Turn);
                float far = Math.Max(0, side * pose.Turn);
                float exposure = BunExposure(pose, side);
                float tilt;
                PointF contact = CoatOutline.CrownContact(side, 0.90f + 0.055f * far, 5 * pose.Turn, out tilt);
                float inset = 10 + 30 * near + 3 * far + 6 * (1 - exposure) - 6.8f * SmoothStep((far - 0.66f) / 0.34f);
                part.Translate(contact.X - side * inset, contact.Y + 3 * near);
                part.Rotate(tilt - 1.7f * pose.HeadwearSwing);
                part.Scale(-side * (0.75f + 0.18f * near - 0.39f * far), 0.98f - 0.14f * far);
                part.Translate(-13, 0);
            }
            else if (pose.Headwear == Headwear.Beret)
            {
                part.Translate(106 + 24 * pose.Turn, 6 + pose.HeadwearBounce);
                part.Rotate(-27 + 4 * pose.Turn - 1.8f * pose.HeadwearSwing);
                part.Scale(1 - 0.10f * Math.Abs(pose.Turn), 1);
            }
            else
            {
                part.Translate(155 + 5 * pose.Turn, -12);
                part.Rotate(2.5f * pose.Turn);
                if (pose.HeadwearSwing != 0 || pose.HeadwearBounce != 0)
                {
                    part.Translate(0, -34);
                    part.Shear(0.10f * pose.HeadwearSwing, 0);
                    part.Scale(1, 1 + 0.035f * pose.HeadwearBounce);
                    part.Translate(0, 34);
                }
            }
        }

        private void PlaceTassel(Pose pose, int side, float exposure)
        {
            // Rotate the cap against the head, while the fabric still hangs from its outside edge.
            tasselRoot[0] = new PointF(-21, 12);
            part.TransformPoints(tasselRoot);
            tasselFrame.Reset();
            tasselFrame.Translate(tasselRoot[0].X, tasselRoot[0].Y);
            tasselFrame.Rotate(-pose.Tilt + 3 * pose.Turn - 5 * side - 24 * pose.HeadwearSwing + 5 * side * pose.HeadwearBounce);
            tasselFrame.Scale(-side * exposure, 0.18f + 0.82f * exposure);
        }

        internal void DrawMouthBrush(Graphics canvas)
        {
            canvas.DrawLine(brushRim, 90, 111, 220, 106);
            canvas.DrawLine(brushWood, 91, 111, 219, 106);
            canvas.DrawLine(brushMetal, 90, 111, 99, 110.6f);
            canvas.DrawLine(brushMetal, 213, 106.3f, 225, 105.8f);
            canvas.DrawLine(brushTip, 84, 111.2f, 89, 111);
        }

        internal void ExcludeFromRain(Region visibleRain, Matrix model, Pose pose)
        {
            if (pose.Headwear == Headwear.Katsura)
            {
                Katsura.ExcludeFromRain(visibleRain, model, pose);
                return;
            }

            if (pose.Headwear == Headwear.Kagura)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Place(pose, side);
                    PlaceMask(model, part);
                    Exclude(visibleRain, bun);
                    float exposure = BunExposure(pose, side);
                    if (exposure > 0)
                    {
                        PlaceTassel(pose, side, exposure);
                        PlaceMask(model, tasselFrame);
                        Exclude(visibleRain, tassel);
                    }
                }
            }
            else
            {
                Place(pose, 0);
                PlaceMask(model, part);
                if (pose.Headwear == Headwear.Gintoki)
                    PrepareHair(pose.Turn);
                Exclude(visibleRain, pose.Headwear == Headwear.Gintoki ? silverHair : beret);
            }
        }

        private void PlaceMask(Matrix model, Matrix decoration)
        {
            maskFrame.Reset();
            maskFrame.Multiply(model);
            maskFrame.Multiply(decoration);
        }

        private void Exclude(Region visibleRain, GraphicsPath silhouette)
        {
            mask.Reset();
            mask.AddPath(silhouette, false);
            mask.Transform(maskFrame);
            visibleRain.Exclude(mask);
        }

        private static GraphicsPath CreateSilverHair()
        {
            var path = new GraphicsPath();
            path.AddBezier(-125, 37, -111, 36, -103, 26, -99, 18);
            path.AddBezier(-99, 18, -112, 17, -121, 5, -124, -4);
            path.AddBezier(-124, -4, -115, 2, -104, 2, -96, 1);
            path.AddBezier(-96, 1, -91, -8, -83, -16, -73, -20);
            path.AddBezier(-73, -20, -85, -21, -97, -17, -106, -13);
            path.AddBezier(-106, -13, -99, -24, -85, -29, -72, -30);
            path.AddBezier(-72, -30, -83, -38, -85, -49, -83, -56);
            path.AddBezier(-83, -56, -77, -47, -73, -45, -63, -42);
            path.AddBezier(-63, -42, -51, -48, -38, -49, -29, -48);
            path.AddBezier(-29, -48, -37, -56, -48, -59, -53, -59);
            path.AddBezier(-53, -59, -39, -62, -25, -58, -16, -53);
            path.AddBezier(-16, -53, -10, -61, -1, -66, 6, -68);
            path.AddBezier(6, -68, 0, -63, -4, -55, -4, -51);
            path.AddBezier(-4, -51, 6, -59, 18, -65, 29, -65);
            path.AddBezier(29, -65, 21, -59, 17, -55, 14, -50);
            path.AddBezier(14, -50, 29, -56, 46, -56, 55, -52);
            path.AddBezier(55, -52, 47, -52, 40, -49, 35, -47);
            path.AddBezier(35, -47, 54, -47, 65, -40, 71, -37);
            path.AddBezier(71, -37, 81, -40, 87, -47, 93, -54);
            path.AddBezier(93, -54, 94, -44, 92, -34, 87, -26);
            path.AddBezier(87, -26, 94, -22, 103, -13, 108, -6);
            path.AddBezier(108, -6, 117, -6, 123, -9, 128, -13);
            path.AddBezier(128, -13, 126, -3, 117, 3, 111, 6);
            path.AddBezier(111, 6, 114, 13, 118, 18, 125, 22);
            path.AddBezier(125, 22, 133, 18, 136, 14, 140, 11);
            path.AddBezier(140, 11, 140, 27, 127, 39, 120, 42);
            path.AddBezier(120, 42, 123, 48, 128, 57, 127, 65);
            path.AddBezier(127, 65, 124, 61, 118, 55, 113, 52);
            path.AddBezier(113, 52, 119, 66, 124, 73, 135, 78);
            path.AddBezier(135, 78, 125, 83, 117, 81, 109, 75);
            path.AddBezier(109, 75, 108, 84, 105, 90, 102, 93);
            path.AddBezier(102, 93, 100, 81, 98, 72, 96, 66);
            path.AddBezier(96, 66, 93, 76, 88, 86, 84, 91);
            path.AddBezier(84, 91, 84, 73, 81, 59, 79, 51);
            path.AddBezier(79, 51, 74, 58, 69, 63, 64, 66);
            path.AddBezier(64, 66, 64, 58, 59, 49, 55, 42);
            path.AddBezier(55, 42, 54, 51, 50, 56, 46, 60);
            path.AddBezier(46, 60, 47, 52, 43, 45, 39, 39);
            path.AddBezier(39, 39, 27, 60, 9, 78, -8, 86);
            path.AddBezier(-8, 86, 1, 72, 8, 56, 11, 47);
            path.AddBezier(11, 47, 4, 58, -3, 65, -10, 70);
            path.AddBezier(-10, 70, -8, 63, -8, 55, -9, 49);
            path.AddBezier(-9, 49, -15, 56, -23, 60, -30, 63);
            path.AddBezier(-30, 63, -28, 55, -28, 49, -29, 45);
            path.AddBezier(-29, 45, -40, 56, -50, 63, -61, 74);
            path.AddBezier(-61, 74, -63, 67, -63, 57, -62, 51);
            path.AddBezier(-62, 51, -67, 60, -74, 67, -76, 73);
            path.AddBezier(-76, 73, -87, 76, -88, 70, -91, 66);
            path.AddBezier(-91, 66, -93, 78, -92, 85, -89, 91);
            path.AddBezier(-89, 91, -99, 87, -103, 80, -106, 76);
            path.AddBezier(-106, 76, -108, 85, -112, 92, -118, 98);
            path.AddBezier(-118, 98, -118, 89, -118, 83, -117, 77);
            path.AddBezier(-117, 77, -122, 80, -126, 81, -132, 81);
            path.AddBezier(-132, 81, -123, 70, -117, 62, -114, 54);
            path.AddBezier(-114, 54, -120, 55, -125, 54, -131, 51);
            path.AddBezier(-131, 51, -122, 49, -115, 46, -110, 42);
            path.AddBezier(-110, 42, -116, 42, -121, 40, -125, 37);
            path.CloseFigure();
            return path;
        }

        private static GraphicsPath CreateHairShade()
        {
            var path = new GraphicsPath();
            path.AddLines(new[]
            {
                new Point(-146, 50), new Point(-104, 31), new Point(-115, 55), new Point(-74, 26),
                new Point(-86, 53), new Point(-45, 19), new Point(-57, 49), new Point(-25, 21),
                new Point(-32, 46), new Point(1, 19), new Point(-9, 53), new Point(17, 31),
                new Point(23, 10), new Point(29, 41), new Point(46, 24), new Point(47, 43),
                new Point(62, 32), new Point(75, 43), new Point(72, 22), new Point(92, 41),
                new Point(96, 29), new Point(113, 53), new Point(142, 44), new Point(146, 106), new Point(-146, 106),
            });
            path.CloseFigure();
            return path;
        }

        private static GraphicsPath CreateBun()
        {
            var path = new GraphicsPath();
            path.AddBezier(14, -29, 21, -27, 21, -17, 19, -8);
            path.AddBezier(19, -8, 17, 4, 15, 17, 8, 29);
            path.AddBezier(8, 29, -5, 28, -16, 24, -23, 13);
            path.AddBezier(-23, 13, -28, 4, -27, -8, -21, -15);
            path.AddBezier(-21, -15, -16, -22, -4, -31, 14, -29);
            path.CloseFigure();
            return path;
        }

        private static GraphicsPath CreateTassel()
        {
            var path = new GraphicsPath();
            path.AddBezier(4, 0, 4, 11, 6, 27, 5, 36);
            path.AddBezier(5, 36, 2, 35, 0, 36, -2, 34);
            path.AddBezier(-2, 34, -3, 24, -2, 11, -4, 1);
            path.AddBezier(-4, 1, -4, -4, 1, -6, 4, 0);
            path.CloseFigure();
            return path;
        }

        private static GraphicsPath CreateBeret()
        {
            var path = new GraphicsPath();
            path.AddBezier(-55, 2, -55, -14, -30, -26, -2, -26);
            path.AddBezier(-2, -26, 29, -26, 56, -14, 55, 2);
            path.AddBezier(55, 2, 54, 18, 29, 24, 2, 24);
            path.AddBezier(2, 24, -26, 24, -55, 20, -55, 2);
            path.CloseFigure();
            return path;
        }

        private static GraphicsPath CreateBeretTop()
        {
            var path = new GraphicsPath();
            path.AddBezier(-54, 1, -53, -14, -29, -25, -2, -25);
            path.AddBezier(-2, -25, 29, -25, 54, -14, 54, 1);
            path.AddBezier(54, 1, 52, 10, 30, 16, 1, 16);
            path.AddBezier(1, 16, -24, 17, -52, 12, -54, 1);
            path.CloseFigure();
            return path;
        }

        public void Dispose()
        {
            brushTip.Dispose();
            brushMetal.Dispose();
            brushWood.Dispose();
            brushRim.Dispose();
            stitch.Dispose();
            goldLight.Dispose();
            gold.Dispose();
            frontStrand.Dispose();
            silverLine.Dispose();
            outline.Dispose();
            brim.Dispose();
            ribbon.Dispose();
            blueShade.Dispose();
            felt.Dispose();
            bunCloth.Dispose();
            silver.Dispose();
            mask.Dispose();
            maskFrame.Dispose();
            tasselFrame.Dispose();
            part.Dispose();
            beretTop.Dispose();
            beret.Dispose();
            tassel.Dispose();
            bun.Dispose();
            hairStrands.Dispose();
            hairShade.Dispose();
            silverHair.Dispose();
            if (gintokiProfile != null)
                gintokiProfile.Dispose();
            if (katsuraHair != null)
                katsuraHair.Dispose();
        }
    }
}
