using UnityEngine;
using UnityEngine.Rendering;

public class HumanKnight : KnightBoss
{
    public override float AddedSpeedMultiplier()
    {
        if (DifficultyLevel == 3)
            return 0.15f;
        if (DifficultyLevel == 2)
            return 0.05f;
        return 0;
    }
    public override void ModifyInfectionShaderProperties(ref Color outlineColor, ref Color inlineColor, ref float inlineThreshold, ref float outlineSize, ref float additiveColorPower)
    {
        inlineThreshold = 0.05f;
        outlineSize *= 0.5f;
    }
    public override void ModifyUIOffsets(ref Vector2 offset, ref float scale)
    {
        scale *= 0.545f;
        offset.x += 0.725f;
        offset.y -= 1.05f;
    }
    public override float MoveSpeed => 0.075f + DifficultyLevel * 0.05f;
    public override float Inertia => 0.95f;
    public override void InitStatics(ref EnemyID.StaticEnemyData data)
    {
        data.BaseMaxLife = 290;
        data.BaseMaxCoin = 25;
        data.BaseMinCoin = 25;
        data.Cost = 10;
        data.WaveNumber = 10;
        data.Rarity = 6;
        data.BossEnemy = true;
    }
    public SpecialTrail SwordTrail { get; set; }
    public Transform LeftLeg, RightLeg;
    public Transform Body;
    public Transform ShieldArm;
    public Transform SwordArm;
    public Transform Plume;
    public CircleCollider2D SwordCollider;
    public Transform SwordTip;
    public bool HasPlayedChargeSound = false;
    public BoxCollider2D ShieldHitbox;
    public void UpdateDirection(float i)
    {
        i = i >= 0 ? 1 : -1;
        Visual.transform.localScale = new Vector3(i * Mathf.Abs(Visual.transform.localScale.x), Visual.transform.localScale.y, 1);
    }
    public void DefaultMovement(Vector2 moveDir)
    {
        RB.velocity += moveDir * MoveSpeed;
        RB.velocity *= Inertia;
        if (Mathf.Abs(RB.velocity.x) > 0.5f)
            UpdateDirection(RB.velocity.x);
    }
    public void SetAnimationDefaults(float p)
    {
        p = Mathf.Clamp01(p);
        SwordArm.transform.LerpLocalPosition(Vector2.zero, p);
        SwordArm.transform.LerpLocalEulerZ(0, p);
        SwordArm.transform.LerpLocalScale(Vector2.one * 0.95f, p);
        ShieldArm.transform.LerpLocalPosition(Vector2.zero, p);
        ShieldArm.transform.LerpLocalEulerZ(0, p);
        Body.transform.LerpLocalPosition(Vector2.zero, p);
        Body.transform.LerpLocalEulerZ(0, p);
        LeftLeg.transform.LerpLocalPosition(new Vector2(-0.55f, -0.75f), p);
        LeftLeg.transform.LerpLocalEulerZ(0, p);
        RightLeg.transform.LerpLocalPosition(new Vector2(0.35f, -0.725f), p);
        RightLeg.transform.LerpLocalEulerZ(0, p);
    }
    public void WindUpSword(float p)
    {
        p = Mathf.Clamp01(p);
        WindUpUniversal(p);
        SwordArm.transform.LerpLocalPosition(new Vector2(-0.6f, p * -0.05f) + Utils.RandCircleEdge(0.02f * p), p * p);
        ShieldArm.transform.LerpLocalEulerZ(0, p);
        RightLeg.transform.LerpLocalPosition(new Vector2(0.35f, -0.725f), p);
        LeftLeg.transform.LerpLocalPosition(new Vector2(-1.65f, -0.75f), p);
    }
    public void WindUpShield(float p)
    {
        p = Mathf.Clamp01(p);
        WindUpUniversal(p);
        SwordArm.transform.LerpLocalPosition(new Vector2(-0.4f, p * 0.04f), p * p);
        RightLeg.transform.LerpLocalPosition(new Vector2(-0.15f, -0.8f), p);
        LeftLeg.transform.LerpLocalPosition(new Vector2(-1.45f, -0.75f), p);
    }
    public void WindUpUniversal(float p)
    {
        p = Mathf.Clamp01(p);
        SwordArm.transform.LerpLocalEulerZ(-10, p);
        ShieldArm.transform.LerpLocalPosition(new Vector2(p * -0.4f, -0.4f + Mathf.Sin(Mathf.PI * p) * 0.7f), p);
        Body.transform.LerpLocalPosition(new Vector2(-0.3f, -0.25f), p);
        Body.transform.LerpLocalEulerZ(-15f * p, p);
    }
    public void ChargeAnimation(float p)
    {
        p = Mathf.Clamp01(p);

        SwordArm.transform.LerpLocalPosition(new Vector2(-0.75f, 0.2f) + Utils.RandCircleEdge(0.02f), p);
        SwordArm.transform.LerpLocalEulerZ(-30, p);

        float sin = Mathf.Sin(Mathf.PI * p * p);
        Body.transform.LerpLocalPosition(new Vector2(-0.6f, -0.325f), sin);
        Body.transform.LerpLocalEulerZ(-18f, sin);
        LeftLeg.transform.LerpLocalPosition(new Vector2(-1.75f, -0.75f), sin);
        RightLeg.transform.LerpLocalPosition(new Vector2(0.05f, -0.725f), sin);
    }
    public void SwingAnimation(float p)
    {
        p = Mathf.Clamp01(p);
        float pSQR = p * p;
        float degrees = -30f + 270 * pSQR;
        Vector2 circular = new Vector2(-pSQR * (3 + 2.25f * Mathf.Sin(Mathf.PI * p)), 0).RotatedBy(degrees * Mathf.Deg2Rad);
        circular.x *= 1.2f;
        if (circular.y > 0)
            circular.y *= 0.7f;
        else
            circular.y *= 0.9f;
        SwordArm.transform.LerpLocalPosition(circular, p);
        if(p > 0)
            SwordArm.transform.SetLocalEulerZ(degrees);

        Body.transform.LerpLocalPosition(new Vector2(0f, .1f), pSQR);
        LeftLeg.transform.LerpLocalPosition(new Vector2(-0.55f, -0.75f), pSQR);
        ShieldArm.transform.LerpLocalPosition(new Vector2(0, 0.1f), pSQR);
        RightLeg.transform.LerpLocalPosition(new Vector2(0.35f, -0.725f), pSQR);
        Body.transform.LerpLocalEulerZ(25f * p, p);

        SwordArm.transform.LerpLocalScale(Vector2.one * (Mathf.Sin(pSQR * Mathf.PI) * 0.5f + 0.95f), p);
    }
    public void ShieldBashAnimation(Vector2 toPlayer, float p)
    {
        p = Mathf.Clamp01(p);
        float pSQR = p * p;
        toPlayer = toPlayer.normalized;
        float baseY = toPlayer.y;
        if (toPlayer.y > 0)
            toPlayer.y *= 1.6f;
        toPlayer.x *= -0.4f * Utils.SignNoZero(Visual.transform.localScale.x);
        ShieldArm.transform.LerpLocalPosition(new Vector2(p * -0.1f, -0.3f) + toPlayer * 0.4f, p);
        ShieldArm.transform.LerpLocalScale(Vector2.one * (Mathf.Sin(pSQR * Mathf.PI) * 0.05f + 1.0f), p);
        ShieldArm.transform.LerpLocalEulerZ(-10f + baseY * 40, p);
    }
    public override void AI()
    {
        Vector2 toPlayer = Target.Position - (Vector2)transform.position;
        float toPlayerMagnitude = toPlayer.magnitude;
        Vector2 moveDir = GetPathfindingToPlayerNorm();
        int defenseBuffAmt = 0;
        if (AIState == 0) //Sword Swing
        {
            if (toPlayerMagnitude < 10 || AITimer > 0)
            {
                AITimer++;
                if (AITimer > 20)
                {
                    float windUpPercent = (AITimer - 20) / 40f;
                    float chargePercent = (AITimer - 60) / 50f;
                    float swingPercent = (AITimer - 110) / 60f;
                    SetAnimationDefaults(1);
                    WindUpSword(windUpPercent);
                    ChargeAnimation(chargePercent);
                    SwingAnimation(swingPercent);
                    if (swingPercent > 0.0f && swingPercent < 1)
                    {
                        RB.velocity += (MoveSpeed * Mathf.Sin(Mathf.PI * swingPercent) * 5f) * 1.5f * moveDir;
                        if (SwordTrail == null && swingPercent < 0.5f && swingPercent > 0.2f)
                        {
                            AudioManager.PlaySound(SoundID.Teleport, transform.position, 1.5f, .5f); //Placeholder for sword swing sound
                            SwordTrail = SpecialTrail.NewTrail(SwordTip, Color.red, .5f, .5f, 0.2f, true, orderInLayer: LayerHelper.Enemy - 1);
                        }
                        int bulletInterval = 5 - DifficultyLevel;
                        if (AITimer % bulletInterval == 0 && swingPercent > 0.5f)
                        {
                            //AudioManager.PlaySound(SoundID.GolemShoot, SwordTip.transform.position, 1, 2);
                            float dir = Utils.SignNoZero(Visual.transform.localScale.x);
                            float velocity = DifficultyLevel * 2 + 6;
                            Vector2 away = new Vector2(-velocity * dir, 0).RotatedBy(SwordArm.transform.localEulerAngles.z * Mathf.Deg2Rad * dir);
                            Projectile.NewProjectile<Bullet>(SwordTip.transform.position, away, 1, this, 1, 1, 0, 0, 1, 2.1f * dir);
                        }
                    }
                    else
                        RB.velocity *= Inertia * 0.9f;
                    if (swingPercent < 0.1f)
                        UpdateDirection(RB.velocity.x);
                    if (swingPercent > 1.1f)
                    {
                        if (DifficultyLevel == 3)
                            AITimer = -30;
                        else
                            AITimer = -100;
                    }
                    if (swingPercent > .95f && SwordTrail != null)
                    {
                        SwordTrail.FakeParent = null;
                        SwordTrail = null;
                    }
                    else if (SwordTrail != null)
                    {
                        SwordTrail.AIUpdate();
                        swingPercent = Mathf.Clamp01(swingPercent);
                        Vector2 circular = new Vector2(0, -1).RotatedBy((-30f + 270 * swingPercent * swingPercent) * Mathf.Deg2Rad * Utils.SignNoZero(Visual.transform.localScale.x));
                        for (int i = 0; i < 2; ++i)
                        {
                            float f = Utils.RandFloat(0.0f, 1);
                            f *= f;
                            Vector2 particlePosition = Vector2.Lerp(SwordTip.transform.position, SwordCollider.transform.position, f);
                            ParticleManager.NewParticle(particlePosition, Mathf.Lerp(3.75f, 2.5f, f), circular * Utils.RandFloat(3, 9), 0.4f, Utils.RandFloat(0.5f, 0.6f), ParticleManager.ID.Pixel, Color.red.WithAlpha(swingPercent));
                        }
                    }
                }
                else
                {
                    AITimer2 = 0;
                    SetAnimationDefaults(0.05f);
                    DefaultMovement(moveDir);
                }
            }
            else
            {
                if (SwordTrail != null)
                {
                    SwordTrail.FakeParent = null;
                    SwordTrail = null;
                }
                SetAnimationDefaults(0.05f);
                DefaultMovement(moveDir);
                if(toPlayerMagnitude > 12) //if my attack has not started and the player is far away, switch to shield bash state (to get closer to player)
                {
                    AITimer = -100;
                    AITimer2 = 0;
                    AIState = 1;
                }
            }
        }
        else if(AIState == 1) //Shield Bash
        {
            if (toPlayerMagnitude > 10 || AITimer > 0)
            {
                if (DifficultyLevel >= 2)
                {
                    float scaler = DifficultyLevel == 2 ? 1 : 3;
                    AITimer2 += 0.2f * scaler * Time.fixedDeltaTime;
                    AITimer2 = Mathf.Clamp(AITimer2, 0, scaler);
                }
                if (AITimer > 20)
                {
                    float windUpPercent = (AITimer - 20) / 40f;
                    float swingPercent = (AITimer - 70) / 40f;
                    RB.velocity *= Inertia;
                    if(swingPercent > 0)
                    {
                        RB.velocity += MoveSpeed * Mathf.Clamp01(swingPercent) * (3f + AITimer2) * moveDir;
                        //spawn particles while charging
                        BoxCollider2D c2D = ShieldHitbox;
                        Vector2 size = c2D.size;
                        Vector2 offset = c2D.offset;

                        Vector2 localPoint = offset + new Vector2(Utils.RandFloat(-size.x * 0.5f, size.x * 0.5f), Utils.RandFloat(-size.y * 0.5f, size.y * 0.5f));

                        ParticleManager.NewParticle(c2D.transform.TransformPoint(localPoint), 2f, RB.velocity * 1.3f, 0.2f, Utils.RandFloat(1.4f, 1.6f), ParticleManager.ID.Pixel, Color.red.WithAlpha(0.5f));
                    }
                    //else
                    //    AITimer2 = 0;
                    if (!HasPlayedChargeSound && windUpPercent > 1.3f)
                    {
                        HasPlayedChargeSound = true;
                        AudioManager.PlaySound(SoundID.Infect, transform.position, 1.0f, 1.4f);
                    }
                    if (swingPercent < 1)
                    {
                        AITimer++;
                    }
                    else
                    {
                        defenseBuffAmt = DifficultyLevel;
                    }
                    UpdateDirection(RB.velocity.x);
                    SetAnimationDefaults(1);
                    WindUpShield(windUpPercent);
                    ShieldBashAnimation(toPlayer, swingPercent);
                    if (toPlayerMagnitude < 10 || swingPercent > 1)
                    {
                        AITimer++;
                        if (swingPercent > 2f)
                        {
                            WindUpSword(1);
                            AITimer = 60;
                            AIState = 0;
                        }
                        else if(swingPercent > 1)
                        {
                            defenseBuffAmt = 1;
                        }
                    }
                }
                else
                {
                    HasPlayedChargeSound = false;
                    AITimer++;
                    SetAnimationDefaults(0.05f);
                    DefaultMovement(moveDir);
                }
            }
            else
            {
                AITimer2 = 0;
                if (AITimer < 0)
                    AITimer++;
                SetAnimationDefaults(0.05f);
                DefaultMovement(moveDir);
                if (toPlayerMagnitude < 8) //if my attack has not started and the player is close, switch to sword state (already close to player, no bash needed)
                {
                    AITimer = -100;
                    AIState = 0;
                }
            }
        }

        if (defenseBuffAmt > 0)
        {
            if (TryGetBuff<Defense>(out Defense existing))
                existing.Stacks = defenseBuffAmt;
            else
                AddBuff<Defense>(10000, defenseBuffAmt);
        }
        else
            RemoveBuff<Defense>(-1);
        Plume.transform.LerpLocalEulerZ(Mathf.Clamp(RB.velocity.x * 10f * Utils.SignNoZero(Visual.transform.localScale.x) + RB.velocity.y * 10f, -20, 20), 0.1f);
    }
    public override void OnKill()
    {
        base.OnKill();
        if (GorePieces != null)
        {
            UpdateRendererColorToDefault(1);
            int i = 0;
            foreach (var piece in GorePieces)
            {
                Vector2 fromCenter = piece.transform.position - transform.position;
                Gore g = Gore.TransformIntoGore(piece.gameObject, MyShadow, RB.velocity * Utils.RandFloat(1) + fromCenter.normalized * Utils.RandFloat(0, 7) + Utils.RandCircle(2.4f));
                if(i == 4) //body should go back a layer because otherwise it appears in front of helmet weird
                    g.GetComponent<SortingGroup>().sortingOrder--;
                ++i;
            }
        }
        DeathParticles(50, 0.5f, ColorHelper.LesserGray);
        AudioManager.PlaySound(SoundID.GhostDeath, transform.position, 1.1f, 0.25f);
    }
    public override Vector2 BuffOffset => new(0, 3.5f);
}
