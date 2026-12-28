using System.IO;
using PixelSoul.UI.Palette;
using UnityEngine;

namespace PixelSoul.Editor.Setup
{
    public static partial class GameHudArtGenerator
    {
        private static string SaveSlotFrame(string fileName)
        {
            const int s = 34;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            Color o = WaldgeistColors.OutlineAndFog;
            Color bg = WaldgeistColors.PanelBackground;
            Color iron = WaldgeistColors.IronMid;
            Color edge = WaldgeistColors.IronEdge;
            Color gold = WaldgeistColors.GoldAccent;
            Color gdark = WaldgeistColors.GoldDark;
            Color bone = WaldgeistColors.PrimaryText;

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    bool cornerCut = (x == 0 || x == s - 1) && (y == 0 || y == s - 1);
                    if (cornerCut) { tex.SetPixel(x, y, Color.clear); continue; }

                    bool outer = x == 0 || x == s - 1 || y == 0 || y == s - 1 ||
                                 ((x == 1 || x == s - 2) && (y == 1 || y == s - 2));
                    bool goldRim = !outer && (x == 1 || x == s - 2 || y == 1 || y == s - 2);
                    bool bevel = !outer && !goldRim && (x == 2 || x == s - 3 || y == 2 || y == s - 3);
                    bool innerLine = !outer && !goldRim && !bevel && (x == 3 || x == s - 4 || y == 3 || y == s - 4);

                    Color c = bg;
                    if (outer) c = o;
                    else if (goldRim)
                    {
                        bool topOrLeft = y >= s - 2 || x <= 1;
                        bool notch = (x == 10 && y == s - 2) || (x == 24 && y == 1) || (y == 13 && x == s - 2);
                        c = notch ? edge : (topOrLeft ? gold : gdark);
                    }
                    else if (bevel) c = (y == s - 3 || x == 2) ? edge : iron;
                    else if (innerLine) c = o;
                    else if ((x == 4 || x == s - 5) && (y == 4 || y == s - 5)) c = gdark;

                    if ((x == 2 || x == s - 3) && (y == 2 || y == s - 3))
                        c = (x == 2 && y == s - 3) ? bone : gold;

                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            string path = ArtRoot + fileName;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            return path;
        }

        private static string[] StraightSwordPattern() => new[]
        {
            "........................",
            "...................oo...",
            "..................oho...",
            ".................ohco...",
            "................ohcao...",
            "...............ohcano...",
            "..............ohcano....",
            ".............ohcano.....",
            "............ohcano......",
            "...........ohcano.......",
            "..........ohcano........",
            ".........ohcano.........",
            "........ohcano..........",
            "....oo.ohcano...........",
            "....ogohcano............",
            ".....ogdano.............",
            "......ogdo..............",
            ".....orogdo.............",
            "....orwogdo.............",
            "...orwo..ogo............",
            "..oo.o....oo............",
            "..ogo...................",
            "..oo....................",
            "........................"
        };

        private static string[] GreatswordPattern() => new[]
        {
            "........................",
            "..................ooo...",
            ".................ohho...",
            "................ohhco...",
            "...............ohhcao...",
            "..............ohhcnao...",
            ".............ohhcnaeo...",
            "............ohhcnaeo....",
            "...........ohhcnaeo.....",
            "..........ohhcnaeo......",
            ".........ohhcnaeo.......",
            "........ohhcnaeo........",
            "...oo..ohhcnaeo.........",
            "...oggohhcnaeo..........",
            "....oggdhnaeo...........",
            ".....oggdneo............",
            "......oggdo.............",
            ".....oroggdo............",
            "....orw.oggdo...........",
            "...orwo..oggo...........",
            "..orwo....oo............",
            ".oggo...................",
            ".odo....................",
            "..o....................."
        };

        private static string[] WoodenShieldPattern() => new[]
        {
            "........................",
            "........oooooooo........",
            "......ooggggggggoo......",
            ".....ogdrrrrrrrrdgo.....",
            "....ogdrwrrrwrrwrdgo....",
            "...ogdrrrrrrrrrrrrdgo...",
            "...ogdrwrrrwrrrwrrdgo...",
            "..ogdrrrooooooorrrrdgo..",
            "..ogdrroeeccceeorrrdgo..",
            "..ogdrroechhcceorrrdgo..",
            "..ogdrroechccaeorrrdgo..",
            "..ogdrroeccaaaeorrrdgo..",
            "..ogdrroeeaaeeeorrrdgo..",
            "..ogdrwrooooooorwrrdgo..",
            "..ogdrrrrrrrrrrrrrrdgo..",
            "...ogdrwrrrwrrrwrrdgo...",
            "...ogdrrrrrrrrrrrrdgo...",
            "....ogdrwrrrwrrwrdgo....",
            ".....ogdrrrrrrrrdgo.....",
            "......oogddddddgoo......",
            "........oooooooo........",
            "........................",
            "........................",
            "........................"
        };

        private static string[] FlaskPattern(bool full) => full
            ? new[]
            {
                "........................",
                ".........oooooo.........",
                "........orrrrwo.........",
                "........orrrrwo.........",
                ".........oooooo.........",
                "........oggddgo.........",
                ".........oeeeo..........",
                ".........ocaeo..........",
                "........ocaaaeo.........",
                ".......ocahcaaeo........",
                "......ocahbbbaaeo.......",
                ".....ocahbbbbmmeo.......",
                ".....ocahbbmmmmko.......",
                ".....ocabbbmmmmko.......",
                ".....ocabbmmmmkko.......",
                ".....ocabmmmmkkko.......",
                "......ocmmmmkkko........",
                "......oocmmkkkoo........",
                ".......oogdddgo.........",
                "........oooooo..........",
                "........................",
                "........................",
                "........................",
                "........................"
            }
            : new[]
            {
                "........................",
                ".........oooooo.........",
                "........orrrrwo.........",
                "........orrrrwo.........",
                ".........oooooo.........",
                "........oeedeeo.........",
                ".........oeeeo..........",
                ".........oieeo..........",
                "........oiiieeo.........",
                ".......oichiiieo........",
                "......oichiiiiieo.......",
                ".....oichiiipppio.......",
                ".....oiciiippppio.......",
                ".....oiciiippppio.......",
                ".....oiciiippppio.......",
                ".....oiiippppppio.......",
                "......oippppppio........",
                "......ooippppioo........",
                ".......ooeeeeoo.........",
                "........oooooo..........",
                "........................",
                "........................",
                "........................",
                "........................"
            };

        private static string[] DiamondCrestPattern(bool soulFire) => soulFire
            ? new[]
            {
                ".....o.....",
                "....oso....",
                "...oshso...",
                "..oshhhso..",
                ".oshshshso.",
                "oshhshshhso",
                ".ostshstso.",
                "..oststso..",
                "...ostso...",
                "....oto....",
                ".....o....."
            }
            : new[]
            {
                ".....o.....",
                "....ogo....",
                "...oghgo...",
                "..ogghggo..",
                ".ogdghgdgo.",
                "ogddghgddgo",
                ".ogdgggdgo.",
                "..ogdddgo..",
                "...ogdgo...",
                "....odo....",
                ".....o....."
            };
    }
}
