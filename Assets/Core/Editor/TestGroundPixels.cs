using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class TestGroundPixels
{
    const string Root = "Assets/Core/TestGround/";
    public static Sprite White => AssetDatabase.LoadAllAssetsAtPath(Root + "White.asset").OfType<Sprite>().FirstOrDefault()
        ?? Bake("White", 1, 1, (_, _) => Color.white, 1);

    static Color RGB(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

    static Sprite Bake(string name, int w, int h, Func<int,int,Color> pixel, int ppu = 16)
    {
        string path = Root + name + ".asset";
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (!tex)
        {
            tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            AssetDatabase.CreateAsset(tex, path);
        }
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++) tex.SetPixel(x, y, pixel(x, y));
        tex.Apply();
        EditorUtility.SetDirty(tex);
        var sprite = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
        if (!sprite)
        {
            sprite = Sprite.Create(tex, new Rect(0, 0, w, h), Vector2.one * .5f, ppu, 0, SpriteMeshType.FullRect);
            sprite.name = name;
            AssetDatabase.AddObjectToAsset(sprite, tex);
        }
        AssetDatabase.SaveAssetIfDirty(tex);
        return sprite;
    }

    static Sprite Art(string name, int[] palette, params string[] rows) =>
        Bake(name, rows[0].Length, rows.Length, (x,y) =>
        {
            char key = rows[rows.Length - y - 1][x];
            return key == '.' ? Color.clear : RGB(palette[key - '0']);
        });

    public static Sprite Hero() => Art("Hero", new[] {0x08263e,0x1989bb,0x43e5ff,0xbdffff,0x3674db},
        "....0000000000..","...033333333320.","...032222222220.","...032222222220.",
        "...032220022020.","...032220022020.","...012220022020.","...012222222220.",
        "....0111111110..","22000333333330..","12222444444440..","..11402222210...",
        ".0440122222110..","....0322222120..","....021111110...",".....01100110...",
        "....0120..0120..","....0000..0000..");

    public static Sprite Enemy(bool flash) => Art(flash ? "Flash" : "Dummy",
        flash ? new[] {0xffffff,0xffffff,0xffffff,0xffffff} : new[] {0x410f25,0xb21e40,0xf34250,0xff9380},
        "..0000000000..",".033333333310.",".032222222210.",".032222222210.",
        ".032002200210.",".032002200210.",".032222222210.","00122000022100",
        "02122222222120","02122222222120","00111111111100","..0000000000..",
        "...010..010...","...000..000...");

    public static Sprite Heart() => Art("Heart", new[] {0x6a183c,0xc32446,0xff4859,0xffb499},
        ".000..000.","0332002220","0322222220","0222222220","0122222210",".01222210.","..012210..","...0110...","....00....");
    public static Sprite Echo() => Art("Echo", new[] {0xffffff},
        "....0....","...000...","...0.0...",".00...00.","0...0...0",".00...00.","...0.0...","...000...","....0....");
    public static Sprite Sprint() => Art("Sprint", new[] {0xffffff},
        "0...0....","00..00...",".00..00..","..00..00.","...00..00","..00..00.",".00..00..","00..00...","0...0....");
    public static Sprite Leap() => Art("Leap", new[] {0xffffff},
        "....0....","...000...","..00000..",".00.0.00.","0...0...0","....0....","....0....",".........",".0000000.");
    public static Sprite Flag() => Bake("Flag", 20, 28, (x,y) =>
    {
        if (y < 2 && x < 10 || x >= 4 && x <= 5 || y >= 25 && x >= 3 && x <= 6) return RGB(0xbaff8b);
        int wave = x > 12 ? 1 : 0;
        if (x >= 6 && y >= 13 - wave && y <= 23 - wave) return RGB(y == 23 - wave ? 0xbdffac : 0x47fa62);
        return Color.clear;
    });

    public static Sprite Grid() => Bake("Grid", 128, 128, (x,y) =>
        RGB(x == 0 || y == 0 ? 0x28354d : x % 32 == 0 || y % 32 == 0 ? 0x1b263a : 0x101727), 32);

    public static Sprite Surface(int w, int h, bool ledge) => Bake($"Tile{w}x{h}", w, h, (x,y) =>
    {
        if (y == h-1 || x == 0) return RGB(0xcbd8ea);
        if (y == 0 || x == w-1) return RGB(0x40506b);
        if (ledge && Mathf.Abs(x % 16 - 8) == 5 - y && y >= 2) return RGB(0xe4f3ff);
        if (!ledge && (x % 16 == 0 || y % 16 == 0)) return RGB(0x586982);
        return RGB(y == h-2 ? 0x92a5be : 0x697a93);
    });

    public static Sprite Glow(bool portal) => Bake(portal ? "Portal" : "Slash", 64, 64, (x,y) =>
    {
        float u = (x - 31.5f) / 32, v = (y - 31.5f) / 32;
        float d = portal ? Mathf.Abs(Mathf.Sqrt(u*u*5 + v*v*1.35f) - 1)
            : Mathf.Abs(Mathf.Sqrt((u+.65f)*(u+.65f)*.48f + v*v*2.1f) - 1);
        float thickness = portal ? .065f : Mathf.Max(0, u + .7f) * .06f;
        var color = RGB(portal ? 0xf341ff : 0x35edff);
        if (d < thickness * .6f) return portal ? RGB(0xffcbff) : Color.white;
        color.a = Mathf.Exp(-10 * Mathf.Max(0, d - thickness)) * (portal ? 1 : Mathf.Clamp01(u + .8f));
        return color;
    }, 32);
}
