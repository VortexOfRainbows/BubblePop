using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class TileID
{
    private static int LoadIndexCount = 0;
    private static float BottomTileOrder = 0;
    public static Queue<Tuple<DualGridTile, DualGridTile>> WallTileRelationQueue = new();
    public static readonly List<DualGridTile> TileTypes = new();
    public static readonly Dictionary<TileBase, DualGridTile> TileToParentTile = new();
    public static readonly DualGridTile Plank = LoadTile("Wood/WoodTile", 1);
    public static readonly DualGridTile Cobblestone = LoadTile("Cobblestone/CobblestoneTile", 2);
    public static readonly DualGridTile Snow = LoadTile("Snow/Snow", 3);
    public static readonly DualGridTile DarkGrass = LoadTile("DarkGrass/DarkGrassTile", 4);
    public static readonly DualGridTile Grass = LoadTile("Grass/GrassTile", 5);
    public static readonly DualGridTile TestTile = LoadTile("TestTile/TestTile", 6);
    public static readonly DualGridTile Dirt = LoadTile("Dirt/DirtTile", 7);
    public static readonly DualGridTile Mushroom = LoadTile("Mushroom/Mushroom", 8);
    public static readonly DualGridTile Stone = LoadTile("Stone/Stone", 9);

    public static readonly DualGridTile WoodWall = LoadWall("WoodWall/WoodWall", Plank);
    public static readonly DualGridTile GrassWall = LoadWall("GrassWall/GrassWall", Grass);
    public static readonly DualGridTile StoneWall = LoadWall("StoneWall/StoneWall", Cobblestone);
    public static readonly DualGridTile DirtWall = LoadWall("DirtWall/DirtWall", Dirt);
    public static readonly DualGridTile SnowWall = LoadWall("SnowWall/SnowWall", Snow);
    public static readonly DualGridTile MushWall = LoadWall("MushroomWall/MushroomWall", Mushroom);
    public static readonly DualGridTile NaturalStoneWall = LoadWall("NaturalStoneWall/NaturalStoneWall", Stone);

    public static readonly DualGridTile Water = LoadLiquid("Water/WaterTile", 50);
    public static bool[,] WallTileRelations { get; private set; } = LoadWallTileRelations();
    private static bool[] HasWallTile { get; set; }
    private static DualGridTile[] TileToWallVariant { get; set; }
    private static DualGridTile[] WallToTileVariant { get; set; }
    public static DualGridTile LoadTile(string path, float tileOrder = 0)
    {
        var tile = Resources.Load<DualGridTile>($"World/Tiles/{path}");
        tile.TypeIndex = LoadIndexCount++;
        tile.LayerOffset = tileOrder;
        BottomTileOrder = Math.Max(BottomTileOrder, tileOrder);

        TileTypes.Add(tile);
        TileToParentTile.Add(tile.FloorTileType, tile);
        TileToParentTile.Add(tile.BorderTileType, tile);
        return tile;
    }
    public static DualGridTile LoadLiquid(string path, float tileOrder = 0) //basically the same as load tile for now!
    {
        var tile = Resources.Load<DualGridTile>($"World/Tiles/{path}");
        tile.TypeIndex = LoadIndexCount++;
        tile.LayerOffset = tileOrder;
        tile.IsLiquid = true;
        BottomTileOrder = Math.Max(BottomTileOrder, tileOrder);

        TileTypes.Add(tile);
        TileToParentTile.Add(tile.FloorTileType, tile);
        TileToParentTile.Add(tile.BorderTileType, tile);
        return tile;
    }
    public static DualGridTile LoadWall(string path, DualGridTile partnerTile)
    {
        var tile = Resources.Load<DualGridTile>($"World/Walls/{path}");
        tile.TypeIndex = LoadIndexCount++;
        tile.LayerOffset = BottomTileOrder + partnerTile.LayerOffset;

        TileTypes.Add(tile);
        TileToParentTile.Add(tile.FloorTileType, tile);
        //TileToParentTile.Add(tile.BorderTileType, tile);
        WallTileRelationQueue.Enqueue(new(partnerTile, tile));
        return tile;
    }
    public static bool[,] LoadWallTileRelations()
    {
        WallTileRelations = new bool[LoadIndexCount, LoadIndexCount];
        HasWallTile = new bool[LoadIndexCount];
        TileToWallVariant = new DualGridTile[LoadIndexCount];
        WallToTileVariant = new DualGridTile[LoadIndexCount];
        while (WallTileRelationQueue.TryDequeue(out Tuple<DualGridTile, DualGridTile> r))
            AddWallRelation(r.Item1, r.Item2);

        HasWallTile[DarkGrass.TypeIndex] = true;
        TileToWallVariant[DarkGrass.TypeIndex] = GrassWall;

        return WallTileRelations;
    }
    public static void AddWallRelation(DualGridTile tile, DualGridTile wallTile)
    {
        WallTileRelations[tile.TypeIndex, wallTile.TypeIndex] = true;
        WallTileRelations[wallTile.TypeIndex, tile.TypeIndex] = true;
        HasWallTile[tile.TypeIndex] = true;
        TileToWallVariant[tile.TypeIndex] = wallTile;
        WallToTileVariant[wallTile.TypeIndex] = tile;
    }
    public static bool HasWallVariant(this DualGridTile tile)
    {
        return HasWallTile[tile.TypeIndex];
    }
    public static DualGridTile MyWallVariant(this DualGridTile tile)
    {
        return TileToWallVariant[tile.TypeIndex];
    }
    public static DualGridTile MyTileVariant(this DualGridTile tile)
    {
        return WallToTileVariant[tile.TypeIndex];
    }
    public static DualGridTile GetTileIDFromTile(TileBase tile)
    {
        return TileToParentTile[tile];
    }
}
