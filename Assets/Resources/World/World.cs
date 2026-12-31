using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor.ShaderKeywordFilter;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.Tilemaps;

public partial class World : MonoBehaviour
{
    public static Vector3Int RealPosToTilePos(Vector3 worldPosition)
    {
        return RealTileMap.Map.WorldToCell(worldPosition);
    }
    public static Tile DepthTile;
    public static Tile WaterCollisionTile;
    public static int FloorSortingLayer { get; private set; }
    public static void CreateRoadblockTileVisuals(Vector3Int pos, ref TileData data)
    {
        Vector2Int pointPos = (Vector2Int)pos - tileDataOffset;
        //Might be best to remove this check in the future if able (get the tiledata to perfectly surround all world tiles, maybe?
        if (pointPos.x < 0 || pointPos.y < 0 || pointPos.x >= tileData.GetLength(0) || pointPos.y >= tileData.GetLength(1))
        {
            Debug.Log($"Tile SET out of BOUNDS: [{pointPos.x},{pointPos.y}]".WithColor("#FF0000"));
            return;
        }
        bool drawMaps1 = Instance.DepthTilemap.isActiveAndEnabled;
        #if UNITY_EDITOR
        drawMaps1 = true;
        #endif
        if (Instance.DepthTilemap != null && drawMaps1)
        {
            byte progNumber = data.ProgressionNumber;
            Color c = Color.Lerp(Color.Lerp(Color.red, Color.blue, progNumber / 20f % 1), Color.green, (progNumber / 5f) % 1).WithAlpha(0.5f);
            Instance.DepthTilemap.SetTile(new (pos, DepthTile, c, Matrix4x4.identity), true);
        }
        if (data.IsRoadblock)
            Instance.RoadblockTilemap.SetTile(new(pos, DepthTile, RoadblockColor(data.ProgressionNumber), Matrix4x4.identity), true);
    }
    private static readonly Dictionary<byte, Color> RoadblockColorStorage = CreateRoadblockColors();
    private static Dictionary<byte, Color> CreateRoadblockColors()
    {
        Dictionary<byte, Color> storage = new(byte.MaxValue + 1);
        for (byte i = 0; i < 255; ++i)
        {
            int r = i % 8;
            int g = i / 8 % 8;
            int b = i / 64 % 4;
            storage[i] = new Color(r * 0.125f, g * 0.125f, b * 0.25f);
        }
        return storage;
    }
    public static Color RoadblockColor(byte progNum) => RoadblockColorStorage[progNum];
    private static byte ConvertColorToProgNum(Color c)
    {
        return (byte)(c.r * 8 + c.g * 64 + c.b * 256);
    }
    private static void TestColorProgRelations()
    {
        Debug.Log("START COLOR PROG TEST (REMOVE THESE TESTS LATER PLEASE)".WithColor("#FF11AA"));
        for(byte b = 0; b < 255; ++b)
            Assert.AreEqual(ConvertColorToProgNum(RoadblockColor(b)), b);
        Debug.Log("PASSED COLOR PROG TEST".WithColor("#FF11AA"));
    }
    public static World Instance => m_Instance == null ? (m_Instance = FindFirstObjectByType<World>()) : m_Instance;
    private static World m_Instance;
    private static WorldTilemap RealTileMap => Instance.Tilemap;
    public static bool Hub() => Instance.IsHubWorld;
    [SerializeField] private bool IsHubWorld = false;
    [SerializeField] private WorldTilemap Tilemap;
    [SerializeField] private Tilemap DepthTilemap, RoadblockTilemap, InverseRoadblockMap, OcclusionMap, WaterCollisionMap;
    public Tilemap LightingTilemapFront;
    public Tilemap LightingTilemapBack;
    public NatureOrderer NatureParent;
    public Transform PylonParent;
    public Transform RoadblockParent;
    public Transform ProceduralGenParent;
    public Transform FloorDecorParent;
    public Transform BorderDecorParent;
    public Transform LiquidDecorParent;
    public List<Transform> PlayerSpawnPosition = new();
    public int NodesToGenerate = 7;
    private int OriginalNodeCount { get; set; } = 0;
    public static byte FinalProgNumber { get; set; }
    public Rect ApproximateSize { get; set; }
    public List<Transform> nodes;
    public static readonly List<WavePylon> Pylons = new();
    public static WarpPylon FinalPylon { get; private set; }
    public static readonly List<Roadblock> Roadblocks = new();
    public static WorldGenLoader WorldLoader => WorldGenLoader.Instance;
    public void FirstInitialization()
    {
        if (IsHubWorld)
            Main.LoadedFromHub = false;
        OriginalNodeCount = nodes.Count;
        //TestColorProgRelations();
        m_Instance = this;
        DepthTile = Resources.Load<Tile>("World/Tiles/DepthTile");
        WaterCollisionTile = Resources.Load<Tile>("World/Tiles/WaterCollisionTile");
        FloorSortingLayer = RealTileMap.GetComponent<TilemapRenderer>().sortingLayerID;
        NodeID.LoadAllNodes();
        Lighting.LoadTextures();

        ResetWorld(true);

        GachaponShop.TotalPowersPurchased = 0;
        GachaponShop.GlobalRestockCost = GachaponShop.SetDefaultGemRestockCost();
    }
    public static bool FinishedLoadingWorld { get; set; }
    public bool RunOnceFirstQuest { get; set; }
    private FrameBudget FrameBudgeter;
    public async void ResetWorld(bool firstInit)
    {
        if (Main.GamePaused)
            Main.UnpauseGame();

        System.Diagnostics.Stopwatch watch = new();
        watch.Start();

        FinishedLoadingWorld = false;
        WorldLoader.ResetLoader(7);
        FrameBudgeter = new FrameBudget(10);

        WorldgenStep_Reset(firstInit, watch);

        try
        {
            await FrameBudgeter.YieldFrame();
            await GenerateWorldAsync(firstInit, watch);
        }
        catch (OperationCanceledException)
        {
            Debug.Log("ERROR WITH LOADING SCREEN");
        }
    }
    public void WorldgenStep_Reset(bool firstInit, System.Diagnostics.Stopwatch watch)
    {
        if (IsHubWorld)
        {
            uint HubWorldRandSeed = 1337;
            UnityEngine.Random.InitState((int)HubWorldRandSeed);
            Utils.rand.InitState(HubWorldRandSeed);
        }
        Main.PylonProgressionNumber = 0;
        if (!firstInit)
        {
            foreach (Player p in Player.AllPlayers)
                p.OnWorldReset();
            Main.ResetContainers();
            ResetTransformParents();
        }
        else //Do not reset on loops
        {
            ForgeHammer.ResetGlobalSpeed();
            Crucible.ResetGlobalSpeed();
        }
        ResetAllTilemaps();
        Player.ObjectsConsideredForUIInteraction.Clear();
        GachaponShop.AllShops.Clear();
        NextToGenerate.Clear();
        Pylons.Clear();
        Roadblocks.Clear();
        foreach (DualGridTile tile in TileID.TileTypes)
            tile.Init();
        Debug.Log($"({watch.ElapsedMilliseconds} ms) Finished Step 1 Reset".WithColor("#FF6644"));
    }
    private async Task GenerateWorldAsync(bool firstInit, System.Diagnostics.Stopwatch watch)
    {
        for (int s = 0; s <= WorldLoader.totalSteps; ++s)
        {
            switch (WorldLoader.currentStep = s)
            {
                case 0:
                    //Commenting this outm, as the async seems to cause race conditions here
                    //WorldgenStep_Reset(firstInit, watch);
                    break;
                case 1:
                    PlaceNodeLocations();
                    await FrameBudgeter.YieldIfNeeded();
                    ApproximateWorldBounds();
                    await LoadNodesOntoWorld();
                    Debug.Log($"({watch.ElapsedMilliseconds} ms) Finished Loading Nodes Onto World".WithColor("#FF6644"));
                    break;
                case 2:
                    await CreateWorldOuterFill();
                    FinalizeWorldTiles(); // TODO: Look into more pauses
                    Debug.Log($"({watch.ElapsedMilliseconds} ms) Outer Fill and Finalize World Tiles".WithColor("#FF6699"));
                    break;
                case 3:
                    await RealTileMap.Init(FrameBudgeter); // TODO: Look into more pauses towards the end
                    Debug.Log($"({watch.ElapsedMilliseconds} ms) Realmap Generation/Refresh".WithColor("#FFBBEE"));
                    break;
                case 4:
                    if (NatureParent != null)
                        NatureParent.Init();
                    Debug.Log($"({watch.ElapsedMilliseconds} ms) Finished Nature Re-Ordering".WithColor("#44FF77"));
                    break;
                case 5:
                    if (firstInit)
                    {
                        Player.AllPlayers.Clear();
                        foreach (Transform spawnPos in PlayerSpawnPosition)
                        {
                            var p = Instantiate(Main.PrefabAssets.PlayerPrefab, spawnPos.position, Quaternion.identity).GetComponent<Player>();
                            p.InstanceID = Player.AllPlayers.Count;
                            Player.AllPlayers.Add(p);
                            Camera.main.transform.position = new Vector3(p.transform.position.x, p.transform.position.y, Camera.main.transform.position.z);
                            spawnPos.gameObject.SetActive(false);
                        }
                    }
                    else
                    {
                        foreach (Player p in Player.AllPlayers)
                            p.transform.position = PlayerSpawnPosition[p.InstanceID].position;
                    }

                    Tilemap.GetComponent<TilemapRenderer>().enabled = false;
                    int i = 0;
                    foreach (WavePylon pylon in PylonParent.GetComponentsInChildren<WavePylon>())
                    {
                        pylon.name = $"Pylon:{i}";
                        pylon.ProgressionNumber = (byte)i++;
                        Pylons.Add(pylon);
                        Player.ObjectsConsideredForUIInteraction.Add(pylon.gameObject);
                    }
                    foreach (Roadblock rb in RoadblockParent.GetComponentsInChildren<Roadblock>())
                    {
                        rb.name = $"{(rb.IsEndRoadblock ? "EndRoadblock" : "Roadblock")}:{rb.ProgressionLevel}";
                        Roadblocks.Add(rb);
                    }
                    if (Pylons.Count > 0)
                        Pylons.Last().WavesRequired = 1;
                    for(int j = 0; j <  Pylons.Count; j++)
                    {
                        WavePylon p = Pylons[j];
                        p.WavesRequired = GetWavesPerPylon(j + 1);
                    }
                    FinalPylon = PylonParent.GetChild(PylonParent.childCount - 1).GetComponent<WarpPylon>();
                    Player.ObjectsConsideredForUIInteraction.Add(FinalPylon.gameObject);
                    NodeID.ResetNodePositions();
                    Debug.Log($"({watch.ElapsedMilliseconds} ms) Finished Step 2 Reset".WithColor("#AA55FF"));
                    break;
                case 6:
                    Lighting.Setup(RealTileMap.Map, LightingTilemapFront, LightingTilemapBack, OcclusionMap); // TODO: Look adding pauses
                    Debug.Log($"({watch.ElapsedMilliseconds} ms) Finished Lighting".WithColor("#DDFF33"));
                    break;
            }
            await FrameBudgeter.YieldFrame();
        }

        watch.Stop();
        FinishedLoadingWorld = true;
        RunOnceFirstQuest = true;
    }
    public void Start() => FirstInitialization();
    private void ReplaceTransform(ref Transform original, Transform replacement)
    {
        Vector3 originalScale = original.localScale;
        Vector3 originalPos = original.localPosition;
        Destroy(original.gameObject);
        original = replacement;
        original.parent = Tilemap.transform;
        original.localScale = originalScale;
        original.localPosition = originalPos;
    }
    private int ReloadNumber { get; set; } = 0;
    public void ResetTransformParents()
    {
        ReloadNumber++;
        string bonus = ReloadNumber.ToString();
        nodes = new List<Transform>(nodes.GetRange(0, OriginalNodeCount));
        NatureOrderer newOrderer = new GameObject(NatureParent.gameObject.name + bonus).AddComponent<NatureOrderer>();
        GameObject newPylonParent = new(PylonParent.gameObject.name + bonus);
        GameObject newRoadblockParent = new(RoadblockParent.gameObject.name + bonus);
        GameObject newProceduralGenParent = new(ProceduralGenParent.gameObject.name + bonus);
        GameObject newFloorDecorParent = new(FloorDecorParent.gameObject.name + bonus);
        GameObject newBorderDecorParent = new(BorderDecorParent.gameObject.name + bonus);
        ReplaceTransform(ref PylonParent, newPylonParent.transform);
        ReplaceTransform(ref RoadblockParent, newRoadblockParent.transform);
        ReplaceTransform(ref ProceduralGenParent, newProceduralGenParent.transform);
        ReplaceTransform(ref FloorDecorParent, newFloorDecorParent.transform);
        ReplaceTransform(ref BorderDecorParent, newBorderDecorParent.transform);
        Destroy(NatureParent.gameObject);
        NatureParent = newOrderer;
        NatureParent.transform.parent = Tilemap.transform;
    }
    public void ResetAllTilemaps()
    {
        HazardSystem.ClearAll();
        Tilemap.Map.ClearAllTiles();
        DepthTilemap.ClearAllTiles();
        RoadblockTilemap.ClearAllTiles();
        InverseRoadblockMap.ClearAllTiles();
        OcclusionMap.ClearAllTiles();
        LightingTilemapFront.ClearAllTiles();
        LightingTilemapBack.ClearAllTiles();
        WaterCollisionMap.ClearAllTiles();
    }
    /// <summary>
    /// Generates the positions for nodes on the map before they are fully loaded. Uses approximations to find the best spot to place the nodes.
    /// </summary>
    public void PlaceNodeLocations()
    {
        bool hasSpawnedForge = false;
        bool hasSpawnedCrucible = false;
        int nodeCount = NodesToGenerate + nodes.Count + 1; //+1 for the end node
        WorldNode prevNode = null;
        for (int i = 0; i < nodes.Count; ++i) //Assign all nodes that were placed manually in the world in the Unity Editor!
        {
            if (!nodes[i].TryGetComponent(out WorldNode node))
                prevNode = AssignNodeToTransform(nodes[i], i, nodeCount, ref hasSpawnedForge, ref hasSpawnedCrucible);
            else
            {
                NextToGenerate.Enqueue(node);
                prevNode = node;
            }
        }
        if (IsHubWorld)
            return;
        FinalProgNumber = (NodesToGenerate < 1 ? (byte)0 : (byte)(NodesToGenerate - 1)); //Minus 1 as the final node is never cleared. the first node starts cleared
        if (prevNode == null)
            throw new System.Exception("BUBBLE: FAILED TO FIND STARTING PROCEDURAL NODE");
        Vector2 toPrev = Utils.RandCircleEdge();
        for(int i = nodes.Count; i < nodeCount; ++i) //Generate the remaining nodes that are to be generated procedurally.
        {
            Transform t = nodes.Last();
            Vector3 prevPosition = t.position;
            GameObject arbitraryGameObject = new($"ProceduralNode[{i}]");
            arbitraryGameObject.transform.position = prevPosition;
            arbitraryGameObject.transform.parent = ProceduralGenParent;
            WorldNode node = AssignNodeToTransform(arbitraryGameObject.transform, i, nodeCount, ref hasSpawnedForge, ref hasSpawnedCrucible);
            nodes.Add(arbitraryGameObject.transform);
            Rect prev = node.TileMap.GetRect(prevPosition.ToTilePosition(), true, 4);
            Rect current = node.TileMap.GetRect(arbitraryGameObject.transform.position.ToTilePosition(), true, 4);
            float att = (current.width + current.height + prev.width + prev.height) * 0.45f;
            float start = att;
            while (IntersectionCount(current) > 0)
            {
                float r = Utils.RandFloat(-att, att);
                r += Mathf.Sign(r) * 10;
                arbitraryGameObject.transform.position = prevPosition - (Vector3)((toPrev * (att + Utils.RandFloat(30))).RotatedBy(r * Mathf.Deg2Rad));
                current = node.TileMap.GetRect(arbitraryGameObject.transform.position.ToTilePosition(), false, 5);
                if(att > 360)
                    throw new Exception("BUBBLE: FAILED TO PLACE PROCEDURAL NODE");
                att += 2;
            }
            //Debug.Log($"Placing Node [{i}] took {att - start} attempts".WithColor("#5500FF"));
            toPrev = prevPosition - arbitraryGameObject.transform.position;
            toPrev = toPrev.normalized;
            //prevNode = node;
        }
    }
    public int IntersectionCount(Rect r)
    {
        int c = 0;
        int i = 0;
        foreach(WorldNode node in NextToGenerate)
        {
            if (i >= NextToGenerate.Count - 1)
                return c;
            Transform t = nodes[i++];
            Rect prev = node.TileMap.GetRect(t.position.ToTilePosition(), true, 5);
            if(prev.Intersects(r))
                ++c;
        }
        return c;
    }
    public int GetWavesPerPylon(int pylonNumber)
    {
        bool meadow = true; // for now only generate meadow nodes
        if(meadow)
        {
            if (pylonNumber == 3 || pylonNumber == 6) //These are the shop nodes in the meadows!
                return 2;
        }
        return 1;
    }
    public WorldNode AssignNodeToTransform(Transform t, int i, int totalNodes, ref bool hasSpawnedEarlyForge, ref bool hasSpawnedEarlyCrucible)
    {
        t.gameObject.SetActive(false);
        bool shopRoom = false;
        bool largeRoom = false;
        bool? crucibleRoom = false;
        bool? forgeRoom = false;
        bool meadow = true; // for now only generate meadow nodes
        WorldNode node = null;
        if(meadow)
        {
            int roomNumber = i; //Index starts at 1 as room 0 is the starting room
            bool finalRoom = i == totalNodes - 1; //This is the exit node
            //1. 1 wave
            //2. 1 wave
            if (roomNumber == 3) //3. 2 waves + shop + chance for forge
            {
                shopRoom = true;
                if(Utils.RandBool(2))
                {
                    forgeRoom = true;
                    hasSpawnedEarlyForge = true;
                }
            }
            if (roomNumber == 4) //4. 1 wave + forge (if previous room did not have it)
            {
                if(!hasSpawnedEarlyForge)
                    forgeRoom = true;
            }
            if (roomNumber == 5) //5. 1 wave + chance for crucible
            {
                if (Utils.RandBool(2))
                {
                    crucibleRoom = true;
                    hasSpawnedEarlyCrucible = true;
                }
            }
            if (roomNumber == 6) //6. 2 waves + shop + crucible (if previous room did not have it)
            {
                shopRoom = true;
                if (!hasSpawnedEarlyCrucible)
                    crucibleRoom = true;
            }
            if (roomNumber == 7) //7. 1 wave + infectors + forge + crucible
            {
                crucibleRoom = true;
                forgeRoom = true;
            }
            if(roomNumber == 8) // 8. BOSS (no features)
            {
                crucibleRoom = forgeRoom = shopRoom = false;
                largeRoom = true;
            }
            if (finalRoom)
                node = NodeID.GetRandomNodeWithParameters(NodeID.EndNodes, 0);
            else
                node = NodeID.GetRandomNodeWithParameters(NodeID.Nodes, 0, shopRoom, crucibleRoom, largeRoom, forgeRoom);
        }
        if(node != null)
        {
            node.TimesAlreadyPickedForGeneration++;
            NodeID.PreviousNode = node;
            NextToGenerate.Enqueue(node);
        }
        return node;
    }
    public Queue<WorldNode> NextToGenerate { get; private set; } = new();
    private static int Left { get; set; }
    private static int Right { get; set; }
    private static int Top { get; set; }
    private static int Bottom { get; set; }
    public static void GetCorners(out int left, out int right, out int bottom, out int top, int inwardPadding = 5)
    {
        left = Left + inwardPadding;
        right = Right - inwardPadding;
        bottom = Bottom + inwardPadding;
        top = Top - inwardPadding;
    }
    public void ApproximateWorldBounds()
    {
        int left = int.MaxValue;
        int right = int.MinValue;
        int bottom = int.MaxValue;
        int top = int.MinValue;
        int i = 0;
        foreach(WorldNode n in NextToGenerate)
        {
            Transform tr = nodes[i];
            Vector3Int transformPos = tr.position.ToTilePosition(); // new(Mathf.FloorToInt(tr.position.x / 2), Mathf.FloorToInt(tr.position.y / 2));
            n.TileMap.GetCorners(out int l, out int r, out int b, out int t);
            left = Mathf.Min(l + transformPos.x, left);
            right = Mathf.Max(r + transformPos.x, right);
            bottom = Mathf.Min(b + transformPos.y, bottom);
            top = Mathf.Max(t + transformPos.y, top);
            //Debug.Log($"Node[{i}]: L: {left}, R: {right}, B: {bottom}, T: {top}".WithColor("#66FF11"));
            ++i;
        }
        if (nodes.Count <= 0)
            left = right = bottom = top = 0;
        left -= Padding;
        right += Padding;
        bottom -= Padding;
        top += Padding;
        Vector2Int size = new(right - left, top - bottom);
        //Debug.Log($"World Border: L: {left}, R: {right}, B: {bottom}, T: {top}".WithColor("#CC77FF"));
        //Debug.Log($"World size: X: {size.x}, Y: {size.y}".WithColor("#CC77FF"));
        ApproximateSize = new(left, bottom, right - left, top - bottom);
        if (size.x < 1000 && size.y < 1000 && size.x > 0 && size.y > 0)
        {
            tileDataOffset = new Vector2Int(left, bottom);
            tileData = new TileData[size.x, size.y];
            Left = left;
            Right = right;
            Top = top;
            Bottom = bottom;
        }
        else
        {
            throw new System.Exception("BUBBLE: WORLD GENERATED TOO LARGE OR NEGATIVE SIZE. CANCELLING FOR SAFETY");
        }
    }
    public async Task LoadNodesOntoWorld()
    {
        WorldNode prevNode = null;
        byte genNum = 0;
        for(int i = 0; i < nodes.Count; ++i)
        {
            Transform t = nodes[i];
            bool disable = nodes[i].TryGetComponent(out WorldNode _);
            WorldNode node = NextToGenerate.Dequeue();
            node.Generate(t.position, this, genNum, prevNode, disable);
            if (!node.IsSubNode)
                genNum++;
            prevNode = node;
            await FrameBudgeter.YieldIfNeeded();
        }
        if (!IsHubWorld)
            PlaceBonusNodes();
    }
    public void PlaceBonusNodes()
    {
        Vector3Int[] directions = new Vector3Int[] { new (1, 0), new (-1, 0), new (0, 1), new (0, -1) };
        Vector3Int bestLocation = Vector3Int.zero;
        Vector3Int bestEndLocation = Vector3Int.zero;
        byte bestGenOwner = 0;
        int bestValue = 0;
        for(int i = 0; i < 20; ++i)
        {
            Vector3Int randomLocation = new (Utils.RandInt((int)ApproximateSize.xMin + Padding, (int)ApproximateSize.xMax - Padding), Utils.RandInt((int)ApproximateSize.yMin + Padding, (int)ApproximateSize.yMax - Padding));
            int TotalSolidTilesSeen = 0;
            int ReachedEndPoint = 0;
            byte closestGenOwner = 0;
            int exit = int.MaxValue;
            Vector3Int closeEndLocation = Vector3Int.zero;
            for(int j = 0; j < 4; ++j)
            {
                bool hasReachedEndHere = false;
                int solids = 0;
                Vector3Int dir2 = directions[j];
                Vector3Int endLocation = Vector3Int.zero;
                byte genOwner = 0;
                for(int k = 1; k < 80; k += 4)
                {
                    Vector3Int locationToCheck = randomLocation + dir2 * k;
                    ref TileData safe = ref SafeGetTileData(locationToCheck);
                    if (!safe.HasTile || safe.IsSolid)
                    {
                        solids++;
                    }
                    else
                    {
                        if (solids < 6)
                        {
                            --ReachedEndPoint;
                            break;
                        }
                        genOwner = safe.ProgressionNumber;
                        hasReachedEndHere = true;
                        ReachedEndPoint++;
                        solids += 20;
                        endLocation = locationToCheck;
                        break;
                    }
                }
                if (hasReachedEndHere)
                {
                    if(solids < exit)
                    {
                        exit = solids;
                        closestGenOwner = genOwner;
                        closeEndLocation = endLocation;
                    }
                    TotalSolidTilesSeen += solids;
                }
            }
            int value = TotalSolidTilesSeen * ReachedEndPoint;
            if(bestValue < value)
            {
                bestValue = value;
                bestLocation = randomLocation;
                bestGenOwner = closestGenOwner;
                bestEndLocation = closeEndLocation;
            }
            //GameObject n2 = new($"SecretRoom[{value},{ReachedEndPoint}]");
            //n2.transform.position = randomLocation * 2;
            //n2.transform.parent = ProceduralGenParent;
        }
        GameObject n = new($"TrueSecretRoom[{bestValue}]");
        n.transform.position = bestLocation * 2;
        n.transform.parent = ProceduralGenParent;

        WorldNode node = NodeID.GetRandomNodeWithParameters(NodeID.SecretNodes, 0, null, null, null, null);
        node.Generate(n.transform.position, this, (byte)(MathF.Min(FinalProgNumber, bestGenOwner + 1)), null, false);

        Vector2 dir = (Vector2)n.transform.position - new Vector2(bestEndLocation.x, bestEndLocation.y);
        node.GeneratePath(new Vector2(bestEndLocation.x, bestEndLocation.y) * 2, (Vector2)n.transform.position - dir.normalized * 10, false, -1);
    }
    public async Task CreateWorldOuterFill()
    {
        FastNoiseLite Noise = new();
        Noise.SetNoiseType(FastNoiseLite.NoiseType.Cellular);
        Noise.SetFractalType(FastNoiseLite.FractalType.PingPong);
        Noise.SetCellularDistanceFunction(FastNoiseLite.CellularDistanceFunction.EuclideanSq);
        Noise.SetSeed(1337);
        Noise.SetFrequency(0.04f);
        FastNoiseLite Noise2 = new();
        Noise2.SetNoiseType(FastNoiseLite.NoiseType.Cellular);
        Noise2.SetFractalType(FastNoiseLite.FractalType.PingPong);
        Noise2.SetCellularDistanceFunction(FastNoiseLite.CellularDistanceFunction.EuclideanSq);
        Noise2.SetSeed(6767);
        Noise2.SetFrequency(0.03f);

        World.GetCorners(out int left, out int right, out int bottom, out int top);
        //Replacing these singular set tile statements with a list of replace tile statements did not actually speed up the process (unlike the other optimizations), though maybe that is because it was erroneously adding elements multiple times. Either way im not gonna change this for now.
        // List<TileChangeData> roadblockChanges = new();
        for (int passNum = 0; passNum < 2; ++passNum)
        {
            for (int i = left; i < right; i++)
            {
                for (int j = bottom; j < top; j++)
                {
                    await FrameBudgeter.YieldIfNeeded();
                    Vector3Int pos = new(i, j);
                    if (passNum == 0)
                    {
                        if (!HasTile(pos))
                        {
                            float f1 = Noise.GetNoise(i, j);
                            float f2 = Noise2.GetNoise(i, j);
                            int level = f2 > 0.5f || f2 < -0.5f ? 2 : 1;
                            if (level == 1)
                            {
                                World.SetTile(pos, f1 < 0.2f && f1 > -0.2f ? TileID.Dirt : TileID.Grass, level);
                            }
                            else if(level == 2)
                            {
                                World.SetTile(pos, f1 < 0.2f && f1 > -0.2f ? TileID.DirtWall : TileID.GrassWall, level);
                            }
                        }
                        else
                        {
                            LiquidSetterAsync(pos);
                        }
                        //if (SolidTile(pos))
                        //{
                        //    if (Instance.LightingTilemapFront != null && Instance.LightingTilemapBack != null) //This is also used for occlusion so it is obtained when typically setting up the tile maps... Additionally, it could be used to check for solid tiles quicker, but im not certain if it is faster (NEEDS TESTING)
                        //    {
                        //        Instance.LightingTilemapFront.SetTile(pos, DepthTile);
                        //        Instance.LightingTilemapBack.SetTile(pos, DepthTile);
                        //    }
                        //}
                    }
                    else if (passNum == 1)
                    {
                        DataHandlerAsync(pos);
                    }
                }
            }
        }
    }
    private void LiquidSetterAsync(Vector3Int pos)
    {
        ref TileData data = ref UnsafeGetTileData(pos);
        if (data.IsLiquid)
            WaterCollisionMap.SetTile(pos, WaterCollisionTile);
    }
    private void DataHandlerAsync(Vector3Int pos)
    {
        ref TileData data = ref UnsafeGetTileData(pos);
        if (data.IsRoadblock && !data.IsSolid)
        {
            Vector3Int tleft = new(pos.x - 1, pos.y);
            Vector3Int tright = new(pos.x + 1, pos.y);
            Vector3Int ttop = new(pos.x, pos.y + 1);
            Vector3Int tbot = new(pos.x, pos.y - 1);
            Color c = RoadblockColor(data.ProgressionNumber);
            if (SolidTile(tleft))
                RoadblockTilemap.SetTile(new(tleft, DepthTile, c, Matrix4x4.identity), true);
            if (SolidTile(tright))
                RoadblockTilemap.SetTile(new(tright, DepthTile, c, Matrix4x4.identity), true);
            if (SolidTile(ttop))
                RoadblockTilemap.SetTile(new(ttop, DepthTile, c, Matrix4x4.identity), true);
            if (SolidTile(tbot))
                RoadblockTilemap.SetTile(new(tbot, DepthTile, c, Matrix4x4.identity), true);
            //ref TileData left = ref UnsafeGetTileData(pos.x - 1, pos.y);
            //ref TileData right = ref UnsafeGetTileData(pos.x + 1, pos.y);
            //ref TileData top = ref UnsafeGetTileData(pos.x, pos.y + 1);
            //ref TileData bot = ref UnsafeGetTileData(pos.x, pos.y - 1);
            //Color c = RoadblockColor(data.ProgressionNumber);
            //if (left.IsSolid && left.ProgressionNumber == 0)
            //    RoadblockTilemap.SetTile(new(new Vector3Int(pos.x - 1, pos.y), DepthTile, c, Matrix4x4.identity), true);
            //if (right.IsSolid && right.ProgressionNumber == 0)
            //    RoadblockTilemap.SetTile(new(new Vector3Int(pos.x + 1, pos.y), DepthTile, c, Matrix4x4.identity), true);
            //if (top.IsSolid && top.ProgressionNumber == 0)
            //    RoadblockTilemap.SetTile(new(new Vector3Int(pos.x, pos.y + 1), DepthTile, c, Matrix4x4.identity), true);
            //if (bot.IsSolid && bot.ProgressionNumber == 0)
            //    RoadblockTilemap.SetTile(new(new Vector3Int(pos.x, pos.y - 1), DepthTile, c, Matrix4x4.identity), true);
        }
        if (data.TileType.CountsAsWall())
        {
            var myWall = data.TileType;
            var myTile = data.TileType.MyTileVariant();
            ref TileData dataTwiceBelow = ref GetTileData(pos.x, pos.y - 2);
            ref TileData dataBelow = ref GetTileData(pos.x, pos.y - 1);
            ref TileData dataAbove = ref GetTileData(pos.x, pos.y + 1);
            var tileAbove = dataAbove.TileType;
            var tileBelow = dataBelow.TileType;
            //Rules:
            //To be considered a tall wall, the tile below must be the same as me, or already be an existing 2x height wall tile.
            bool tileBelowIsWall = dataBelow.TileHeightLevel == 2;
            bool tileBelowIsSame = tileBelow == myWall || (tileBelow == myTile && tileBelowIsWall);
            bool tileBelowIsAlreadyFloor = tileBelow != null && !tileBelow.CountsAsWall() && dataBelow.TileHeightLevel == 2;
            if (tileBelowIsWall && (tileBelowIsSame || tileBelowIsAlreadyFloor))
            {
                SetTile(new Vector3Int(pos.x, pos.y), myTile, 2);
            }
            else
            {
                //Shorten the tile to a 1x height wall if the tile above is not the same as me
                bool tileAboveIsDifferent = tileAbove != myWall && (tileAbove != myTile || dataAbove.TileHeightLevel != 2);
                if (tileAboveIsDifferent)
                    SetTile(new Vector3Int(pos.x, pos.y), myTile, 1);
            }
        }
        //else if(passNum == 2 && !data.IsRoadblock)
        //{
        //    if(!SolidTile(pos))
        //        Instance.InverseRoadblockMap.SetTile(new(pos, DepthTile, Color.white, Matrix4x4.identity), true);
        //}
        //Instance.RoadblockTilemap.SetTile(new(pos, DepthTile, Color.white, Matrix4x4.identity), true);
    }
    public void FinalizeWorldTiles()
    {
        World.GetCorners(out int left, out int right, out int bottom, out int top);
        int width = right - left;
        int height = top - bottom;
        int totalCells = width * height;
        Vector3Int[] positionsArray = new Vector3Int[totalCells];
        TileBase[] trueTilesArray = new TileBase[totalCells];
        int writeIndex = 0;
        for (int i = left; i < right; i++)
        {
            for (int j = bottom; j < top; j++)
            {
                ref TileData data = ref World.UnsafeGetTileData(i, j);
                if (data.TileType != null)
                {
                    positionsArray[writeIndex] = new Vector3Int(i, j);
                    trueTilesArray[writeIndex] = data.TileType.TileType(data.IsSolid);
                }
                ++writeIndex;
            }
        }
        RealTileMap.Map.SetTiles(positionsArray, trueTilesArray);
    }
    /// <summary>
    /// This keeps track of elapsed time for the purpose of visual effects. Do not use for stuff that requires more precise logic
    /// </summary>
    public static float GlobalTimeElapsedCounter = 0.0f;
    public void Update()
    {
        m_Instance = this;
#if UNITY_EDITOR
        if (Input.GetKey(KeyCode.LeftShift) && Input.GetKeyDown(KeyCode.R) && Main.DebugCheats)
            ResetWorld(false);
#endif
        Lighting.Update();
        GlobalTimeElapsedCounter += Time.deltaTime;
        Main.UpdateGlobalAnimator();

        if(RunOnceFirstQuest)
        {
            RunOnceFirstQuest = false;
            if(IsHubWorld)
            {
                WaveMeter.Instance.AddQuest(new Quest.QuestData("Teleport to the unstable area,", "Distance: 0", Quest.QuestType.Escape));
            }
            else
            {
                WaveMeter.Instance.AddQuest(new Quest.QuestData("Activate the first Pylon,", "Distance: 0", Quest.QuestType.ActivatePylon));
            }
        }
    }
    public void LateUpdate()
    {
        Lighting.LateUpdate();
        if (!FinishedLoadingWorld)
            return;
        float vOffset = -0.475f + Mathf.Sin(GlobalTimeElapsedCounter * 0.75f) * 0.025f;
        foreach (var map in WorldTilemap.LiquidMaps)
            map.transform.localPosition = new Vector3(map.transform.localPosition.x, vOffset, map.transform.localPosition.z);

        //Decor is offset by some amount that might be different (will test later)
        vOffset -= 0.5f;
        LiquidDecorParent.transform.localPosition = new Vector3(LiquidDecorParent.transform.localPosition.x, vOffset, LiquidDecorParent.transform.localPosition.z);
    }
    public void FixedUpdate()
    {
        HazardSystem.FixedUpdate();
    }
}