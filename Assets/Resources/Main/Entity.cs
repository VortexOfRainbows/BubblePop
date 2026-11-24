using System.Collections.Generic;
using UnityEngine;

public partial class Entity : MonoBehaviour
{
    public GameObject Visual;
    //public static int NextUniqueID = 0;
    //public int UniqueID = NextUniqueID++;
    public float UniversalImmuneFrames { get; set; } = 0;
    public float Life { get; set; } = 10f;
    public float MaxLife { get; set; } = -1;
    public float DamageTaken { get; protected set; } = 0;
    public bool SpawnedIn { get; protected set; } = false;
    public static readonly string PlayerTag = "Player";
    public static readonly string ProjTag = "Proj";
    public static readonly string EnemyTag = "Enemy";
    public void OnTriggerStay2D(Collider2D collision) => TriggerCollision(collision);
    public void OnTriggerEnter2D(Collider2D collision) => TriggerCollision(collision);
    public void TriggerCollision(Collider2D collision)
    {
        if (collision.CompareTag(ProjTag) && collision.GetComponentInParent<Projectile>() is Projectile proj)
            HurtByProjectile(proj);
        else if (collision.CompareTag(EnemyTag) && collision.GetComponentInParent<Enemy>() is Enemy npc && npc.FramesAlive > 50 && !npc.FullyFrozen)
            HurtByNPC();
    }
    public void HurtByProjectile(Projectile proj)
    {
        OnHurtByProjectile(proj);
    }
    public virtual void OnHurtByProjectile(Projectile proj)
    {

    }
    public void HurtByNPC()
    {
        if (this is Player p && !p.IsDead && p.UniversalImmuneFrames <= 0)
        {
            p.Hurt(1);
        }
    }
    public Vector2 lastPos { get; protected set; } = Vector2.zero;
    public void FixedUpdate()
    {
        if (!HasCalledInit)
        {
            Init();
            HasCalledInit = true;
        }
        UniversalImmuneFrames--;
        OnFixedUpdate();
        if (this is not Enemy e)
            Animate();
    }
    public virtual void OnFixedUpdate()
    {

    }
    public bool HasCalledInit { get; protected set; } = false;
    public void Start()
    {
        if(!HasCalledInit)
        {
            Init();
            HasCalledInit = true;
        }
        if (this is Enemy e)
        {
            EnemyHealthScaling(e);
        }
        if (MaxLife < Life)
            MaxLife = Life;
        SpawnedIn = true;
    }
    public virtual void Init()
    {

    }
    public void EnemyHealthScaling(Enemy e)
    {
        Life = (int)(Life * WaveDirector.EnemyScalingFactor + 0.5f);
        if (e.IsSkull)
        {
            Life *= 2;
        }
    }
    public static readonly Color NearlyRed = Color.Lerp(Color.white, Color.red, 0.8f);
    public void Update()
    {
        if (Main.GamePaused)
            return;
        if (this is Enemy e && !e.IsDummy)
            e.HurtColorUpdate();
        lastPos = transform.position;
    }
    public SpriteRenderer[] GetChildRenderers() => ChildRenderers ??= Visual.GetComponentsInChildren<SpriteRenderer>();
    private SpriteRenderer[] ChildRenderers { get; set; } = null;
    public Color[] DefaultColors { get; private set; } = null;
    public void UpdateRendererColor(Color c, float lerp)
    {
        GetChildRenderers();
        InitializeDefaultColors();
        foreach (SpriteRenderer r in ChildRenderers)
            r.color = Color.Lerp(r.color, c, lerp);
    }
    public void UpdateRendererColorToDefault(float lerp)
    {
        GetChildRenderers();
        InitializeDefaultColors();
        for (int i = 0; i < DefaultColors.Length; ++i)
            ChildRenderers[i].color = Color.Lerp(ChildRenderers[i].color, DefaultColors[i], lerp);
    }
    public void UpdateRendererColorToAugmentedDefault(float lerpSpeed, Color augment, float lerpToAugment)
    {
        GetChildRenderers();
        InitializeDefaultColors();
        for (int i = 0; i < DefaultColors.Length; ++i)
            ChildRenderers[i].color = Color.Lerp(ChildRenderers[i].color, Color.Lerp(DefaultColors[i], augment.WithAlpha(DefaultColors[i].a), lerpToAugment), lerpSpeed);
    }
    private void InitializeDefaultColors()
    {
        if (DefaultColors == null)
        {
            DefaultColors = new Color[ChildRenderers.Length];
            for (int i = 0; i < DefaultColors.Length; ++i)
                DefaultColors[i] = ChildRenderers[i].color;
        }
    }
    public void AdjustRenderColorFromDefault(Color other, float lerp)
    {
        GetChildRenderers();
        if (DefaultColors == null)
        {
            DefaultColors = new Color[ChildRenderers.Length];
            for (int i = 0; i < DefaultColors.Length; ++i)
                DefaultColors[i] = ChildRenderers[i].color;
        }
        for (int i = 0; i < DefaultColors.Length; ++i)
            ChildRenderers[i].color = Color.Lerp(DefaultColors[i], other, lerp);
    }
    public virtual void Kill()
    {

    }
    public float Distance(GameObject other)
    {
        return (other.transform.position - transform.position).magnitude;
    }
    public float DistanceSquared(GameObject other)
    {
        return (other.transform.position - transform.position).sqrMagnitude;
    }
    public Rigidbody2D RB;
    //public float Anim = 0;
    protected List<Animator> ChildAnimators = new();
    public void AddAnim(Animator a)
    {
        ChildAnimators.Add(a);
    }
    public void Animate()
    {
        foreach (Animator a in ChildAnimators)
            a.UpdateAnimation();
    }
    public static bool PushIntoClosestPossibleTile(Transform transform, Rigidbody2D RB, int snapDist = 20, bool includeProgressionBounds = false, Vector2 offset = default, bool pushWhenInWater = true)
    {
        Vector2[] dirs = { new(1, 0), new(-1, 0), new(0, 1), new(0, -1),
            new(1, 1), new(-1, -1), new(-1, 1), new(1, -1) };
        if (offset == default)
            offset = Vector2.zero;
        Vector2 pos = (Vector2)transform.position + offset;
        Vector2 finalPos = pos;
        Vector2 tileCenter = World.CenterOfTile(World.RealPosToTilePos(pos));
        Vector2 tileCenterToPlayerCenter = pos - tileCenter;
        Vector2 veloOffset = Vector2.zero;
        if (RB != null)
        {
            RB.velocity *= 0.95f;
            veloOffset = -RB.velocity * Time.fixedDeltaTime;
        }
        float closestDist = float.MaxValue;
        bool wasPushed = false;
        for (int j = 1; j < snapDist; ++j)
        {
            for (int i = 0; i < 8; ++i)
            {
                Vector2 direction = dirs[i] * j;
                Vector2 newPos = pos + direction;
                if (World.WithinBorders(newPos, includeProgressionBounds, pushWhenInWater))
                {
                    Vector2 snap = new(Mathf.Abs(dirs[i].x), Mathf.Abs(dirs[i].y));
                    var tileToPlayer2 = tileCenterToPlayerCenter * snap;
                    var velo2 = veloOffset * snap;
                    Vector2 best = pos + direction - tileToPlayer2 + velo2;
                    float dist = pos.Distance(best);
                    if (dist < closestDist)
                    {
                        closestDist = dist;
                        finalPos = best;
                        if(!World.WithinBorders(pos, false, pushWhenInWater))
                            finalPos += dirs[i] * 0.5f;
                    }
                }
            }
            if (closestDist < snapDist * 1.5f)
                break;
        }
        if (finalPos != pos)
            wasPushed = true;
        transform.position = finalPos - offset;
        return wasPushed;
    }
}