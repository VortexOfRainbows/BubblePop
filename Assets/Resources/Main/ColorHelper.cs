using System;
using UnityEngine;
public static class ColorHelper
{
    public static class UI
    {
        public static readonly Color Yellow = Color.yellow;
        public static readonly Color White = Color.white;
        public static readonly Color RedColor = New255(255, 50, 50);
        public static readonly Color DarkGreyColor = New255(0x99, 0x99, 0x99);
        public static readonly Color GreyColor = new(1, 1, 1, 0.4f);
    }
    public static Color New255(int r, int g, int b)
    {
        return new Color(r / 255f, g / 255f, b / 255f);
    }
    public static readonly Color[] RarityColors = { New255(207, 207, 255), New255(194, 255, 170), New255(170, 211, 254), New255(212, 170, 254), New255(252, 185, 52), New255(255, 170, 170) };
    public static string[] ConvertAllColorsToHex(Color[] colors)
    {
        string[] result = new string[colors.Length];
        for (int i = 0; i < colors.Length; i++)
            result[i] = colors[i].ToHexString();
        return result;
    }
    public static readonly string[] RarityColorHex = ConvertAllColorsToHex(RarityColors);
    public static readonly Color TokenColor = New255(176, 147, 58);
    public static readonly Color SentinelGreen = new(0.18f, 1.0f, .55f);
    public static readonly Color SentinelBlue = new(0.26f, 0.95f, 1.0f);
    public static readonly Color SentinelPurple = new(.75f, .53f, 1);
    public static readonly Color SentinelMagenta = new(.875f, .255f, 1);
    public static readonly Color CommandInfector = new(1, .1f, .1f);
    public static readonly Color Player1Color = New255(0x88, 0xF4, 0xFF);
    public static readonly Color Player2Color = New255(0xFF, 0x96, 0x96);
    public static readonly Color KingOilColor = new(0.5411f, .5176f, .6666f);
    public static readonly Color BurningOilColor = new(1f, .6f, .1f);
    public static readonly Color GachaponColor = new(0.95f, 1f, 0.7f);
    public static readonly Color ColaColor = new(0.8f, 0.7f, 0.56f, 0.7f);
    public static readonly Color BubblemancerColor = new(0.8f, 0.85f, 0.9f, 0.6f);
    public static readonly Color ChipColor = new(0.7137f, 0.2352f, 0.2588f);
    public static Color SentinelColorsLerp(float t, bool purple = false)
    {
        return purple ? Color.Lerp(SentinelPurple, SentinelMagenta, t) : Color.Lerp(SentinelGreen, SentinelBlue, t);
    }
    public static readonly string YellowHex = "#FFED75";
    public static readonly string GrayHex = "#999999";
    public static readonly string LesserGrayHex = "#DDDDDD";
    public static readonly string AscColorHex = "#ADCFFF";
    public static readonly Color LesserGray = New255(0xDD, 0xDD, 0xDD);
    public static readonly Color Cornflower = ColorHelper.New255(0xA6, 0xCC, 0xFF);
    public static readonly Color DarkCornflower = ColorHelper.New255(0x33, 0x4C, 0x66);
    public static readonly Color UITierList = new(0.6f, 0.6f, .75f);
    public static readonly Color Yellow = new(1.0f, 0.9294f, 0.4588f);

    public static readonly Color WoodColor = New255(0x9B, 0x7D, 0x63);
    public static readonly Color HotPink = New255(0xe7, 0x5f, 0xcb);
    public static readonly Color Cyan = ColorHelper.New255(0x6E, 0xCB, 0xDC);
    public static Color GetTimeOfDayUIColor(int i)
    {
        if (i == 0)
            return Cornflower;
        else if (i == 1)
            return Yellow;
        else if(i == 2)
            return KingOilColor;
        else
        {
            float realHour = (float)(DateTime.Now.TimeOfDay.TotalHours);
            realHour -= 6;
            if (realHour < 0)
                realHour += 24;
            float time = realHour / 24f;
            Color c = Lighting.SunColor(time * 2);
            return c;
        }
    }
    public static readonly Color Bronze = New255(0xCD, 0x7F, 0x32);
    public static readonly Color Silver = New255(212, 223, 230);
    public static readonly Color DimGold = (New255(239, 191, 4) * 0.8f).WithAlpha(1);
    public static readonly Color IridiumPurple = New255(0xA2, 0x4D, 0xFF);
    public static readonly Color Water = New255(0x59, 0x80, 0xDF);
    public static readonly Color WaterOutline = New255(0xD1, 0xD6, 0xF8);
    public static string GetNPCHexColor(NPC.NPCType type)
    {
        switch (type)
        {
            case NPC.NPCType.Bubblemancer:
                return "#DBF7FA";
            case NPC.NPCType.ThoughtBubble:
                return "#E3B3D8";
            case NPC.NPCType.Gachapon:
                return "#F3ECB7";
            case NPC.NPCType.Fizzy:
                return "#B4946B";
            case NPC.NPCType.OilKing:
                return "#8A84AA";
            case NPC.NPCType.Shady:
                return RarityColorHex[5];
        }
        return "#FFFFFF";
    }
}
