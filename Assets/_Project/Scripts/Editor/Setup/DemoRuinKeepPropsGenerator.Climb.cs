using UnityEngine;

namespace PixelSoul.Editor.Setup
{
    public static partial class DemoRuinKeepPropsGenerator
    {
        private static void ClimbArt()
        {
            var palette = BuildPalette();
            char[][] image = null;
            void Begin(int w, int h)
            {
                image = new char[h][];
                for (int i = 0; i < h; i++) image[i] = new string('.', w).ToCharArray();
            }
            void Rect(int x, int y, int w, int h, char color)
            {
                for (int i = 0; i < h; i++)
                    for (int j = 0; j < w; j++) image[y + i][x + j] = color;
            }
            void Save(string name)
            {
                var rows = System.Array.ConvertAll(image, row => new string(row));
                System.Array.Reverse(rows);
                SavePattern(name + ".png", rows, palette, new Vector2(.5f, 0));
            }
            // Alternating broad and edge-on links, with a hollow centre and worn left bevel.
            void Link(int x, int y)
            {
                Rect(x + 2, y, 10, 21, 'o');
                Rect(x, y + 3, 14, 15, 'o');
                Rect(x + 2, y + 4, 10, 13, 'l');
                Rect(x + 3, y + 2, 8, 17, 'a');
                Rect(x + 4, y + 4, 6, 13, 'o');
                Rect(x + 5, y + 5, 4, 11, '.');
                Rect(x + 2, y + 6, 1, 9, 'c');
                Rect(x + 4, y + 18, 5, 1, 'c');
                Rect(x + 5, y + 15, 5, 18, 'o');
                Rect(x + 6, y + 16, 3, 16, 'e');
                Rect(x + 6, y + 19, 1, 11, 'a');
            }

            Begin(14, 318);
            for (int i = 0; i < 11; i++) Link(0, 5 + i * 28);
            Save("ForgedChain");

            Begin(128, 16);
            for (int x = 0; x < 128; x += 8)
            {
                Rect(x, 1, 6, 14, 'o');
                Rect(x + 1, 2, 3, 13, 'e');
            }
            foreach (int y in new[] { 0, 10 })
            {
                Rect(0, y, 128, 6, 'o');
                Rect(1, y + 2, 126, 3, 'l');
                Rect(1, y + 4, 126, 1, 'a');
                for (int x = 4; x < 128; x += 16) Rect(x, y + 2, 2, 2, 'i');
            }
            Save("ChainGrate");

            Begin(48, 30);
            for (int y = 0; y < 18; y++)
                Rect(41 - y * 2, y, 7 + y * 2, 1, y % 3 == 0 ? 'o' : 'i');
            Rect(0, 12, 48, 10, 'o');
            Rect(1, 15, 46, 6, 'l');
            Rect(2, 20, 44, 1, 'a');
            foreach (int x in new[] { 7, 32 })
            {
                Rect(x, 8, 14, 18, 'o');
                Rect(x + 2, 10, 10, 14, 'e');
                Rect(x + 4, 15, 6, 6, 'i');
                Rect(x + 5, 17, 4, 4, 'a');
                Rect(x + 5, 20, 3, 1, 'c');
            }
            Save("ChainAnchor");

            Begin(42, 36);
            for (int i = 0; i < 3; i++) Link(i * 14, 0);
            Rect(0, 10, 42, 10, 'o');
            Rect(1, 12, 40, 6, 't');
            Rect(1, 17, 40, 1, 's');
            Rect(16, 8, 10, 14, 'o');
            Rect(18, 11, 6, 9, 'g');
            Rect(20, 12, 2, 5, 'i');
            Save("BoundChain");
        }
    }
}
