using System.Collections.Generic;
using UnityEngine;

public abstract class KnightBoss : Enemy
{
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
    public List<SpriteRenderer> Border1 { get; private set; } = new();
    public List<SpriteRenderer> Border2 { get; private set; } = new();
    public List<SpriteRenderer> Border3 { get; private set; } = new();
    public override void OnSpawn()
    {
        base.OnSpawn();
        if(GorePieces != null && !IsDummy)
        {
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
                    OriginalRotation = piece.localEulerAngles.z
                };
                piece.position = KnightPieces[i].FallenPosition;
            }
            originalPosition = transform.position;
        }
        MyCollider.enabled = false;
        SpriteRenderer[] visualChildren = GetChildRenderers();
        InitializeSecondarySpriteArray(visualChildren, Border1);
        InitializeSecondarySpriteArray(visualChildren, Border2);
        InitializeSecondarySpriteArray(visualChildren, Border3);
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
    public void UpdateGhostOutlines(List<SpriteRenderer> theList, float degreeOffset)
    {
        SpriteRenderer[] visualChildren = GetChildRenderers();
        float lerpFactor = 0.1f - 0.01f * DifficultyLevel; //.09, .08, .07
        Vector3 circular = new Vector2(0.1f * DifficultyLevel, 0).RotatedBy((World.GlobalTimeElapsedCounter * 180 + degreeOffset) * Mathf.Deg2Rad) - 4 * Time.fixedDeltaTime * RB.velocity;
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
    public sealed override bool PreFixedUpdate()
    {
        UpdateGhostOutlines(Border1, 0);
        UpdateGhostOutlines(Border2, 120);
        UpdateGhostOutlines(Border3, 240);
        if (AssemblyTimer >= 1.1f)
        {
            //Debug.Log($"Boss: {gameObject.name}, Difficulty: {DifficultyLevel}".WithColor("#FF0045"));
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
            if (AssemblyTimer > 0 || WaveDirector.BossWaveActive) //replace this with some other parameter for whether to play the spawn animation
            {
                if (LightningStrike && AssemblyTimer >= 0)
                {
                    AudioManager.PlaySound(SoundID.PylonStart, transform.position, 1f, 2, 0);
                    Vector2 pos = MyShadow.position;
                    Vector2 startPos = Main.CurrentPylon.Crystal.transform.position;
                    ParticleManager.SummonLightningPylon(startPos, pos, Color.red, ParticleManager.ID.Line);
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
                }
                else if (AssemblyTimer > 0.5f && WaitingTime != -2)
                {
                    WaitingTime = -2;
                    AudioManager.PlaySound(SoundID.Infect, transform.position, 1.5f, 0.5f);
                }
            }
            else
            {
                LightningStrike = true;
            }
            UpdateArmorPositions(Mathf.Clamp01(AssemblyTimer));
        }
        return false;
    }
    public override float HealthBarOffset => base.HealthBarOffset - 0.1f;
    public override float HealthBarSizeModifier => base.HealthBarSizeModifier * 1.1f;
    public void OnPartnerDeath()
    {
        Visual.transform.localScale *= 1.4f;
        BossAura.ParticleScaler.x *= 3;
        BossAura.ForceUpdate();

        Debug.Log($"Boss: {gameObject.name}, Grew!".WithColor("#FF0045"));
    }
}
public class KnightPiece
{
    public float OriginalRotation;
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

