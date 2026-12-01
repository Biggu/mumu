// 32x32 px dog, side view facing right (1x). Run(outDir) -> dog_32.png and dog_preview.png (8x, on a light background).
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

public static class DogGen
{
    const int N = 32, PreviewScale = 8;

    static Color C(string h) { return Color.FromArgb(255, Convert.ToInt32(h.Substring(0, 2), 16), Convert.ToInt32(h.Substring(2, 2), 16), Convert.ToInt32(h.Substring(4, 2), 16)); }

    static readonly Color Outline = C("3A2A1E");
    static readonly Color Fur = C("C8894A");
    static readonly Color FurLight = C("E8B070");
    static readonly Color FurDark = C("8A5530");
    static readonly Color Belly = C("F6E2C8");
    static readonly Color Nose = C("2A1E1E");
    static readonly Color Eye = C("1E1614");
    static readonly Color Tongue = C("FF7A9A");
    static readonly Color PreviewBack = C("DDE6F0");

    static Color[,] canvas;

    static void fillEllipse(double _cx, double _cy, double _rx, double _ry, Color _c)
    {
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                double dx = (x + 0.5 - _cx) / _rx;
                double dy = (y + 0.5 - _cy) / _ry;
                if (dx * dx + dy * dy <= 1.0) canvas[x, y] = _c;
            }
    }

    static void fillRect(int _x0, int _y0, int _x1, int _y1, Color _c)
    {
        for (int y = _y0; y <= _y1; y++)
            for (int x = _x0; x <= _x1; x++)
                canvas[x, y] = _c;
    }

    static void outlineTransparent()
    {
        var edge = new bool[N, N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                if (canvas[x, y].A != 0) continue;
                if ((x + 1 < N && canvas[x + 1, y].A != 0) || (x > 0 && canvas[x - 1, y].A != 0) ||
                    (y + 1 < N && canvas[x, y + 1].A != 0) || (y > 0 && canvas[x, y - 1].A != 0)) edge[x, y] = true;
            }
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
                if (edge[x, y]) canvas[x, y] = Outline;
    }

    public static string Run(string _outDir)
    {
        canvas = new Color[N, N];

        // tail (behind the body, curled up)
        fillEllipse(7, 18, 1.5, 1.5, Fur);
        fillEllipse(5, 15, 1.5, 1.5, Fur);
        fillEllipse(4, 12, 1.5, 1.5, Fur);
        fillEllipse(4, 9, 1.5, 1.5, FurDark);

        // back legs (far side, darker)
        fillRect(8, 22, 10, 28, FurDark);
        fillRect(12, 22, 13, 28, FurDark);

        // body
        fillEllipse(14, 19, 9, 6, Fur);
        fillEllipse(12, 16, 6, 2, FurLight);
        fillEllipse(15, 22, 6, 2.5, Belly);

        // front legs (near side)
        fillRect(18, 22, 20, 28, Fur);
        fillRect(21, 22, 23, 28, Fur);
        fillRect(18, 28, 20, 28, FurDark);
        fillRect(21, 28, 23, 28, FurDark);

        // head, ear, muzzle
        fillEllipse(22, 11, 6, 5, Fur);
        fillEllipse(19, 11, 2, 4, FurDark);
        fillEllipse(26, 13, 3, 2.5, FurLight);

        // face details
        canvas[28, 12] = Nose;
        canvas[29, 12] = Nose;
        canvas[23, 9] = Eye;
        canvas[23, 10] = Eye;
        canvas[26, 16] = Tongue;
        canvas[27, 16] = Tongue;

        outlineTransparent();

        string spritePath = Path.Combine(_outDir, "dog_32.png");
        string previewPath = Path.Combine(_outDir, "dog_preview.png");

        using (Bitmap sprite = new Bitmap(N, N, PixelFormat.Format32bppArgb))
        {
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                    if (canvas[x, y].A != 0) sprite.SetPixel(x, y, canvas[x, y]);
            sprite.Save(spritePath, ImageFormat.Png);
        }

        int size = N * PreviewScale;
        using (Bitmap preview = new Bitmap(size, size, PixelFormat.Format32bppArgb))
        {
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    preview.SetPixel(x, y, PreviewBack);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    if (canvas[x, y].A == 0) continue;
                    for (int j = 0; j < PreviewScale; j++)
                        for (int i = 0; i < PreviewScale; i++)
                            preview.SetPixel(x * PreviewScale + i, y * PreviewScale + j, canvas[x, y]);
                }
            preview.Save(previewPath, ImageFormat.Png);
        }
        return spritePath;
    }
}
