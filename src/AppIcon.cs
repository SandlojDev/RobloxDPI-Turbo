using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace RobloxDPITurbo
{
    public static class AppIcon
    {
        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool DestroyIcon(IntPtr hIcon);

        private static readonly Color SlateTop = Color.FromArgb(30, 41, 59);       // #1E293B
        private static readonly Color SlateBottom = Color.FromArgb(15, 23, 42);    // #0F172A
        private static readonly Color EmeraldMain = Color.FromArgb(16, 185, 129);  // #10B981
        private static readonly Color EmeraldLight = Color.FromArgb(52, 211, 153); // #34D399
        private static readonly Color EmeraldDark = Color.FromArgb(5, 150, 105);   // #059669
        private static readonly Color BoltTop = Color.FromArgb(236, 253, 245);     // #ECFDF5

        private static readonly Color StandbySlateTop = Color.FromArgb(51, 65, 85);    // #334155
        private static readonly Color StandbySlateBottom = Color.FromArgb(30, 41, 59); // #1E293B
        private static readonly Color AmberMain = Color.FromArgb(217, 119, 6);         // #D97706
        private static readonly Color AmberLight = Color.FromArgb(245, 158, 11);       // #F59E0B
        private static readonly Color AmberDark = Color.FromArgb(180, 83, 9);          // #B45309
        private static readonly Color StandbyBoltTop = Color.FromArgb(254, 243, 199);  // #FEF3C7

        public static Bitmap CreateShieldBitmap(int size)
        {
            return CreateShieldBitmapInternal(size, true);
        }

        private static Bitmap CreateShieldBitmapInternal(int size, bool isRunning)
        {
            if (size < 16)
            {
                size = 16;
            }

            Color bgTop = isRunning ? SlateTop : StandbySlateTop;
            Color bgBottom = isRunning ? SlateBottom : StandbySlateBottom;
            Color glowColor = isRunning
                ? Color.FromArgb(38, 16, 185, 129)
                : Color.FromArgb(30, 245, 158, 11);
            Color borderTop = isRunning ? EmeraldLight : AmberLight;
            Color borderBottom = isRunning ? EmeraldDark : AmberDark;
            Color boltTopColor = isRunning ? BoltTop : StandbyBoltTop;
            Color boltBottomColor = isRunning ? EmeraldMain : AmberMain;
            Color boltOutlineColor = isRunning ? EmeraldLight : AmberLight;

            Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.CompositingQuality = CompositingQuality.HighQuality;
                g.Clear(Color.Transparent);

                float s = size / 100.0f;

                using (GraphicsPath shieldPath = BuildShieldPath(s, 0.0f))
                using (LinearGradientBrush bgBrush = new LinearGradientBrush(
                    new PointF(50.0f * s, 6.0f * s),
                    new PointF(50.0f * s, 94.0f * s),
                    bgTop,
                    bgBottom))
                {
                    g.FillPath(bgBrush, shieldPath);

                    // Subtle inner wash
                    using (GraphicsPath innerShield = BuildShieldPath(s, 7.0f))
                    using (SolidBrush innerGlow = new SolidBrush(glowColor))
                    {
                        g.FillPath(innerGlow, innerShield);
                    }

                    // Shield border
                    float penWidth = Math.Max(1.4f, 6.2f * s);
                    using (LinearGradientBrush borderBrush = new LinearGradientBrush(
                        new PointF(50.0f * s, 6.0f * s),
                        new PointF(50.0f * s, 94.0f * s),
                        borderTop,
                        borderBottom))
                    using (Pen borderPen = new Pen(borderBrush, penWidth))
                    {
                        borderPen.LineJoin = LineJoin.Round;
                        g.DrawPath(borderPen, shieldPath);
                    }
                }

                // Lightning bolt inside shield
                PointF[] bolt = new PointF[]
                {
                    new PointF(56.0f * s, 21.0f * s),
                    new PointF(32.5f * s, 52.5f * s),
                    new PointF(48.5f * s, 52.5f * s),
                    new PointF(42.5f * s, 79.0f * s),
                    new PointF(67.5f * s, 45.5f * s),
                    new PointF(51.5f * s, 45.5f * s)
                };

                using (GraphicsPath boltPath = new GraphicsPath())
                {
                    boltPath.AddPolygon(bolt);
                    using (LinearGradientBrush boltBrush = new LinearGradientBrush(
                        new PointF(50.0f * s, 21.0f * s),
                        new PointF(50.0f * s, 79.0f * s),
                        boltTopColor,
                        boltBottomColor))
                    {
                        g.FillPath(boltBrush, boltPath);
                    }

                    float boltOutline = Math.Max(0.8f, 1.8f * s);
                    using (Pen boltPen = new Pen(boltOutlineColor, boltOutline))
                    {
                        boltPen.LineJoin = LineJoin.Round;
                        g.DrawPath(boltPen, boltPath);
                    }
                }
            }

            return bmp;
        }

        private static GraphicsPath BuildShieldPath(float scale, float inset)
        {
            float cx = 50.0f;
            float f = (100.0f - (inset * 2.0f)) / 100.0f;

            PointF pTop = MapPoint(cx, 7.0f, cx, f, scale);
            PointF pTopRight = MapPoint(85.0f, 18.0f, cx, f, scale);
            PointF pMidRight = MapPoint(85.0f, 46.0f, cx, f, scale);
            PointF pRightC1 = MapPoint(85.0f, 68.0f, cx, f, scale);
            PointF pRightC2 = MapPoint(67.0f, 84.0f, cx, f, scale);
            PointF pBottom = MapPoint(cx, 93.0f, cx, f, scale);
            PointF pLeftC1 = MapPoint(33.0f, 84.0f, cx, f, scale);
            PointF pLeftC2 = MapPoint(15.0f, 68.0f, cx, f, scale);
            PointF pMidLeft = MapPoint(15.0f, 46.0f, cx, f, scale);
            PointF pTopLeft = MapPoint(15.0f, 18.0f, cx, f, scale);

            GraphicsPath path = new GraphicsPath();
            path.AddLine(pTop, pTopRight);
            path.AddLine(pTopRight, pMidRight);
            path.AddBezier(pMidRight, pRightC1, pRightC2, pBottom);
            path.AddBezier(pBottom, pLeftC1, pLeftC2, pMidLeft);
            path.AddLine(pMidLeft, pTopLeft);
            path.CloseFigure();
            return path;
        }

        private static PointF MapPoint(float x, float y, float center, float factor, float scale)
        {
            float nx = center + (x - center) * factor;
            float ny = center + (y - center) * factor;
            return new PointF(nx * scale, ny * scale);
        }

        public static Icon CreateShieldIcon()
        {
            return CreateStatusShieldIcon(true);
        }

        public static Icon CreateStatusShieldIcon(bool isRunning)
        {
            using (Bitmap bmp = CreateShieldBitmapInternal(64, isRunning))
            {
                IntPtr hIcon = bmp.GetHicon();
                try
                {
                    using (Icon temp = Icon.FromHandle(hIcon))
                    {
                        return (Icon)temp.Clone();
                    }
                }
                finally
                {
                    DestroyIcon(hIcon);
                }
            }
        }

        public static void SaveIcoFile(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                throw new ArgumentException("Icon output path cannot be empty.", "path");
            }

            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            int[] sizes = new int[] { 16, 32, 48, 64, 256 };
            List<byte[]> pngImages = new List<byte[]>(sizes.Length);

            for (int i = 0; i < sizes.Length; i++)
            {
                using (Bitmap bmp = CreateShieldBitmap(sizes[i]))
                using (MemoryStream ms = new MemoryStream())
                {
                    bmp.Save(ms, ImageFormat.Png);
                    pngImages.Add(ms.ToArray());
                }
            }

            using (FileStream fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
            using (BinaryWriter bw = new BinaryWriter(fs))
            {
                // ICONDIR header
                bw.Write((ushort)0);               // Reserved
                bw.Write((ushort)1);               // Type: 1 = Icon
                bw.Write((ushort)sizes.Length);    // Image count

                int dataOffset = 6 + (16 * sizes.Length);
                for (int i = 0; i < sizes.Length; i++)
                {
                    int sz = sizes[i];
                    byte[] imgBytes = pngImages[i];

                    bw.Write(sz >= 256 ? (byte)0 : (byte)sz); // Width
                    bw.Write(sz >= 256 ? (byte)0 : (byte)sz); // Height
                    bw.Write((byte)0);                        // ColorCount
                    bw.Write((byte)0);                        // Reserved
                    bw.Write((ushort)1);                      // Planes
                    bw.Write((ushort)32);                     // BitCount
                    bw.Write((uint)imgBytes.Length);          // BytesInRes
                    bw.Write((uint)dataOffset);               // ImageOffset

                    dataOffset += imgBytes.Length;
                }

                for (int i = 0; i < pngImages.Count; i++)
                {
                    bw.Write(pngImages[i]);
                }
            }
        }
    }
}
