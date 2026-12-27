using System.Collections.Generic;
using UnityEngine;

public abstract class KnightBoss : Enemy
{
    public override float InfectionSpeedMultiplier() => 0.2f;
    public KnightBoss Partner1 { get; set; }
    public KnightBoss Partner2 { get; set; }
    public BossAura BossAura;
    public GameObject RedPartTemplate;
    public int BossesTotal => WaveDirector.BossEnemiesActive;
    public int KnightBossesActiveWhenISpawnedIn { get; private set; } = -1;
    /// <summary>
    /// Number 1, 2, or 3 based on how hard the boss is supposed to be given the amount of currently alive knights/bosses.
    /// </summary>
    public int DifficultyLevel => HasScalingTeammateEffect ? 
        Mathf.Clamp(4 - BossesTotal, 1, Mathf.Clamp(KnightBossesActiveWhenISpawnedIn, 1, 3)) :
        1; //Potentially make this influences by skull enemy status in the future?
    public int PrevDifficulty { get; private set; } = 1;
    public Transform[] GorePieces;
    public KnightPiece[] KnightPieces;
    public float AssemblyTimer { get; set; } = -2.5f;
    public float WaitingTime { get; set; } = 0;
    public Vector2 originalPosition = Vector2.zero;
    public bool LightningStrike = false;
    public bool HasScalingTeammateEffect { get; set; } = true;
    public int AIState = 0;
    public float AITimer = 0;
    public float AITimer2 = 0;
    public bool AwaitingGrowth { get; private set; } = false;
    public const float HealthGrowth = 1.5f;
    public const float HealthRestored = 0.75f;
    public const float GrowSize = 1.175f;
    public const float TimeToGrow = 0.75f;
    public float LifeBeforeGrowth { get; private set; } = -1;
    public float LifeAfterGrowth { get; private set; } = -1;
    public List<SpriteRenderer> Border1 { get; private set; } = new();
    public List<SpriteRenderer> Border2 { get; private set; } = new();
    public List<SpriteRenderer> Border3 { get; private set; } = new();
    public float OriginalSizeMultiplier { get; private set; } = 1.25f;
    public override void OnSpawn()
    {
        base.OnSpawn();
        if(GorePieces != null && !IsDummy)
        {
            OriginalSizeMultiplier = Mathf.Abs(Visual.transform.localScale.x);
            KnightPieces = new KnightPiece[GorePieces.Length];
            for (int i = 0; i < GorePieces.Length; i++)
            {
                Transform piece = GorePieces[i];
                Vector2 toCenter = piece.position - transform.position;
                Vector2 groundPosition = new(piece.position.x, MyShadow.position.y);
                groundPosition += new Vector2(Utils.RandFloat(-2, 2), Utils.RandFloat(-0.05f, 0.05f));
                Vector2 releaseVelo = toCenter * 5.0f + Utils.RandCircle(3);
                if (releaseVelo.y < 0)
                    releaseVelo.y *= -0.5f;
                KnightPieces[i] = new KnightPiece(piece.position, groundPosition, releaseVelo)
                {
                    OriginalRotation = piece.localEulerAngles.z,
                    OriginalLocalPosition = piece.localPosition
                };
                piece.position = KnightPieces[i].FallenPosition;
            }
            originalPosition = transform.position;
        }
        MyCollider.enabled = false;
        if(!IsDummy)
        {
            SpriteRenderer[] visualChildren = GetChildRenderers();
            InitializeSecondarySpriteArray(visualChildren, Border1);
            InitializeSecondarySpriteArray(visualChildren, Border2);
            InitializeSecondarySpriteArray(visualChildren, Border3);
        }
    }
    public void ResetAssemblePositions()
    {
        KnightPieces = new KnightPiece[GorePieces.Length];
        for (int i = 0; i < GorePieces.Length; i++)
        {
            Transform piece = GorePieces[i];
            Vector2 toCenter = piece.position - transform.position;
            Vector2 groundPosition = piece.transform.position;
            Vector2 releaseVelo = toCenter * 4.0f + Utils.RandCircle(3);
            if (releaseVelo.y < 0)
                releaseVelo.y *= -0.5f;
            KnightPieces[i] = new KnightPiece(piece.position, groundPosition, releaseVelo)
            {
                OriginalRotation = piece.localEulerAngles.z,
                OriginalLocalPosition = piece.localPosition
            };
            piece.position = KnightPieces[i].FallenPosition;
        }
        originalPosition = transform.position;
    }
    public void InitializeSecondarySpriteArray(SpriteRenderer[] visualChildren, List<SpriteRenderer> theList)
    {
        Transform redGroupParent = Visual.transform.GetChild(Visual.transform.childCount - 1);
        foreach (SpriteRenderer visualChild in visualChildren)
        {
            var srcTransform = visualChild.transform;
            SpriteRenderer r = Instantiate(
                RedPartTemplate,
                srcTransform.position,
                srcTransform.rotation,
                redGroupParent
            ).GetComponent<SpriteRenderer>();

#if UNITY_EDITOR
            r.name = visualChild.name + "Red";
#endif

            r.sprite = visualChild.sprite;
            r.transform.localScale = srcTransform.localScale;
            r.color = Color.red;
            r.flipX = visualChild.flipX;
            r.flipY = visualChild.flipY;
            r.material = Main.TextureAssets.AdditiveShader;

            theList.Add(r);
        }
    }
    public void UpdateArmorPositions(float t)
    {
        Vector2 toOriginalPosition = (Vector2)transform.position - originalPosition;
        //float finalAssemblyQuantity = t * t * t;
        //finalAssemblyQuantity = Mathf.Clamp(finalAssemblyQuantity, 0, 0.5f);
        //if (t > 0.7f)
        //{
        //    float snapRemainder = (t - 0.7f) / 0.3f;
        //    finalAssemblyQuantity += snapRemainder * snapRemainder * 0.5f;
        //}
        float sin = Mathf.Sin(t * Mathf.PI);

        for (int i = 0; i < GorePieces.Length; i++)
        {
            Transform piece = GorePieces[i];
            KnightPiece p = KnightPieces[i];
            if (t <= 0)
            {
                p.ActivePosition = p.FallenPosition;
                p.Velocity = p.OriginalVelocity;
            }
            else
            {
                p.ActivePosition += p.Velocity * Time.fixedDeltaTime;
                if (t < 0.2f)
                {
                    p.Velocity *= 0.995f;
                    p.Velocity.y += 0.05f;
                }
                else if (t < 0.5f)
                {
                    p.Velocity *= 0.97f;
                    p.Velocity += Utils.RandCircle(0.2f);
                }
                else if (t < 0.9f)
                {
                    Vector2 toFinalPosition = p.OriginalPosition - p.ActivePosition;
                    p.Velocity += toFinalPosition * 1.2f;
                    p.Velocity *= 0.95f - t * 0.1f;
                }
                else if(t < 1.0f)
                {
                    p.ActivePosition = Vector2.Lerp(p.ActivePosition, p.OriginalPosition, (t - 0.9f) * 10);
                    p.Velocity *= 0.9f;
                }
                else if(t >= 1)
                {
                    p.ActivePosition = p.OriginalPosition;
                    p.Velocity = Vector2.zero;
                }
                if(t < 1)
                    p.ActivePosition += Utils.RandCircle(sin * 0.05f) * (1 - t);
            }
            piece.position = p.ActivePosition + toOriginalPosition;
            piece.SetLocalEulerZ(p.OriginalRotation + p.Velocity.x * 3f);

            if (t > 0.1f && t < 0.9f && Utils.RandBool(9))
            {
                Vector2 circular = Utils.RandCircleEdge(1.5f * sin);
                ParticleManager.NewParticle((Vector2)piece.position + circular, 2.0f, Vector2.zero, 2.5f, 0.5f, ParticleManager.ID.Pixel, Color.red);
            }
        }
    }
    public void MovePieceToLocalPosition(float t)
    {
        for (int i = 0; i < GorePieces.Length; i++)
        {
            Transform piece = GorePieces[i];
            KnightPiece p = KnightPieces[i];
            piece.LerpLocalPosition(p.OriginalLocalPosition, t);
        }
    }
    public void UpdateGhostOutlines(List<SpriteRenderer> theList, float degreeOffset)
    {
        SpriteRenderer[] visualChildren = GetChildRenderers();
        float lerpFactor = 0.08f + 0.01f * DifficultyLevel; //.09, .1, .11
        Vector3 circular = new Vector2(0.15f * DifficultyLevel, 0).RotatedBy((World.GlobalTimeElapsedCounter * 180 + degreeOffset) * Mathf.Deg2Rad) - 4 * Time.fixedDeltaTime * RB.velocity;
        for (int i = 0; i < visualChildren.Length; i++)
        {
            SpriteRenderer Parent = visualChildren[i];
            SpriteRenderer Second = theList[i];
            Parent.transform.GetPositionAndRotation(out Vector3 pos, out Quaternion rot);
            pos += circular;
            Second.transform.SetPositionAndRotation(Vector2.Lerp(Second.transform.position, pos, lerpFactor), rot);
            Second.transform.localScale = Parent.transform.localScale;
        }
    }
    public virtual float AddedSpeedMultiplier()
    {
        if (DifficultyLevel == 3)
            return 0.5f;
        if (DifficultyLevel == 2)
            return 0.1f;
        return 0;
    }
    public sealed override bool PreFixedUpdate()
    {
        OtherSpeedBonus = AddedSpeedMultiplier();
        UpdateGhostOutlines(Border1, 0);
        UpdateGhostOutlines(Border2, 120);
        UpdateGhostOutlines(Border3, 240);
        float StartAttackingAfter = AwaitingGrowth ? 1.02f : 1.1f;
        if (AssemblyTimer >= StartAttackingAfter)
        {
            if(AwaitingGrowth)
                MyCollider.enabled = true;
            if (MyCollider.enabled)
            {
                if(KnightBossesActiveWhenISpawnedIn == -1)
                    KnightBossesActiveWhenISpawnedIn = BossesTotal;
                if(PrevDifficulty < DifficultyLevel)
                {
                    OnPartnerDeath();
                    PrevDifficulty = DifficultyLevel;
                }
                return true;
            }
            if (WaveDirector.BossEnemiesActive >= 3 || !IsBoss)
            {
                AssemblyTimer += Time.fixedDeltaTime;
                if (AssemblyTimer > 2.0f)
                {
                    WaveDirector.BossesFinishedSpawnAnimations = true;
                    MyCollider.enabled = true;
                }
            }
            else
                AITimer = -1;
            return true;
        }
        else
        {
            MyCollider.enabled = false;
            if (AssemblyTimer > 0 || WaveDirector.BossWaveActive) //replace this with some other parameter for whether to play the spawn animation
            {
                if (LightningStrike && AssemblyTimer >= 0)
                {
                    AudioManager.PlaySound(SoundID.PylonStart, transform.position, 1f, 2, 0);
                    Vector2 pos = MyShadow.position;
                    if (!AwaitingGrowth)
                    {
                        Vector2 startPos = Main.CurrentPylon.Crystal.transform.position;
                        ParticleManager.SummonLightningPylon(startPos, pos, Color.red, ParticleManager.ID.Line);
                    }
                    else
                        pos = transform.position;
                    for (int i = 0; i < 5; ++i)
                    {
                        Vector2 pos2 = pos + new Vector2(0, 3.25f).RotatedBy(i * Utils.TwoPI / 3f) + Utils.RandCircle(1);
                        ParticleManager.SummonLightningPylon2(pos, pos2, Color.red, Utils.RandFloat(1.0f, 1.25f), scaleX: 1.5f, scaleY: 0.25f, particleColor: Color.red);
                    }
                    LightningStrike = false;
                }
                AssemblyTimer += Time.fixedDeltaTime * 0.5f;
                if (AssemblyTimer > 0.4f && WaitingTime > 0)
                {
                    WaitingTime -= Time.fixedDeltaTime * 0.5f;
                    AssemblyTimer = 0.4f;
                    if(AwaitingGrowth)
                    {
                        float percent = 1 - WaitingTime / TimeToGrow;
                        Vector2 original = new(OriginalSizeMultiplier * Utils.SignNoZero(Visual.transform.localScale.x), OriginalSizeMultiplier);
                        Visual.transform.localScale = Vector2.Lerp(original, original * GrowSize, percent);
                        Life = Mathf.Lerp(LifeBeforeGrowth, LifeAfterGrowth, percent);
                    }
                }
                else if (AssemblyTimer > 0.5f && WaitingTime != -2)
                {
                    if (AwaitingGrowth)
                    {
                        Life = LifeAfterGrowth;
                        OriginalSizeMultiplier *= GrowSize;
                        Vector2 original = new(OriginalSizeMultiplier * Utils.SignNoZero(Visual.transform.localScale.x), OriginalSizeMultiplier);
                        Visual.transform.localScale = original;
                    }
                    WaitingTime = -2;
                    AudioManager.PlaySound(SoundID.Infect, transform.position, 1.5f, 0.5f);
                }
            }
            else
            {
                LightningStrike = true;
            }
            UpdateArmorPositions(Mathf.Clamp01(AssemblyTimer));

            if(AwaitingGrowth) 
            {
                WaveDirector.BossHealthTotal += Life; //Normally this call is skipped if re-assembling, so we have to make sure it happens when re-animating
                RB.velocity *= Inertia;
                float finalizePiecePositionTime = 0.8f;
                if(AssemblyTimer > finalizePiecePositionTime)
                {
                    float t2 = (AssemblyTimer - finalizePiecePositionTime) / (1 - finalizePiecePositionTime);
                    MovePieceToLocalPosition(Mathf.Clamp01(t2));
                }
            }
        }
        return false;
    }
    public override float HealthBarOffset => base.HealthBarOffset - 0.2f;
    public override float HealthBarSizeModifier => base.HealthBarSizeModifier * 1.2f;
    public void OnPartnerDeath()
    {
        AssemblyTimer = 0f;
        if(this is EntKnight e && e.HammerExpendedTimer < 1)
            AITimer = -EntKnight.HammerThrowRecoveryTime;
        else
            AITimer = 0;
        AITimer2 = 0;
        LightningStrike = true;
        AwaitingGrowth = true;
        WaitingTime = TimeToGrow;
        RB.velocity *= 0.5f;
        MaxLife *= HealthGrowth; 
        LifeBeforeGrowth = Life;
        LifeAfterGrowth = Mathf.Lerp(Life, MaxLife, HealthRestored);
        ResetAssemblePositions();
        UpdateArmorPositions(0);

        BossAura.ParticleScaler.x *= 2f;
        BossAura.Size *= GrowSize * 1.1f;
        BossAura.ForceUpdate();

        //Debug.Log($"Boss: {gameObject.name}, Grew!".WithColor("#FF0045"));
    }
    public override void OnKill()
    {
        if (Partner1 != null)
            ParticleManager.SummonLightningPylon(transform.position, Partner1.transform.position, Color.red, ParticleManager.ID.Line);
        if (Partner2 != null)
            ParticleManager.SummonLightningPylon(transform.position, Partner2.transform.position, Color.red, ParticleManager.ID.Line);
        Vector2 pos = transform.position;
        float sizeMult = (1 + 0.1f * DifficultyLevel);
        float size = 3f * sizeMult;
        for (int i = 0; i < 5; ++i)
        {
            Vector2 pos2 = pos + new Vector2(0, size).RotatedBy(i * Utils.TwoPI / 3f) + Utils.RandCircle(1);
            ParticleManager.SummonLightningPylon2(transform.position, pos2, Color.red, Utils.RandFloat(1.0f, 1.25f), scaleX: 1.5f, scaleY: 0.25f, particleColor: Color.red);
        }
        for (int i = 0; i < 20; ++i)
            ParticleManager.NewParticle(pos + Utils.RandCircle(0.2f), 0.8f * sizeMult, Utils.RandCircle(3, 9) * sizeMult, 0.1f, Utils.RandFloat(1.1f, 1.7f), ParticleManager.ID.Trail, Color.red);
    }
}
public class KnightPiece
{
    public float OriginalRotation;
    public Vector2 OriginalLocalPosition;
    public Vector2 OriginalPosition;
    public Vector2 FallenPosition;
    public Vector2 Velocity;
    public Vector2 OriginalVelocity;
    public Vector2 ActivePosition;
    public KnightPiece(Vector2 originalPosition, Vector2 fallenPosition, Vector2 reassembleVelocityThing)
    {
        OriginalPosition = originalPosition;
        ActivePosition = FallenPosition = fallenPosition;
        OriginalVelocity = Velocity = reassembleVelocityThing;
    }
}

