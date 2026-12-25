using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
public static class EnemyID
{
    public class StaticEnemyData
    {
        public string SaveTag { get; set; }
        public StaticEnemyData(string saveTag)
        {
            SaveTag = saveTag;
            LoadData();
        }
        public void LoadData() //Only called on load
        {
            TimesKilled = PlayerData.GetInt($"{SaveTag}_0", 0);
            TimesKilledSkull = PlayerData.GetInt($"{SaveTag}_1", 0);
        }
        public void SaveData() //Called when an enemy is killed
        {
            PlayerData.SaveInt($"{SaveTag}_0", TimesKilled);
            PlayerData.SaveInt($"{SaveTag}_1", TimesKilledSkull);
        }
        public Sprite CardBG;
        public int TimesKilled { get; set; } = 0;
        public int TimesKilledSkull { get; set; } = 0;
        public int Rarity { get; set; } = 0;
        public float Cost { get; set; } = 0;
        public float WaveNumber { get; set; } = 1;
        public float BaseMaxLife { get; set; } = 10;
        public float BaseMinCoin { get; set; } = 1;
        public float BaseMaxCoin { get; set; } = 1;
        public float BaseMinGem { get; set; } = 0;
        public float BaseMaxGem { get; set; } = 1;
        public bool BossEnemy { get; set; } = false;
        public bool Unlocked => TimesKilled > 0;
        public EnemyDescription EnemyDescription { get; set; }
        public GameObject OriginalPrefab;
    }
    public static Dictionary<int, StaticEnemyData> EnemyData { get; private set; } = new();
    public static List<Enemy> SpawnableEnemiesList { get; private set; } = new();
    public static List<Enemy> AllEnemiesList { get; private set; } = new();
    public static int MaxRandom => SpawnableEnemiesList.Count;
    public static int Max => CurrentIndex;
    private static int CurrentIndex = 0;
    public static GameObject LoadNPC(string str, bool SpawnList = true)
    {
        GameObject prefab = Resources.Load<GameObject>($"NPCs/{str}");
        Enemy e = prefab.GetComponent<Enemy>();
        string saveTag = e.name;
        var d = new StaticEnemyData(saveTag);
        e.InitStaticDefaults(ref d);
        d.EnemyDescription = new(e);
        EnemyData.Add(CurrentIndex, d);
        e.SetIndexInAllEnemyArray(CurrentIndex++);
        AllEnemiesList.Add(e);
        if (SpawnList)
            SpawnableEnemiesList.Add(e);
        d.OriginalPrefab = prefab;
        //Might be a good idea to standardize collider initialization in the future, though right now its not quite doable since many enemies have different functioning colliders (like the Boxer or any of the old legacy enemies)
        //if(e is not Boxer)
        //{
        //    foreach(Collider2D collider in e.GetComponents<Collider2D>())
        //    {
        //        if(collider.isTrigger)
        //        {
        //            collider.includeLayers = LayerMask.GetMask("Player", "Proj");
        //        }
        //        else
        //        {
        //            collider.includeLayers = LayerMask.GetMask("World", "Water", "WorldObj", "NPC");
        //        }
        //        collider.excludeLayers = collider.includeLayers; //opposite of includeLayers
        //    }
        //}
        return prefab;
    }
    public static readonly GameObject PortalPrefab = Resources.Load<GameObject>("NPCs/Portal");
    public static readonly GameObject OldDuck = LoadNPC("Old/EnemyDuck");
    public static readonly GameObject OldLeonard = LoadNPC("Old/EnemyLaserDuck");
    public static readonly GameObject OldFlamingo = LoadNPC("Old/EnemyFlamingo");
    public static readonly GameObject OldSoap = LoadNPC("Old/EnemySoap");
    public static readonly GameObject OldSmallSoap = LoadNPC("Old/EnemySoapTiny", false);
    public static readonly GameObject Chicken = LoadNPC("Chicken/Chicken");
    public static readonly GameObject Gatligator = LoadNPC("Gatligator/Gatligator");
    public static readonly GameObject Crow = LoadNPC("Crow/Crow");
    public static readonly GameObject Ent = LoadNPC("Ent/Ent");
    public static readonly GameObject Infector = LoadNPC("Infectors/Infector");
    public static readonly GameObject RockSpider = LoadNPC("Rock/RockSpider");
    public static readonly GameObject Sentinel = LoadNPC("Sentinel/Sentinel");
    public static readonly GameObject RockGolem = LoadNPC("Rock/Golem/RockGolem");
    public static readonly GameObject SuperSentinel = LoadNPC("Sentinel/SuperSentinel");
    public static readonly GameObject IceGolem = LoadNPC("IceGolem/IceGolem");
    public static readonly GameObject Peaclock = LoadNPC("Peaclock/Peaclock");
    public static readonly GameObject Snobble = LoadNPC("Snobble/Snobble");
    public static readonly GameObject BoxerEnemy = LoadNPC("Boxer/Boxer");
    public static readonly GameObject BirdKnightBoss = LoadNPC("Boss/Knights/BirdKnight", false);
    public static readonly GameObject HumanKnightBoss = LoadNPC("Boss/Knights/HumanKnight", false);
    public static readonly GameObject EntKnightBoss = LoadNPC("Boss/Knights/EntKnight", false);
}
public class Enemy : Entity, IImpactedByProjIFrames
{
    public virtual bool Airborne => false;
    public virtual bool Amphibious => false;
    public virtual TilePathfinding.PathfindingType PathfindingType()
    {
        if (Airborne)
            return TilePathfinding.PathfindingType.Air;
        if (Amphibious)
            return TilePathfinding.PathfindingType.Liquid;
        return TilePathfinding.PathfindingType.Ground;
    }
    public virtual float MoveSpeed => 0.15f;
    public virtual float Inertia => 0.95f;
    public bool HasLineOfSightWithTarget { get; protected set; } = false;
    public bool HasShootingLineOfSight { get; protected set; } = false;
    public Player Target { get; private set; } = null;
    public void TargetAcquisitionUpdate()
    {
        if (IsDummy)
            return;
        Target = Player.FindClosest(transform.position, out Vector2 _, out float _);
        HasLineOfSightWithTarget = Utils.HasClearLOSIncludeWaterAsBlocker(Target.Position, transform.position);
        HasShootingLineOfSight = Utils.HasClearLOS(Target.Position, transform.position);
    }
    public Vector2 GetPathfindingToPlayerNorm()
    {
        bool canSee;
        if (Amphibious || Airborne)
            canSee = HasShootingLineOfSight;
        else
            canSee = HasLineOfSightWithTarget;
        return canSee ? (Target.Position - (Vector2)transform.position).normalized : TilePathfinding.BestPathToPlayer(transform.position, PathfindingType());
    }
    public EnemyDescription MyDescription => StaticData.EnemyDescription;
    public string Name()
    {
        return MyDescription.Name.WithRarityColor(GetRarity() - 1, this is Infector);
    }
    #region Champion
    public virtual bool CanBeRandomlyInfected()
    {
        return true;
    }
    public virtual float InfectionSpeedMultiplier()
    {
        return 1.0f;
    }
    public float ActionCounter { get; set; } = 0;
    public float ChampionSpeedBonus { get; protected set; } = 0;
    public float OtherSpeedBonus { get; protected set; } = 0;
    public float FreezeMultiplier { get; set; } = 1;
    private float FreezeFollower { get; set; } = 0;
    public bool FullyFrozen { get; private set; } = false;
    public float ActSpeed { get; private set; } = 1;
    public int ChampionType { get; set; } = -1;
    public float ChampionDefenseBonus { get; set; } = 0;
    public bool InfectionTarget { get; set; } = false;
    public bool IsInfected => InfectionTarget && ChampionType != -1;
    private float outlineThreshold = 0.0125f;
    public bool HasBeenImplantedOnce { get; set; } = false;
    private bool HasBeenFrozenOnce { get; set; } = false;
    public int TarStacks { get; set; } = 0;
    public int DefenseStacks { get; set; } = 0;
    public void ImplantChampion(Infector Infector)
    {
        if (Infector != null)
        {
            for (int i = 0; i < 30; i++)
            {
                Vector2 circular = new Vector2(6, 0).RotatedBy(Mathf.PI * i / 15f);
                ParticleManager.NewParticle(Infector.transform.position, 0.5f, circular, 0.3f, 0.75f, ParticleManager.ID.Trail, Color.red);
                ParticleManager.NewParticle(Infector.transform.position, Utils.RandFloat(4, 7), circular * Utils.RandFloat(2), 0.5f, 1f, ParticleManager.ID.Pixel, Color.red);
            }
        }
        ImplantTimer = 1;
        if(Infector != null)
        {
            ChampionType = 0;
            ChampionSpeedBonus = 1;
        }
        else //Natural from pandemic ascenscion
        {
            ChampionType = 0;
            ChampionSpeedBonus = 0.5f;
        }
        ChampionSpeedBonus *= InfectionSpeedMultiplier();
        //Basically heal after being implanted
        float originalMax = (int)(MaxLife / 2);
        MaxLife += originalMax;
        Life += originalMax;
        ImplantShader();
        foreach (SpriteRenderer renderer in GetChildRenderers())
        {
            renderer.material.SetFloat("_IsInfected", 1);
            renderer.material.SetFloat("_OutlineSize", 0.5f);
        }
        if(Infector != null)
            OnImplantChampion(Infector);
    }
    public virtual Vector3 CrownPositionOffset()
    {
        return Vector3.zero;
    }
    public virtual void OnImplantChampion(Infector Infector)
    {

    }
    public virtual void ModifyInfectionShaderProperties(ref Color outlineColor, ref Color inlineColor, ref float inlineThreshold, ref float outlineSize, ref float additiveColorPower)
    {

    }
    public void ImplantShader()
    {
        if(HasBeenImplantedOnce)
            return;
        Color outlineColor = new(1, 0, 0);
        Color inlineColor = new(0.275f, 0, 0);
        float inlineThreshold = 0.2f;
        float additiveColorPower = 0.1f;
        ModifyInfectionShaderProperties(ref outlineColor, ref inlineColor, ref inlineThreshold, ref outlineThreshold, ref additiveColorPower);
        foreach (SpriteRenderer renderer in GetChildRenderers())
        {
            renderer.material = Main.TextureAssets.InfectorShader;
            renderer.material.SetColor("_OutlineColor", outlineColor);
            renderer.material.SetColor("_InnerColor", inlineColor);
            renderer.material.SetFloat("_InlineThreshold", inlineThreshold);
            renderer.material.SetFloat("_AdditivePower", additiveColorPower);
        }
        HasBeenImplantedOnce = true;
    }
    private float ImplantTimer = 1f;
    public void UpdateImplantShader()
    {
        if(HasBeenFrozenOnce)
        {
            foreach (SpriteRenderer renderer in GetChildRenderers())
                renderer.material.SetFloat("_FreezeStrength", FreezeFollower);
        }
        if (ImplantTimer == -1 || ChampionType == -1)
            return;
        ImplantTimer -= Time.fixedDeltaTime * 7f;
        if (ImplantTimer < 0)
            ImplantTimer = 0;
        foreach (SpriteRenderer renderer in GetChildRenderers())
        {
            renderer.material.SetFloat("_OutlineSize", Mathf.Lerp(outlineThreshold, 0.5f, ImplantTimer * ImplantTimer));
        }
        if (ImplantTimer <= 0)
        {
            foreach (SpriteRenderer renderer in GetChildRenderers())
                renderer.material.SetFloat("_OutlineSize", outlineThreshold);
            ImplantTimer = -1;
        }
    }
    #endregion
    public void SetIndexInAllEnemyArray(int i) => IndexInAllEnemyArray = i;
    public int GetIndex() => IndexInAllEnemyArray;
    [SerializeField]
    private int IndexInAllEnemyArray = -1; //This must be a field, not a property, as fields are naturally cloned over from spawn from the initial prefab
    public EnemyID.StaticEnemyData StaticData => EnemyID.EnemyData[IndexInAllEnemyArray];
    public virtual void InitStatics(ref EnemyID.StaticEnemyData data)
    {

    }
    public void InitStaticDefaults(ref EnemyID.StaticEnemyData data)
    {
        data.Cost = 1;
        data.Rarity = 1;
        InitStatics(ref data);
        if (data.CardBG == null)
            data.CardBG = Resources.Load<Sprite>("UI/Background");
    }
    public BoxCollider2D MyCollider;
    public CircleCollider2D MyWorldCollider;
    public Transform MyShadow;
    public SpriteRenderer MyShadowRenderer { get; protected set; }
    public SpriteRenderer MyAmphibiousShadowRenderer { get; protected set; }
    public Color MyShadowDefaultColor { get; protected set; }
    public sealed override void Init()
    {
        TargetAcquisitionUpdate();
        SetUpStats();
        OnSpawn();
        if(MyCollider == null)
            MyCollider = GetComponent<BoxCollider2D>();
        ShadowSetup();
    }
    private void ShadowSetup()
    {
        if(MyShadow == null && transform.childCount > 1) //second child is typically the shadow, for now. Can be specified when serialized
            MyShadow = transform.GetChild(1);
        if (MyShadow != null && MyShadow.childCount > 1) //Shadow sprite renderer should be the second nested element below the tile collider
        {
            MyWorldCollider = MyShadow.GetChild(0).GetComponent<CircleCollider2D>();
            MyShadowRenderer = MyShadow.GetChild(1).GetComponent<SpriteRenderer>();
            MyShadowDefaultColor = MyShadowRenderer.color;
            if(MyShadow.childCount > 2)
            {
                if(!StaticData.BossEnemy || Amphibious) //Currently boss aura sits below the main shadow, so it is the 2nd child in this situation
                {
                    MyAmphibiousShadowRenderer = MyShadow.GetChild(2).GetComponent<SpriteRenderer>();
                    MyAmphibiousShadowRenderer.color = MyAmphibiousShadowRenderer.color.WithAlpha(0);
                }
                else //Boss aura
                {
                    if(IsDummy)
                        MyShadow.GetChild(2).gameObject.SetActive(false);
                }
            }
        }
    }
    public virtual void OnSpawn()
    {

    }
    public virtual void ModifyUIOffsets(ref Vector2 offset, ref float scale)
    {

    }
    public void SetUpStats()
    {
        Life = MaxLife = StaticData.BaseMaxLife;
        MinCoins = StaticData.BaseMinCoin;
        MaxCoins = StaticData.BaseMaxCoin;
    }
    public void ScaleHealth()
    {
        Life = (int)(Life * WaveDirector.EnemyScalingFactor + 0.5f);
        if (IsSkull && !IsBoss) //Bosses dodge the health scaling for now to make the health in compendium more accurate
            Life *= 2;
    }
    public static Enemy Spawn(GameObject EnemyPrefab, Vector2 position, bool skull = false, bool isDummy = false, bool? spawnInfected = null)
    {
        Enemy e = Instantiate(EnemyPrefab, position, Quaternion.identity, Main.GenericSuperParent).GetComponent<Enemy>();
        e.IsDummy = isDummy;
        e.SetSkullEnemy(skull);
        if(!e.HasCalledInit)
        {
            e.Init();
            e.HasCalledInit = true;
        }
        e.ScaleHealth();
        bool canSpawnInfected = e.CanBeRandomlyInfected() && !e.IsBoss;
        if (Player.AscensionModifiers.Pandemic && ((!spawnInfected.HasValue && canSpawnInfected) || (spawnInfected.HasValue && spawnInfected.Value)) && !e.IsDummy)
        {
            float championChance = Math.Min(0.25f, 0.05f + 0.01f * WaveDirector.WaveNum);
            if (Utils.RollWithLuck(championChance) || (spawnInfected.HasValue && spawnInfected.Value))
            {
                e.InfectionTarget = true;
                e.ImplantChampion(null);
            }
        }
        return e;
    }
    public static HashSet<Enemy> Enemies = new();
    public static Enemy FindClosest(Vector3 position, float searchDistance, out Vector2 norm, bool requireNonImmune = true, params Enemy[] ignore)
    {
        Enemy e = FindClosest(position, searchDistance, out Vector2 newNorm, ignore.ToList(), requireNonImmune);
        norm = newNorm;
        return e;
    }
    public static Enemy FindClosest(Vector3 position, float searchDistance, out Vector2 norm, List<Enemy> ignore, bool requireNonImmune = true, bool requireNonHost = false, bool needsLOS = false)
    {
        searchDistance *= searchDistance;
        norm = Vector2.zero;
        Enemy best = null;
        foreach (Enemy e in Enemies)
        {
            Vector3 enemyPos = e.MyCollider.bounds.center;
            Vector2 toDest = enemyPos - position;
            float dist = toDest.sqrMagnitude;
            bool hasLOS = !needsLOS;
            if (!hasLOS)
            {
                float distance = toDest.magnitude;
                float startingDist = distance;
                hasLOS = Utils.HasClearLOS(position, enemyPos);
            }
            //Debug.Log(e.tag);
            if (dist <= searchDistance && 
                (!requireNonImmune || e.UniversalImmuneFrames <= 0) && 
                (!requireNonHost || (!e.InfectionTarget && e is not Infector && e.ViableInfectionTarget())) && hasLOS && !e.AlreadyDead)
            {
                bool blackListed = ignore != null && ignore.Contains(e);
                if (!blackListed)
                {
                    best = e;
                    searchDistance = dist;
                    norm = toDest;
                }
            }
        }
        norm = norm.normalized;
        return best;
    }
    public void DeathParticles(int count = 10, float size = 0, Color c = default)
    {
        BoxCollider2D c2D = MyCollider;
        for (int i = 0; i < count; i++)
        {
            Vector2 randPos = c2D.bounds.min + new Vector3(c2D.bounds.extents.x * Utils.RandFloat(1), c2D.bounds.extents.y * Utils.RandFloat(1));
            ParticleManager.NewParticle(randPos, size * Utils.RandFloat(0.9f, 1.1f), Utils.RandCircle(1) * Utils.RandFloat(4, 12) + Vector2.up * Utils.RandFloat(3), 3, .75f, 1, c);
        }
    }
    private bool JustSpawnedIn = true;
    public int FramesAlive { get; private set; } = 0;
    public bool IsDummy { get; private set; }
    public void HurtColorUpdate()
    {
        if (DamageTaken > 0)
        {
            UpdateRendererColor(Color.Lerp(Color.white, Color.red, 0.8f), Utils.DeltaTimeLerpFactor(0.05f + DamageTaken / 500f));
            DamageTaken -= 20f * Time.deltaTime;
        }
        else
        {
            DamageTaken = 0;
            float dtlf = Utils.DeltaTimeLerpFactor(0.1f);
            if (TarStacks > 0)
                UpdateRendererColorToAugmentedDefault(dtlf, ColorHelper.KingOilColor, .5f);
            else
                UpdateRendererColorToDefault(dtlf);
        }
    }
    private void ResetBuffStats()
    {
        BuffDetonatedCounter -= Time.fixedDeltaTime;
        TarStacks = 0;
    }
    /// <summary>
    /// Ran before fixed update stuff in Enemy <br></br>
    /// Return false to skip most normal enemy update behaviors <br></br>
    /// Right now, only used for enemies with special spawn animations (Knight Bosses)
    /// </summary>
    /// <returns></returns>
    public virtual bool PreFixedUpdate()
    {
        return true;
    }
    public sealed override void OnFixedUpdate()
    {
        if (IsDummy)
        {
            UIAI();
            return;
        }
        else
        {
            if (!PreFixedUpdate())
                return;
            ResolveDamageBuffer();
        }
        if (JustSpawnedIn)
        {
            if (IsBoss)
            {
                BossHealthBar.Spawn(this);
                WaveDirector.BossEnemiesActive += 1;
                WaveDirector.SkullEnemiesActive += 1;
                WaveDirector.BossHealthMax += MaxLife;
                WaveDirector.BossHealthTotal += Life;
                //Maybe it should be scaled? But right now bosses will not spawn in waves, so they will not be scaled separately.
                //transform.localScale = new Vector3(1.14f, 1.14f, transform.localScale.z);
            }
            else if (IsSkull)
            {
                MinCoins += 4;
                MaxCoins += 4;
                transform.localScale = new Vector3(1.14f, 1.14f, transform.localScale.z);
                BossHealthBar.Spawn(this);
                WaveDirector.SkullEnemiesActive += 1;
            }
            Enemies.Add(this);
            UpdateRendererColor(new Color(1, 0, 0, 0), 1);
            JustSpawnedIn = false;
        }
        else
        {
            if(IsBoss)
            {
                WaveDirector.BossHealthTotal += Life;
            }
            ++FramesAlive;
        }
        if (FramesAlive % 5 == 0)
            TargetAcquisitionUpdate();
        ResetBuffStats();
        DefenseStacks = 0; //Defense stacks is reset in buff
        UpdateBuffs();
        if (ChampionType != -1 || HasBeenImplantedOnce)
            UpdateImplantShader();
        int actCount = 0;
        if(FreezeMultiplier != 1 || HasBeenFrozenOnce)
        {
            if(!HasBeenFrozenOnce)
            {
                ImplantShader();
                HasBeenFrozenOnce = true;
            }
            else
            {
                float inverseFreeze = Mathf.Clamp01(1 - FreezeMultiplier);
                float freezeTarget = 0.5f * Mathf.Sqrt(inverseFreeze) + 0.5f * (inverseFreeze * inverseFreeze * inverseFreeze);
                FreezeFollower = Mathf.Lerp(FreezeFollower, freezeTarget, 0.125f);
            }
            FullyFrozen = FreezeMultiplier <= 0.05f;
        }
        ActSpeed = Mathf.Max((1 + ChampionSpeedBonus + OtherSpeedBonus) * FreezeMultiplier, 0);
        FreezeMultiplier = 1; //Reset after applying

        bool ForceRunOnce = ActSpeed == 1;
        if (!ForceRunOnce)
            ActionCounter += ActSpeed;
        else
            ActionCounter = 1.001f;
        if(!ForceRunOnce)
        {
            RB.position -= RB.velocity * Time.fixedDeltaTime;
        }
        while (ActionCounter >= 1)
        {
            if(!ForceRunOnce)
                RB.position += RB.velocity * Time.fixedDeltaTime;
            if (TarStacks > 0)
            {
                float slowDown = 0.1f + 0.1f * TarStacks + Player.Instance.BonusTarSlow;
                float postProcessSlowdown = slowDown / (slowDown + 0.8f);
                RB.position -= postProcessSlowdown * Time.fixedDeltaTime * RB.velocity;
            }
            AI();
            if(Amphibious)
                WaterUpdate();
            Animate();
            ActionCounter -= 1;
            actCount++;
            if (ForceRunOnce)
                break;
        }
        if (!World.NonSolidTileSafe(transform.position) || (World.SafeGetTileData(World.RealPosToTilePos(transform.position)).IsLiquid && !Airborne && !Amphibious))
        {
            bool collidersOn = MyWorldCollider != null && MyWorldCollider.enabled;
            if(collidersOn)
            {
                Vector2 offset = Vector2.zero;
                if(MyShadow != null)
                    offset = (Vector2)MyShadow.localPosition + MyWorldCollider.offset;
                PushIntoClosestPossibleTile(transform, RB, 10, false, pushWhenInWater: !Airborne, offset: offset);
            }
        }
        if(TarStacks > 0)
        {
            if(TryGetBuff<Tarred>(out Tarred buff) && buff.BuffStack.Count > 0) 
            {
                int duration = (int)(buff.BuffStack[0].x * 50); //leave a trail of half the application duration
                if (duration > 100) //If the buff has more than 1 seconds remaining, 
                {
                    float scaleDowner = duration > 200 ? 1.0f : (duration - 100) / 100f;
                    HazardSystem.AddHazard(MyShadow.position, HazardSystem.HazardType.Oil, duration, Mathf.Sqrt(Mathf.Abs(transform.localScale.x)) * 0.7f * scaleDowner, 0, false);
                }
            }
        }
        if(!Airborne)
        {
            if (HazardSystem.GetHazard(transform.position, out HazardSystem.Hazard hazard))
            {
                if (hazard.Type == HazardSystem.HazardType.Oil && hazard.Duration > 100 && BuffDetonatedCounter <= 0) //If you step into a trial with 1 seconds remaining, get a buff of the duration
                    AddBuff<Tarred>(hazard.Duration * 0.01f, TarStacks > 0 ? 0 : 1);
            }
        }
    }
    public bool AlreadyDead = false;
    private void SetDead() => AlreadyDead = true;
    public bool FirstStrike { get; protected set; } = true;
    public sealed override void OnHurtByProjectile(Projectile proj)
    {
        if (proj.SpecializedImmuneFrames.Contains(this) || proj.Penetrate == 0 || !SpawnedIn || proj.Damage <= 0)
            return;
        bool piercingProjectile = proj.Penetrate > 1 || proj.Penetrate == -1;
        if (piercingProjectile && UniversalImmuneFrames > 0)
            return;
        if (proj.Friendly && !AlreadyDead)
        {
            Player projOwner = proj.PlayerOwner;
            bool InstantKill = projOwner.RemoveBuff<LightningBottle>(1);
            if (IsBoss)
                InstantKill = false;
            if (InstantKill)
            {
                if(IsSkull)
                {
                    Type myType = this.GetType();
                    if (!Player.DifferentTypesOfSkullEnemiesZappedThisRun.Contains(myType))
                        Player.DifferentTypesOfSkullEnemiesZappedThisRun.Add(myType);
                    if (Player.DifferentTypesOfSkullEnemiesZappedThisRun.Count >= 10)
                        UnlockCondition.Get<ThoughtBubbleCatchThis>().SetComplete();
                }
                ParticleManager.LightningKillEffect(transform.position);
                proj.HitTarget(this);
                Kill();
                return;
            }
            float damage = proj.Damage + projOwner.GlassShards;
            float mult = projOwner.DamageMultiplier;
            if (IsSkull)
                mult += projOwner.BonusDamageToSkulls;
            if (IsInfected)
                mult += projOwner.BonusDamageToElites;
            damage *= mult;
            if (proj.ExtraUpdateNumber > 0) //tachyon accelerator
                damage *= 1.5f;
            bool rollForInitiative = false;
            float critChance = projOwner.CriticalStrikeChance;
            int crit = (int)critChance;
            critChance -= crit;
            if(Utils.RandFloat() < critChance)
                crit++;
            if (FirstStrike)
            {
                FirstStrike = false;
                int initiative = projOwner.RollInit;
                if (initiative > 0)
                {
                    if (initiative >= 81 || Utils.RandFloat(1) < 0.19f + initiative * 0.01f)
                    {
                        float increase = 1.80f + 0.2f * initiative;
                        damage += damage * increase;
                        rollForInitiative = true;
                    }
                }
            }
            Color c = PickCriticalStrikeColor(crit);
            if(rollForInitiative)
                c = Color.Lerp(c, new Color(1, 0.5f, 0.0f), 1f / (1f + crit));

            float finalDamage = damage * (1 + crit);
            if (ChampionDefenseBonus > 0)
            {
                finalDamage *= (1 - ChampionDefenseBonus);
            }
            if (DefenseStacks > 0)
            {
                finalDamage -= DefenseStacks;
            }
            if (finalDamage <= 0) //Maybe add a special sound if true?
            {
                finalDamage = 0;
                c = ColorHelper.LesserGray;
            }
            Injure(finalDamage, crit, c, 0);
            proj.HitTarget(this);
        }
    }
    private Color PickCriticalStrikeColor(int critValue)
    {
        if (critValue > 1)
            return Color.Lerp(new Color(1f, 0.85f, 0.15f), new Color(1f, 0.1f, 1.0f), (critValue - 1) /  10f);
        return new(1f, 0.5f, 0.4f);
    }
    /// <summary>
    /// Called when the enemy is injured from any source <br></br>
    /// Not called on the killing blow
    /// </summary>
    /// <param name="damage">The damage the enemy took from the injury</param>
    /// <param name="critLevel">The level of crit from the injury</param>
    public virtual void OnInjured(float damage, int critLevel)
    {

    }
    public virtual bool CanInjure() => true;
    public void Injure(float damage, int critLevel = 0, Color popupTextColor = default, int bufferNum = 0)
    {
        if (!CanInjure())
            return;
        Life -= damage;
        DamageTaken += damage;
        if(bufferNum == 0)
            DamageBuffer.Add(new DamageData(damage, critLevel, popupTextColor));
        else
            DoPopupText(new DamageData(damage, critLevel, popupTextColor));
        if (Life <= 0 && !AlreadyDead)
            Kill();
        else
            OnInjured(damage, critLevel);
    }
    public class DamageData
    {
        public DamageData(float damage, int crit, Color popup)
        {
            Damage = damage;
            CritLevel = crit;
            PopupTextColor = popup;
        }
        public float Damage;
        public int CritLevel;
        public Color PopupTextColor;
        public int TimeInBuffer;
    }
    public List<DamageData> DamageBuffer = new();
    public void ResolveDamageBuffer(bool ForceResolve = false)
    {
        if(DamageBuffer.Count > 0)
        {
            for (int i = 0; i < DamageBuffer.Count; ++i)
                ++DamageBuffer[i].TimeInBuffer;
            DamageData FinalDamageData = DamageBuffer.First();
            if(FinalDamageData.TimeInBuffer > 2 || ForceResolve)
            {
                for (int i = 1; i < DamageBuffer.Count; ++i)
                {
                    DamageData dmg = DamageBuffer[i];
                    FinalDamageData.Damage += dmg.Damage;
                    if (dmg.CritLevel >= FinalDamageData.CritLevel)
                    {
                        FinalDamageData.CritLevel = dmg.CritLevel;
                        FinalDamageData.PopupTextColor = dmg.PopupTextColor;
                    }
                }
                DamageBuffer.Clear();
                DoPopupText(FinalDamageData);
            }
        }
    }
    private void DoPopupText(DamageData FinalDamageData)
    {
        BoxCollider2D c2D = MyCollider;
        Vector2 randPos = c2D.bounds.min + new Vector3(c2D.bounds.extents.x * Utils.RandFloat(1), c2D.bounds.extents.y * Utils.RandFloat(1));
        if (FinalDamageData.PopupTextColor == default)
            FinalDamageData.PopupTextColor = new Color(1f, 0.5f, 0.4f);
        Vector2 velo = Utils.RandCircle(3) + Vector2.up * 2;
        if (FinalDamageData.CritLevel == -1)
        {
            velo.x *= 0.5f;
            velo.y += 0.5f;
        }
        if (FinalDamageData.CritLevel == -2)
        {
            velo.x *= 1.7f;
            velo.y += 1.5f;
        }
        float scale = FinalDamageData.CritLevel == -1 ? 0.8f : FinalDamageData.CritLevel == -2 ? 1.1f : 1f;
        if (FinalDamageData.CritLevel > 0)
        {
            scale = 1f + 0.1f * Mathf.Sqrt(FinalDamageData.CritLevel - 1);
        }
        PopupText.NewPopupText(randPos, velo, FinalDamageData.PopupTextColor, FinalDamageData.Damage.ToString("0.#"), FinalDamageData.CritLevel >= 1, scale, FinalDamageData.CritLevel >= 1 ? 100 : 80);
    }
    protected float MaxCoins { get; set; } = 1;
    protected float MinCoins { get; set; } = 1;
    protected int CoinRandomizationAggressiveness = 3;
    /// <summary>
    /// The cost multiplier to spawn this specific enemy by the director
    /// </summary>
    public float CostMultiplier => StaticData.Cost;
    public sealed override void Kill()
    {
        SetDead();
        ResolveDamageBuffer(true);
        if(IsBoss)
        {
            WaveDirector.BossEnemiesActive -= 1;
        }
        if (IsSkull)
        {
            //Vector2 lootDropLocation = MyCollider == null ? transform.position : MyCollider.bounds.center;
            StaticData.TimesKilledSkull++;
            WaveDirector.SkullEnemiesActive -= 1;
            if(Player.Instance.HasResearchNotes)
            {
                Player.Instance.ResearchNoteKillCounter += 1;
            }
            int max = Player.Instance.PiratesBooty;
            if(max > 0)
            {
                if (Utils.RollWithLuck(0.1f * max))
                {
                    Player.Instance.RemovePower(PowerUp.Get<PiratesBooty>().Type);
                    if ((CoinManager.CurrentKeys <= 0 && Utils.RollWithLuck(0.75f)) || (CoinManager.CurrentKeys > 0 && Utils.RollWithLuck(0.25f)))
                    {
                        CoinManager.SpawnKey(transform.position, 0.2f);
                    }
                    else
                    {
                        int type = 0;
                        if (Utils.RollWithLuck(0.2f))
                            type += Utils.RollWithLuck(0.2f) ? 2 : 1;
                        var chest = CoinManager.SpawnChest(transform.position, type);
                        chest.PirateChest = true;
                    }
                    --Player.Instance.PiratesBooty;
                }
            }
            if(Player.Instance.BountyHunter > 0)
            {
                float chance = Player.Instance.BountyHunter * 0.02f + 0.02f;
                while (Utils.RollWithLuck(chance))
                {
                    float luck = Utils.RollWithLuckRaw();
                    if (luck < 0.2f)
                    {
                        int type = 0;
                        if (Utils.RollWithLuck(0.2f))
                            type += Utils.RollWithLuck(0.2f) ? 2 : 1;
                        var chest = CoinManager.SpawnChest(transform.position, type);
                        chest.PirateChest = true;
                    }
                    else if (luck < 0.4f)
                        CoinManager.SpawnKey(transform.position, 0.2f);
                    else if (luck < 0.6f)
                        CoinManager.SpawnGem(transform.position, 0.2f, 3);
                    else
                        CoinManager.SpawnCoin(transform.position, 50, 0.2f);
                    --chance;
                }
            }
        }
        StaticData.TimesKilled++;
        StaticData.SaveData();
        Enemies.Remove(this);
        OnKill();
        if (Player.RocksKilledThisRun >= 500 && Player.Instance.Body is KingOil)
        {
            Player.RocksKilledThisRun = int.MinValue;
            UnlockCondition.Get<OilKingRockFeller>().SetComplete();
        }
        float rand = 1;
        for (int i = 0; i < CoinRandomizationAggressiveness; ++i)
            rand *= Utils.RandFloat();
        float coins = MinCoins + (Mathf.Max(0, MaxCoins - MinCoins)) * rand + 0.5f;
        if(IsSkull)
            coins += Player.Instance.FlatSkullCoinBonus;
        CoinManager.SpawnCoin(transform.position, (int)coins);
        int amt = IsSkull ? Utils.RandInt((int)StaticData.BaseMinGem, (int)StaticData.BaseMaxGem + 1) : 0;
        if (Utils.RollWithLuck(Player.Instance.GemDropChance))
            amt += Player.Instance.BonusGems;
        if(amt > 0)
            CoinManager.SpawnGem(transform.position, 0.0f, amt);
        Destroy(gameObject);

        Player replaceThisWithStaticDataLater = Player.Instance;
        if (replaceThisWithStaticDataLater.OilSpill > 0)
        {
            int count = replaceThisWithStaticDataLater.OilSpill;
            HazardSystem.SpreadCircle(transform.position, (int)(400 + 100 * replaceThisWithStaticDataLater.TarBonusDuration), count, HazardSystem.HazardType.Oil);
        }

        if(IsInfected && Player.Instance.Body is ThoughtBubble)
        {
            Type myType = this.GetType();
            if (!Player.DifferentTypesOfInfectedEnemiesKilledThisRun.Contains(myType))
                Player.DifferentTypesOfInfectedEnemiesKilledThisRun.Add(myType);
            if (Player.DifferentTypesOfInfectedEnemiesKilledThisRun.Count >= 10)
                UnlockCondition.Get<ThoughtBubbleDiseaseControl>().SetComplete();
        }
    }
    public virtual void AI()
    {

    }
    public virtual void OnKill()
    {

    }
    public void OnDestroy()
    {
        Enemies.Remove(this);
    }
    public bool IsSkull { get; private set; } = false;
    public bool IsBoss => IsSkull && StaticData.BossEnemy;
    public void SetSkullEnemy(bool value = true)
    {
        IsSkull = value;
    }
    public virtual float HealthBarOffset => 0;
    public virtual float HealthBarSizeModifier => 1.0f;
    public float HealthBarAlpha { get; set; } = 1.0f;
    public int GetRarity()
    {
        return StaticData.Rarity;
    }
    public virtual void UIAI()
    {

    }
    public virtual bool ViableInfectionTarget()
    {
        return true;
    }
    public float BuffDetonatedCounter { get; private set; } = 0;
    public void DetonateAllDebuffs()
    {
        float detonationDamage = 0;
        //bool sawOil = false;
        //bool sawIce = false;
        //bool sawPoison = false;
        foreach(Buff b in buffs)
        {
            detonationDamage += b.Detonate(this);
            //if (b is Tarred)
            //    sawOil = true;
            //else if (b is Chill)
            //    sawIce = true;
            //else if (b is Poison)
            //    sawPoison = true;
        }
        if(detonationDamage >= 100 && Player.Instance.Body is KingOil)
            UnlockCondition.Get<OilKingQuagmire>().SetComplete();
        BuffDetonatedCounter = 1f;
    }
    public void ReceiveProjectileImpact(Projectile p)
    {
        HurtByProjectile(p);
    }

    #region Amphibious behaviors
    public bool InWater { get; protected set; } = false;
    public float WaterTransitionAI { get; protected set; } = 0;
    public virtual float AmphibiousSlowdown => 0.915f;
    public virtual float AmphibiousWaterToLandSlowdown => AmphibiousSlowdown;
    public virtual float AmphibiousTransitionSpeedMult => 2;
    public virtual float AmphibiousWaterToLandTransitionSpeedMult => AmphibiousTransitionSpeedMult;
    public virtual float AmphibiousJumpHeight => 1.0f;
    protected void WaterUpdate()
    {
        Vector2 waterDetectPos = MyShadow.transform.position; //Since the water shadow is moved relative to the visual, while the default shadow is not moved, the default is more accurate for this purpose
        waterDetectPos += 5 * Time.fixedDeltaTime * RB.velocity;
        float y = MyAmphibiousShadowRenderer.transform.localScale.y;
        float x = MyAmphibiousShadowRenderer.transform.localScale.x;
        //Check tiles in a thin vertical band of 0.5, for transitions to look better
        if (World.GetTile(World.RealPosToTilePos(waterDetectPos + new Vector2(0, 0.5f))).IsLiquid && World.GetTile(World.RealPosToTilePos(waterDetectPos)).IsLiquid)
        {
            WaterTransitionAI += Time.fixedDeltaTime * AmphibiousTransitionSpeedMult;
            if (WaterTransitionAI > 1)
            {
                WaterTransitionAI = 1;
                if (!InWater)
                {
                    InWater = true;
                    AudioManager.PlaySound(SoundID.BathBombSplash, waterDetectPos, 0.5f, 2.0f, 0);
                    float totalParticles = 12;
                    for (int i = 0; i < totalParticles; i++)
                    {
                        Vector2 circular = new Vector2(Utils.RandFloat(0.4f, 0.5f), 0).RotatedBy(i * Utils.TwoPI / totalParticles + Utils.RandFloat(-0.4f, 0.4f) / totalParticles);
                        circular.y *= y;
                        circular.x *= x;
                        ParticleManager.NewParticle(waterDetectPos + circular, Utils.RandFloat(0.3f, 0.4f), Vector2.up * 2 + circular * 4, 1, Utils.RandFloat(0.3f, 0.4f), ParticleManager.ID.Bubble, ColorHelper.WaterOutline.WithAlpha(0.95f));
                    }
                }
                else if (RB.velocity.sqrMagnitude > Utils.RandFloat(1.0f, 10.0f) && Utils.RandBool(5))
                {
                    Vector2 circular = new Vector2(Utils.RandFloat(0.4f, 0.5f), 0).RotatedBy(Utils.RandFloat(Utils.TwoPI));
                    circular.y *= y;
                    circular.x *= x;
                    ParticleManager.NewParticle(waterDetectPos + circular, Utils.RandFloat(0.3f, 0.4f), Vector2.up * 2 + circular * 4 - Time.fixedDeltaTime * Utils.RandFloat(8, 12) * RB.velocity, 1, Utils.RandFloat(0.3f, 0.4f), ParticleManager.ID.Bubble, ColorHelper.WaterOutline.WithAlpha(0.95f));
                }
            }
            else
                RB.velocity *= AmphibiousSlowdown;
        }
        else
        {
            WaterTransitionAI -= Time.fixedDeltaTime * AmphibiousWaterToLandTransitionSpeedMult;
            if (WaterTransitionAI < 0)
            {
                WaterTransitionAI = 0;
                if (InWater)
                {
                    InWater = false;
                    AudioManager.PlaySound(SoundID.ChestDrop, waterDetectPos, 0.5f, 2.0f, 0);
                }
            }
            else
                RB.velocity *= AmphibiousWaterToLandSlowdown;
        }
        MyAmphibiousShadowRenderer.transform.localPosition = new Vector3(0, -0.5f);
        Visual.transform.localPosition = new Vector2(0, Mathf.Lerp(0, -0.5f, WaterTransitionAI) + AmphibiousJumpHeight * Mathf.Sin(Mathf.PI * WaterTransitionAI));
        ToggleShadowWater();
    }
    protected void ToggleShadowWater()
    {
        MyAmphibiousShadowRenderer.color = ColorHelper.WaterOutline.WithAlpha(WaterTransitionAI);
        MyShadowRenderer.color = MyShadowDefaultColor.WithAlphaMultiplied(1 - WaterTransitionAI);
    }
    #endregion
}
