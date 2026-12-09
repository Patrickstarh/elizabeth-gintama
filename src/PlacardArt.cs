using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace ElizabethDesktopPet
{
    internal enum PlacardLanguage
    {
        Japanese,
        Chinese,
        English,
    }

    internal sealed class PlacardArt : IDisposable
    {
        private const int LetteringWidth = 500;
        private const int LetteringHeight = 400;
        private static readonly string[] OriginalLettering = { "233", "232", "025", "058", "123", "233.Pimple", "Benizakura" };
        private static readonly Color Paper = Color.FromArgb(233, 233, 233);
        private static readonly Color Rim = Color.FromArgb(156, 173, 181);
        private static readonly Message[] Messages =
        {
            new Message("我在这儿。", "I'm here."),
            new Message("找桂先生？", "Seen\nKatsura?"),
            new Message("一起散步？", "Let's go\nfor a walk."),
            new Message("收到。", "Got it."),
            new Message("等等我！", "Wait for me!"),
            new Message("慢慢来。", "Take your\ntime."),
            new Message("今天辛苦了。", "Good work\ntoday."),
            new Message("先歇一会儿。", "Break time."),
            new Message("借过一下。", "Coming\nthrough."),
            new Message("你在看我吗？", "Looking\nat me?"),
            new Message("这边走。", "This way."),
            new Message("待会儿见。", "See you\nlater."),
        };
        private static readonly Message Morning = new Message(
            "早上好。\n桂先生，起床了吗？", "Morning.\nKatsura, you up?", "おはよう。\n桂さん、朝です。");
        private static readonly Message KatsuraMorning = new Message(
            "早上好。\n我是桂！", "Morning!\nKatsura here.", "おはよう。\n桂だ！");
        private static readonly Message Noon = new Message(
            "中午好。\n来碗荞麦面？", "Lunch break.\nSoba, anyone?", "お昼です。\nそば、どうぞ。");
        private static readonly Message Afternoon = new Message(
            "下午好。\n要不要散个步？", "Good afternoon.\nFancy a stroll?", "こんにちは。\n散歩します？");
        private static readonly Message Evening = new Message(
            "晚上好。\n今天也辛苦了。", "Good evening.\nLong day, huh?", "こんばんは。\nお疲れさま。");
        private static readonly Message LateNight = new Message(
            "还没睡？\n夜巡交给我吧。", "Still up?\nI'll keep watch.", "まだ起きてる？\n見回りは任せて。");

        private static readonly Message Awake = new Message(
            "我醒着。\n……大概。", "I'm awake.\n...Probably.", "起きてます。\n……たぶん。");
        private static readonly Message Sweets = new Message(
            "甜食呢？\n需要补充糖分。", "Any sweets?\nI need sugar.", "甘いものは？\n糖分が足りない。");

        private static readonly Message Katsura = new Message(
            "不是假发，\n是桂！", "I'm not Zura.\nI'm Katsura!", "ヅラじゃない、\n桂だ！");

        private readonly GraphicsPath[] lettering = new GraphicsPath[OriginalLettering.Length];
        private readonly Matrix boardSkew = new Matrix();
        private float lastPerspective = float.NaN;
        private readonly PointF[] depth = new PointF[4];
        private readonly PointF[] bottom = new PointF[4];
        private readonly Pen stroke = new Pen(ElizabethArt.Ink, 1.35f) { LineJoin = LineJoin.Round };
        private readonly SolidBrush board = new SolidBrush(Paper);
        private readonly SolidBrush rim = new SolidBrush(Rim);
        private readonly SolidBrush letters = new SolidBrush(Color.FromArgb(18, 17, 17));
        private Font embeddedFont;
        private bool triedEmbeddedFont;
        private Font japanese;
        private PrivateFontCollection embeddedFonts;
        private GCHandle embeddedFontData;
        private Font chinese;
        private Font english;
        private readonly GraphicsPath handwritten = new GraphicsPath(FillMode.Winding);
        private readonly StringFormat handwritingFormat = StringFormat.GenericTypographic;
        private readonly Pen handwritingEdge = new Pen(Color.Black, 0.95f) { LineJoin = LineJoin.Round };
        private string fittedMessage;
        private PlacardLanguage fittedLanguage;
        private RectangleF fittedFace;

        internal static float GripX(int side, float raised) { return 155 + (123 + raised) * side; }
        internal static float GripY(float raised, bool settings = false) { return 203 + (settings ? -14 : 2) * raised; }

        internal static int CountFor(PlacardLanguage language)
        {
            return language == PlacardLanguage.Japanese ? OriginalLettering.Length : Messages.Length;
        }

        internal static string GreetingFor(DateTime localTime, PlacardLanguage language, Headwear look)
        {
            int hour = localTime.Hour;
            if (hour < 5 || hour >= 23)
                return LateNight.In(language);
            if (hour < 11)
                return (look == Headwear.Katsura ? KatsuraMorning : Morning).In(language);
            if (hour < 14)
                return Noon.In(language);
            if (hour < 18)
                return Afternoon.In(language);
            return Evening.In(language);
        }

        internal static string AwakeFor(PlacardLanguage language) { return Awake.In(language); }
        internal static string SweetsFor(PlacardLanguage language) { return Sweets.In(language); }
        internal static string KatsuraFor(PlacardLanguage language) { return Katsura.In(language); }

        internal void Draw(Graphics canvas, int side, float raised, int index, PlacardLanguage language, string text)
        {
            bool greeting = text != null;
            bool original = language == PlacardLanguage.Japanese && !greeting;
            bool dialogue = original && index == 0;
            float perspective = dialogue ? side * 0.095f : -0.008f;
            float width = greeting ? 200 : dialogue ? 148 : original ? 159 : 174;
            float height = greeting ? 112 : dialogue ? 111 : 100;
            var face = new RectangleF(-width / 2, -19 - height, width, height);
            int alpha = (int)(255 * Math.Min(1, raised * 5));

            GraphicsState pose = canvas.Save();
            canvas.TranslateTransform(GripX(side, raised), GripY(raised));
            canvas.RotateTransform(side * (4 + 15 * (1 - raised)));
            stroke.Color = Color.FromArgb(alpha, ElizabethArt.Ink);
            board.Color = Color.FromArgb(alpha, Paper);
            rim.Color = Color.FromArgb(alpha, Rim);
            letters.Color = Color.FromArgb(alpha, 18, 17, 17);

            var stick = new RectangleF(-5.5f, -23, 11, 36);
            canvas.FillRectangle(rim, stick);
            canvas.FillRectangle(board, stick.X + 2, stick.Y, stick.Width - 3, stick.Height);
            canvas.DrawRectangle(stroke, stick.X, stick.Y, stick.Width, stick.Height);

            if (perspective != lastPerspective)
            {
                boardSkew.Reset();
                boardSkew.Shear(0, perspective);
                lastPerspective = perspective;
            }
            canvas.MultiplyTransform(boardSkew);

            float visibleEdge = side > 0 ? face.Left : face.Right;
            float outerEdge = visibleEdge - 3.1f * side;
            depth[0] = new PointF(visibleEdge, face.Top);
            depth[1] = new PointF(outerEdge, face.Top + 3.4f);
            depth[2] = new PointF(outerEdge, face.Bottom + 3.2f);
            depth[3] = new PointF(visibleEdge, face.Bottom);
            bottom[0] = new PointF(face.Left, face.Bottom);
            bottom[1] = new PointF(face.Right, face.Bottom);
            bottom[2] = new PointF(face.Right - side * 2, face.Bottom + 3.2f);
            bottom[3] = new PointF(face.Left - side * 2, face.Bottom + 3.2f);
            canvas.FillPolygon(rim, bottom);
            canvas.FillPolygon(rim, depth);
            canvas.DrawPolygon(stroke, bottom);
            canvas.DrawPolygon(stroke, depth);
            canvas.FillRectangle(board, face);
            canvas.DrawRectangle(stroke, face.X, face.Y, face.Width, face.Height);

            if (original)
            {
                canvas.TranslateTransform(face.X, face.Y);
                canvas.ScaleTransform(face.Width / LetteringWidth, face.Height / LetteringHeight);
                GraphicsPath path = lettering[index] ?? (lettering[index] = LoadLettering(OriginalLettering[index]));
                canvas.FillPath(letters, path);
            }
            else
            {
                DrawHandwriting(canvas, face, text ?? Messages[index].In(language), language);
            }
            canvas.Restore(pose);
        }

        private Font TextFont(PlacardLanguage language)
        {
            if (!triedEmbeddedFont)
            {
                triedEmbeddedFont = true;
                embeddedFont = LoadEmbeddedFont();
            }

            if (embeddedFont != null)
                return embeddedFont;

            switch (language)
            {
                case PlacardLanguage.Japanese:
                    return japanese ?? (japanese = new Font("UD Digi Kyokasho NK-R", 23, FontStyle.Regular, GraphicsUnit.Pixel));
                case PlacardLanguage.Chinese:
                    return chinese ?? (chinese = new Font("STKaiti", 23, FontStyle.Regular, GraphicsUnit.Pixel));
                default:
                    return english ?? (english = new Font("Segoe Print", 22, FontStyle.Regular, GraphicsUnit.Pixel));
            }
        }

        private Font LoadEmbeddedFont()
        {
            using (Stream source = Assembly.GetExecutingAssembly().GetManifestResourceStream("Placard.Handwriting"))
            {
                if (source != null)
                {
                    try
                    {
                        using (var reader = new BinaryReader(source))
                            embeddedFontData = GCHandle.Alloc(reader.ReadBytes((int)source.Length), GCHandleType.Pinned);

                        embeddedFonts = new PrivateFontCollection();
                        embeddedFonts.AddMemoryFont(embeddedFontData.AddrOfPinnedObject(),
                                                    ((byte[])embeddedFontData.Target).Length);
                        FontFamily[] families = embeddedFonts.Families;
                        try
                        {
                            if (families.Length != 0)
                                return new Font(families[0], 23, FontStyle.Regular, GraphicsUnit.Pixel);
                        }
                        finally
                        {
                            foreach (FontFamily family in families)
                                family.Dispose();
                        }
                    }
                    catch (ArgumentException) { }
                    catch (ExternalException) { }

                    ReleaseEmbeddedFontData();
                }
            }

            return null;
        }

        private void ReleaseEmbeddedFontData()
        {
            if (embeddedFonts != null)
            {
                embeddedFonts.Dispose();
                embeddedFonts = null;
            }
            if (embeddedFontData.IsAllocated)
                embeddedFontData.Free();
        }

        private void DrawHandwriting(Graphics canvas, RectangleF face, string message, PlacardLanguage language)
        {
            if (message != fittedMessage || language != fittedLanguage || face != fittedFace)
            {
                LayoutHandwriting(face, message, TextFont(language));
                fittedMessage = message;
                fittedLanguage = language;
                fittedFace = face;
            }

            handwritingEdge.Color = letters.Color;
            canvas.DrawPath(handwritingEdge, handwritten);
            canvas.FillPath(letters, handwritten);
        }

        private void LayoutHandwriting(RectangleF face, string message, Font font)
        {
            const float em = 32;
            const float lineGap = 8;
            int separator = message.IndexOf('\n');
            string firstText = separator < 0 ? message : message.Substring(0, separator);
            handwritten.Reset();
            using (var first = new GraphicsPath(FillMode.Winding))
            using (var second = new GraphicsPath(FillMode.Winding))
            {
                first.AddString(firstText, font.FontFamily, (int)font.Style, em, PointF.Empty, handwritingFormat);
                if (separator >= 0)
                    second.AddString(message.Substring(separator + 1), font.FontFamily, (int)font.Style,
                                     em, PointF.Empty, handwritingFormat);

                RectangleF firstInk = first.GetBounds();
                RectangleF secondInk = second.GetBounds();
                float availableWidth = face.Width - 17;
                float firstScale = Math.Min(1.12f, availableWidth / Math.Max(1, firstInk.Width));
                float secondScale = Math.Min(1, availableWidth / Math.Max(1, secondInk.Width));
                bool twoLines = second.PointCount > 0;
                if (twoLines)
                {
                    firstScale = Math.Min(firstScale, 1.17f * secondScale);
                    secondScale = Math.Min(secondScale, 1.08f * firstScale);
                }

                float gap = twoLines ? lineGap : 0;
                float height = firstScale * firstInk.Height + gap + secondScale * secondInk.Height;
                float heightFit = Math.Min(1, (face.Height - 16) / Math.Max(1, height));
                firstScale *= heightFit;
                secondScale *= heightFit;
                float centerX = face.X + face.Width / 2;
                float top = face.Y + (face.Height - height * heightFit) / 2;
                PlaceLine(first, firstInk, firstScale, centerX, top);
                if (twoLines)
                    PlaceLine(second, secondInk, secondScale, centerX, top + firstInk.Height * firstScale + gap * heightFit);
            }
        }

        private void PlaceLine(GraphicsPath line, RectangleF ink, float scale, float centerX, float top)
        {
            using (var placement = new Matrix(scale, 0, 0, scale,
                                              centerX - scale * (ink.Left + ink.Width / 2), top - scale * ink.Top))
                line.Transform(placement);
            handwritten.AddPath(line, false);
        }

        // The contours use the front of the board as a 500 by 400 coordinate grid.
        private static GraphicsPath LoadLettering(string name)
        {
            var path = new GraphicsPath(FillMode.Alternate);
            using (Stream source = Assembly.GetExecutingAssembly().GetManifestResourceStream("Placard." + name))
            using (var reader = new StreamReader(source))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    string[] pairs = line.Split(' ');
                    var points = new Point[pairs.Length];
                    for (int i = 0; i < pairs.Length; i++)
                    {
                        string[] xy = pairs[i].Split(',');
                        points[i] = new Point(int.Parse(xy[0]), int.Parse(xy[1]));
                    }
                    path.AddPolygon(points);
                }
            }
            return path;
        }

        public void Dispose()
        {
            boardSkew.Dispose();
            handwritingFormat.Dispose();
            handwritingEdge.Dispose();
            handwritten.Dispose();
            letters.Dispose();
            rim.Dispose();
            board.Dispose();
            stroke.Dispose();
            if (embeddedFont != null)
                embeddedFont.Dispose();
            ReleaseEmbeddedFontData();
            if (japanese != null)
                japanese.Dispose();
            if (english != null)
                english.Dispose();
            if (chinese != null)
                chinese.Dispose();
            foreach (GraphicsPath text in lettering)
                if (text != null)
                    text.Dispose();
        }

        private struct Message
        {
            private readonly string chinese;
            private readonly string english;
            private readonly string japanese;

            internal Message(string chinese, string english, string japanese = null)
            {
                this.chinese = chinese;
                this.english = english;
                this.japanese = japanese;
            }

            internal string In(PlacardLanguage language)
            {
                switch (language)
                {
                    case PlacardLanguage.Japanese: return japanese;
                    case PlacardLanguage.Chinese: return chinese;
                    default: return english;
                }
            }
        }
    }
}
