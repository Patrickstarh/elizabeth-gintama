using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace ElizabethDesktopPet
{
    internal sealed class GintokiProfile : IDisposable
    {
        private static readonly int[] SectionSamples = { 64, 66, 65, 76, 52 };
        private static readonly PointF Crest = new PointF(12, -67);
        private static readonly PointF Back = new PointF(-122, 28);
        private static readonly PointF Temple = new PointF(114, 20);
        private static readonly PointF Fringe = new PointF(39, 85);
        private static readonly PointF Nape = new PointF(-101, 82);

        private readonly PointF[] front;
        private readonly PointF[] faceToRight;
        private readonly PointF[] faceToLeft;
        private readonly PointF[] right;
        private readonly PointF[] left;
        private readonly PointF[] blended;
        private readonly GraphicsPath crown = CreateCrownShade();
        private readonly GraphicsPath ends = CreateEndShade();
        private readonly SolidBrush crownPaint = new SolidBrush(Color.Transparent);
        private readonly SolidBrush endPaint = new SolidBrush(Color.Transparent);
        private readonly Pen strand = new Pen(Color.Transparent, 1.65f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
        };

        internal GintokiProfile(GraphicsPath face)
        {
            front = face.PathPoints;
            // Outline landmarks pair the same locks when they travel around the head.
            faceToRight = SampleOutline(face, new[] { new PointF(-125, 37), new PointF(6, -68),
                new PointF(140, 11), new PointF(-8, 86), new PointF(-118, 98) }, 1);
            faceToLeft = SampleOutline(face, new[] { new PointF(-125, 37), new PointF(6, -68),
                new PointF(140, 11), new PointF(102, 93), new PointF(-8, 86) }, 1);
            using (var profile = CreateRightProfile())
            {
                right = SampleOutline(profile, new[] { Back, Crest, Temple, Fringe, Nape }, 1);
                left = SampleOutline(profile, new[] { Temple, Crest, Back, Nape, Fringe }, -1);
            }
            for (int i = 0; i < left.Length; i++)
                left[i].X = -left[i].X;
            blended = new PointF[right.Length];
        }

        internal void ApplyOutline(GraphicsPath path, float turn)
        {
            path.Reset();
            if (turn == 0)
            {
                path.AddBeziers(front);
                path.CloseFigure();
                return;
            }

            PointF[] face = turn > 0 ? faceToRight : faceToLeft;
            PointF[] side = turn > 0 ? right : left;
            float amount = Math.Abs(turn);
            for (int i = 0; i < blended.Length; i++)
                blended[i] = new PointF(face[i].X + amount * (side[i].X - face[i].X),
                                        face[i].Y + amount * (side[i].Y - face[i].Y));
            path.AddPolygon(blended);
        }

        internal void DrawShading(Graphics canvas, float turn)
        {
            float amount = Math.Abs(turn);
            if (amount == 0)
                return;

            GraphicsState state = canvas.Save();
            canvas.ScaleTransform(Math.Sign(turn), 1);
            crownPaint.Color = Color.FromArgb((int)(221 * amount), 130, 153, 175);
            endPaint.Color = Color.FromArgb((int)(128 * amount), 104, 135, 167);
            strand.Color = Color.FromArgb((int)(235 * amount), 58, 72, 87);
            canvas.FillPath(crownPaint, crown);
            canvas.FillPath(endPaint, ends);
            canvas.DrawBezier(strand, -93, -16, -94, 5, -108, 14, -119, 15);
            canvas.DrawBezier(strand, -60, -9, -65, 11, -83, 33, -100, 40);
            canvas.DrawBezier(strand, -36, 0, -36, 24, -51, 46, -65, 58);
            canvas.DrawBezier(strand, -9, 7, -5, 22, -16, 44, -27, 51);
            canvas.DrawBezier(strand, 26, -4, 36, 11, 44, 26, 44, 46);
            canvas.DrawBezier(strand, 57, 5, 70, 16, 78, 32, 80, 51);
            canvas.DrawBezier(strand, 79, 11, 92, 19, 99, 33, 100, 43);
            canvas.Restore(state);
        }

        private static PointF[] SampleOutline(GraphicsPath outline, PointF[] landmarks, int direction)
        {
            PointF[] points;
            using (var flat = (GraphicsPath)outline.Clone())
            {
                flat.Flatten(null, 0.30f);
                points = flat.PathPoints;
            }

            var anchors = new int[landmarks.Length];
            int count = 0;
            for (int i = 0; i < anchors.Length; i++)
            {
                float closest = float.MaxValue;
                for (int point = 0; point < points.Length; point++)
                {
                    float distance = Distance(landmarks[i], points[point]);
                    if (distance >= closest)
                        continue;
                    closest = distance;
                    anchors[i] = point;
                }
                count += SectionSamples[i];
            }

            var samples = new PointF[count];
            int offset = 0;
            for (int i = 0; i < anchors.Length; i++)
            {
                SampleSection(points, anchors[i], anchors[(i + 1) % anchors.Length], direction,
                              samples, offset, SectionSamples[i]);
                offset += SectionSamples[i];
            }
            return samples;
        }

        private static void SampleSection(PointF[] outline, int from, int to, int direction,
                                          PointF[] samples, int offset, int count)
        {
            int length = outline.Length;
            float span = 0;
            for (int point = from; point != to;)
            {
                int next = (point + direction + length) % length;
                span += Distance(outline[point], outline[next]);
                point = next;
            }

            int start = from;
            int end = (start + direction + length) % length;
            float at = 0;
            float segment = Distance(outline[start], outline[end]);
            for (int i = 0; i < count; i++)
            {
                float position = span * i / count;
                while (end != to && (segment == 0 || position > at + segment))
                {
                    at += segment;
                    start = end;
                    end = (end + direction + length) % length;
                    segment = Distance(outline[start], outline[end]);
                }
                float portion = segment > 0 ? (position - at) / segment : 0;
                samples[offset + i] = new PointF(outline[start].X + portion * (outline[end].X - outline[start].X),
                                                  outline[start].Y + portion * (outline[end].Y - outline[start].Y));
            }
        }

        private static float Distance(PointF a, PointF b)
        {
            float x = a.X - b.X;
            float y = a.Y - b.Y;
            return (float)Math.Sqrt(x * x + y * y);
        }

        private static GraphicsPath CreateRightProfile()
        {
            var path = new GraphicsPath();
            path.AddBezier(-122, 28, -115, 27, -109, 22, -104, 17);
            path.AddBezier(-104, 17, -117, 17, -125, 13, -131, 3);
            path.AddBezier(-131, 3, -120, 8, -110, 6, -101, 1);
            path.AddBezier(-101, 1, -96, -8, -92, -15, -84, -19);
            path.AddBezier(-84, -19, -94, -20, -104, -16, -110, -13);
            path.AddBezier(-110, -13, -104, -25, -89, -30, -76, -30);
            path.AddBezier(-76, -30, -83, -36, -87, -43, -87, -49);
            path.AddBezier(-87, -49, -77, -43, -66, -41, -58, -42);
            path.AddBezier(-58, -42, -47, -50, -38, -53, -31, -52);
            path.AddBezier(-31, -52, -34, -61, -31, -68, -26, -72);
            path.AddBezier(-26, -72, -24, -60, -18, -55, -13, -54);
            path.AddBezier(-13, -54, -7, -62, 2, -65, 12, -67);
            path.AddBezier(12, -67, 7, -62, 4, -57, 3, -52);
            path.AddBezier(3, -52, 17, -56, 26, -56, 35, -53);
            path.AddBezier(35, -53, 35, -59, 33, -64, 31, -68);
            path.AddBezier(31, -68, 40, -63, 44, -55, 44, -46);
            path.AddBezier(44, -46, 57, -50, 67, -47, 73, -44);
            path.AddBezier(73, -44, 67, -44, 61, -41, 58, -38);
            path.AddBezier(58, -38, 72, -37, 84, -31, 92, -22);
            path.AddBezier(92, -22, 98, -22, 104, -26, 108, -30);
            path.AddBezier(108, -30, 107, -21, 102, -14, 100, -11);
            path.AddBezier(100, -11, 104, -7, 107, -3, 110, 2);
            path.AddBezier(110, 2, 114, 2, 117, 0, 120, -3);
            path.AddBezier(120, -3, 119, 5, 115, 13, 114, 20);
            path.AddBezier(114, 20, 116, 29, 114, 41, 108, 52);
            path.AddBezier(108, 52, 107, 44, 104, 37, 100, 33);
            path.AddBezier(100, 33, 100, 45, 97, 57, 91, 65);
            path.AddBezier(91, 65, 91, 53, 87, 48, 83, 43);
            path.AddBezier(83, 43, 83, 54, 80, 65, 75, 71);
            path.AddBezier(75, 71, 75, 57, 70, 47, 64, 42);
            path.AddBezier(64, 42, 60, 59, 52, 76, 39, 85);
            path.AddBezier(39, 85, 43, 75, 45, 61, 43, 55);
            path.AddBezier(43, 55, 36, 63, 31, 66, 28, 67);
            path.AddBezier(28, 67, 29, 59, 27, 50, 23, 43);
            path.AddBezier(23, 43, 18, 56, 8, 65, -1, 71);
            path.AddBezier(-1, 71, 0, 59, -2, 53, -5, 47);
            path.AddBezier(-5, 47, -13, 64, -27, 75, -40, 81);
            path.AddBezier(-40, 81, -36, 72, -35, 65, -37, 59);
            path.AddBezier(-37, 59, -49, 71, -60, 81, -70, 85);
            path.AddBezier(-70, 85, -68, 77, -68, 72, -69, 68);
            path.AddBezier(-69, 68, -79, 77, -88, 82, -96, 86);
            path.AddBezier(-96, 86, -91, 79, -91, 72, -92, 67);
            path.AddBezier(-92, 67, -96, 73, -99, 79, -101, 82);
            path.AddBezier(-101, 82, -110, 76, -113, 68, -113, 61);
            path.AddBezier(-113, 61, -116, 65, -119, 67, -124, 69);
            path.AddBezier(-124, 69, -120, 62, -118, 54, -118, 47);
            path.AddBezier(-118, 47, -123, 50, -127, 51, -132, 51);
            path.AddBezier(-132, 51, -124, 46, -120, 37, -117, 32);
            path.AddBezier(-117, 32, -119, 31, -121, 30, -122, 28);
            path.CloseFigure();
            return path;
        }

        private static GraphicsPath CreateCrownShade()
        {
            var path = new GraphicsPath();
            path.AddPolygon(new[] { new Point(-146,-90), new Point(132,-90), new Point(132,23),
                new Point(104,11), new Point(108,28), new Point(80,7), new Point(82,23), new Point(59,-3),
                new Point(63,17), new Point(37,-8), new Point(35,14), new Point(16,-7), new Point(10,17),
                new Point(-7,0), new Point(-23,21), new Point(-21,5), new Point(-54,25), new Point(-47,5),
                new Point(-80,28), new Point(-72,10), new Point(-109,29), new Point(-101,17), new Point(-146,36) });
            return path;
        }

        private static GraphicsPath CreateEndShade()
        {
            var path = new GraphicsPath();
            path.AddPolygon(new[] { new Point(-144,66), new Point(-119,54), new Point(-122,69),
                new Point(-96,54), new Point(-100,71), new Point(-76,54), new Point(-80,72), new Point(-51,54),
                new Point(-54,71), new Point(-24,51), new Point(-27,70), new Point(1,50), new Point(-4,65),
                new Point(27,44), new Point(24,63), new Point(48,45), new Point(50,59), new Point(70,43),
                new Point(77,55), new Point(94,40), new Point(127,54), new Point(128,112), new Point(-144,112) });
            return path;
        }

        public void Dispose()
        {
            strand.Dispose();
            endPaint.Dispose();
            crownPaint.Dispose();
            ends.Dispose();
            crown.Dispose();
        }
    }
}
