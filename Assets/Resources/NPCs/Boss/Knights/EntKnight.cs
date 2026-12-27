using UnityEngine;

public class EntKnight : KnightBoss
{
    public override float AddedSpeedMultiplier()
    {
        if (DifficultyLevel == 3)
            return 0.6f;
        if (DifficultyLevel == 2)
            return 0.15f;
        return 0;
    }
    public Transform Plume;
    public override void ModifyInfectionShaderProperties(ref Color outlineColor, ref Color inlineColor, ref float inlineThreshold, ref float outlineSize, ref float additiveColorPower)
    {
        inlineThreshold = 0.02f;
        outlineSize *= 0.5f;
    }
    public override void ModifyUIOffsets(ref Vector2 offset, ref float scale)
    {
        offset.y -= 0.25f;
        offset.x -= 0.3f;
        scale *= 0.875f;
    }
    public override void InitStatics(ref EnemyID.StaticEnemyData data)
    {
        data.BaseMaxLife = 280;
        data.BaseMaxCoin = 25;
        data.BaseMinCoin = 25;
        data.Cost = 10;
        data.WaveNumber = 10;
        data.Rarity = 6;
        data.BossEnemy = true;
    }
    public const float HammerThrowRecoveryTime = 60f;
    public override float MoveSpeed => 0.5f * (1 + AccelerationTimer);
    public override float Inertia => 0.9f;
    public float AccelerationTimer = 0;
    public float FakeJumpTimer = 0;
    public bool HasPlayedChargeSound = false;
    public float HammerExpendedTimer = 1.0f;
    public Transform Helmet;
    public Transform HammerArm;
    public Transform OtherArm;
    public SpriteRenderer Hammer;
    public Transform HammerTop;
    public Transform HammerEdge;
    public Transform HammerRotationOrigin;
    public void UpdateDirection(float i)
    {
        i = i >= 0 ? 1 : -1;
        Visual.transform.localScale = new Vector3(i * Mathf.Abs(Visual.transform.localScale.x), Visual.transform.localScale.y, 1);
    }
    public void DefaultMovement(Vector2 toTarget)
    {
        RB.velocity += toTarget * MoveSpeed;
        RB.velocity *= Inertia;
        if (Mathf.Abs(RB.velocity.x) > 0.5f && AITimer >= -HammerThrowRecoveryTime + 10f)
            UpdateDirection(RB.velocity.x);
    }
    public void SetAnimationDefaults(float p)
    {
        p = Mathf.Clamp01(p);
        HammerArm.LerpLocalPosition(Vector2.zero, p);
        HammerArm.LerpLocalEulerZ(0, p);
        OtherArm.LerpLocalPosition(Vector2.zero, p);
        OtherArm.LerpLocalEulerZ(0, p);
        Helmet.LerpLocalPosition(Vector2.zero, p);
        Helmet.LerpLocalEulerZ(0, p);
        HammerRotationOrigin.transform.LerpLocalEulerZ(-35, p);
        HammerRotationOrigin.transform.LerpLocalScale(Vector3.one, p);
        HammerArm.transform.LerpLocalScale(Vector3.one, p);
    }
    public void WindupAnimation(float p)
    {
        float originalP = p;
        p = Mathf.Clamp01(p);
        HammerArm.LerpLocalPosition(new Vector2(-0.25f + Mathf.Sin(Mathf.PI * p) * 0.65f, 0.4f + p * 0.4f) + Utils.RandCircleEdge(0.02f * p), p * p);
        HammerArm.LerpLocalEulerZ(100, p);


        HammerRotationOrigin.transform.LerpLocalEulerZ(-90, p);

        Helmet.transform.LerpLocalEulerZ(15, p);
        if (originalP > 0.8f)
        {
            HammerArm.LerpLocalScale(Vector3.one * 1.1f, originalP - 0.8f);
            HammerRotationOrigin.transform.LerpLocalScale(Vector3.one * 1.3f, originalP - 0.8f);
            if (originalP < 1.5f)
            {
                Vector2 toTop = (Vector2)HammerTop.position - (Vector2)HammerRotationOrigin.transform.position;
                ParticleManager.NewParticle(HammerRotationOrigin.transform.position, Utils.RandFloat(1.8f, 2.4f) * originalP, toTop * 4, 4, Utils.RandFloat(.5f, 1.0f), ParticleManager.ID.Pixel, Color.red.WithAlpha(0.5f));
            }
        }
    }
    public void HammerThrowWindUp(float p)
    {
        p = Mathf.Clamp01(p);
        HammerArm.LerpLocalPosition(new Vector2(0.1f + Mathf.Sin(Mathf.PI * p) * 0.3f, 0.1f + p * 0.1f), p * p);
        HammerArm.LerpLocalEulerZ(70, p);
        HammerRotationOrigin.transform.LerpLocalEulerZ(-40, p);
        Helmet.transform.LerpLocalEulerZ(15, p);
    }
    public void HammerThrowAnimation(float p)
    {
        p = Mathf.Clamp01(p);
        p *= p;
        HammerArm.LerpLocalPosition(new Vector2(Mathf.Sin(Mathf.PI * p) * 0.3f, -0.3f), p);
        HammerArm.LerpLocalEulerZ(-30, p);
        HammerRotationOrigin.transform.LerpLocalEulerZ(-60, p);
        Helmet.transform.LerpLocalEulerZ(-5, p);
    }
    public void OtherHandGrabAnimation(float p)
    {
        p = Mathf.Clamp01(p);
        //Vector2 otherDistance = new Vector2(1.2f, 0).RotatedBy(Mathf.Deg2Rad * 70);
        Transform otherParent = OtherArm.parent;
        Vector2 otherArmHoldPos = new(0.965f, 0.705f);
        OtherArm.transform.LerpLocalPosition(otherArmHoldPos, p);
        OtherArm.transform.LerpLocalEulerZ(-otherParent.localEulerAngles.z + 100, p);
    }
    public void SlamAnimation(float p)
    {
        p = Mathf.Clamp01(p);
        float pSQR = p * p;
        HammerArm.LerpLocalPosition(new Vector2(-0.2f + Mathf.Sin(Mathf.PI * p) * 0.55f, 0.2f), pSQR);
        HammerArm.LerpLocalEulerZ(-30, pSQR);
        HammerRotationOrigin.transform.LerpLocalEulerZ(-90, pSQR);

        Helmet.transform.LerpLocalEulerZ(-20, pSQR);
    }
    public void RecoveryAnimation(float p)
    {
        p = Mathf.Clamp01(p);
        float pSin = Mathf.Sin(Mathf.PI * p);
        HammerArm.LerpLocalPosition(new Vector2(0.35f, -0.1f), pSin);
        HammerArm.LerpLocalEulerZ(40, pSin);
        HammerRotationOrigin.transform.LerpLocalEulerZ(-70, pSin);

        Helmet.transform.LerpLocalEulerZ(-10, pSin);
    }
    public static readonly float HammerReboundHitSpeed = 50;
    public override void AI()
    {
        Vector2 toPlayer = Target.Position - (Vector2)transform.position;
        float toPlayerMagnitude = toPlayer.magnitude;
        Vector2 moveDir = GetPathfindingToPlayerNorm();

        if (AIState == 0) //Hammer Slam
        {
            if ((toPlayerMagnitude < 8 || AITimer > 0) && HammerExpendedTimer >= 1)
            {
                AccelerationTimer -= 0.015f;
                AITimer++;
                if (AITimer > 50) //Hammer throw attack!
                {
                    float windUpPercent = (AITimer - 50) / 40f;
                    float slamPercent = (AITimer - 120) / 40f;
                    float recoveryPercent = (AITimer - 160) / HammerReboundHitSpeed;

                    if (windUpPercent < 0.9f)
                        UpdateDirection(toPlayer.x);
                    else
                    {
                        if (!HasPlayedChargeSound && windUpPercent > 1.1f)
                        {
                            HasPlayedChargeSound = true;
                            AudioManager.PlaySound(SoundID.Infect, transform.position, 1.0f, 1.6f);
                        }
                    }

                    RB.velocity *= Inertia;

                    SetAnimationDefaults(1);
                    WindupAnimation(windUpPercent);
                    SlamAnimation(slamPercent);
                    RecoveryAnimation(recoveryPercent);
                    OtherHandGrabAnimation(windUpPercent);

                    bool shockWave = false;
                    if (slamPercent > 1 && AITimer2 <= 0)
                    {
                        AITimer2 = 1;
                        shockWave = true;
                    }
                    else if (recoveryPercent > 1f)
                    {
                        int totalHits = DifficultyLevel;
                        if (AITimer2 < totalHits)
                        {
                            AITimer = 160;
                            AITimer2++;
                            shockWave = true;
                        }
                        else
                        {
                            AIState = 1;
                            AITimer2++;
                            AITimer = -100;
                            shockWave = true;
                        }
                    }
                    if (shockWave)
                    {
                        FakeJumpTimer = 1;
                        AudioManager.PlaySound(SoundID.WoodBreak, HammerEdge.position, 0.3f, 1.5f);
                        Vector2 HammerToPlayer = Target.Position - (Vector2)HammerEdge.position;
                        HammerToPlayer = HammerToPlayer.normalized;
                        int hitNumber = (int)AITimer2 - 1;
                        int max = 4 + 4 * hitNumber;
                        bool doubleBullets = hitNumber == 3;
                        if (DifficultyLevel >= 3 && !doubleBullets)
                            max += 2;
                        HammerToPlayer *= 7 + hitNumber * 2.5f + (doubleBullets ? 2 : 0);
                        for (int i = 0; i < max; ++i)
                        {
                            float p = Utils.TwoPI * i / (float)max;
                            if(doubleBullets)
                            {
                                Projectile.NewProjectile<Bullet>(HammerEdge.position, HammerToPlayer.RotatedBy(p), 1, this, 1.5f, 1, 0, 0, 1, 2f);
                                Projectile.NewProjectile<Bullet>(HammerEdge.position, HammerToPlayer.RotatedBy(p), 1, this, 1.5f, 1, 0, 0, 1, -2f);
                            }
                            else
                                Projectile.NewProjectile<Bullet>(HammerEdge.position, HammerToPlayer.RotatedBy(p), 1, this, 1 + hitNumber * 0.1f);

                        }
                        for (int i = 0; i < 30; ++i)
                        {
                            Vector2 circular = new Vector2(1, 0).RotatedBy(Utils.RandFloat(Mathf.PI * 2));
                            circular.y *= 0.5f;
                            ParticleManager.NewParticle(HammerEdge.position, Utils.RandFloat(0.5f, 0.6f), circular * Utils.RandFloat(8, 10) + Vector2.up, 1, Utils.RandFloat(.5f, .6f), ParticleManager.ID.Trail, Color.red.WithAlpha(0.5f));
                        }
                        if (AITimer < 0)
                            AITimer2 = 0;
                        //Projectile.NewProjectile<HammerShockwave>(HammerEdge.position, Vector2.zero, 1, this);
                    }
                }
                else
                {
                    HasPlayedChargeSound = false;
                    SetAnimationDefaults(0.05f);
                    DefaultMovement(moveDir);
                }
            }
            else
            {
                AccelerationTimer += 0.005f;
                if (AITimer < 0)
                    ++AITimer;
                AITimer2 = 0;
                SetAnimationDefaults(0.05f);
                DefaultMovement(moveDir);
            }
        }
        else if (AIState == 1) //Hammer Throw
        {
            if (toPlayerMagnitude < 16 || AITimer > 0 || AITimer2 > 0)
            {
                AccelerationTimer -= 0.015f;
                AITimer++;
                if (AITimer > 20) //Hammer throw attack!
                {
                    float windUpPercent = (AITimer - 20) / 60f;
                    float throwPercent = (AITimer - 90) / 30f;
                    RB.velocity *= Inertia;

                    SetAnimationDefaults(1);
                    HammerThrowWindUp(windUpPercent);
                    HammerThrowAnimation(throwPercent);

                    if (throwPercent < 0.7f)
                        UpdateDirection(toPlayer.x);

                    if (throwPercent > 0.7f && HammerExpendedTimer >= 1)
                    {
                        //Throw hammer to test 
                        Vector2 hammerToPlayer = (Target.Position - (Vector2)Hammer.transform.position).normalized;
                        Vector2 velo = hammerToPlayer * 8;
                        Vector2 targetPos = (Vector2)Hammer.transform.position + velo;
                        int bounceCount = DifficultyLevel + 1;
                        Projectile.NewProjectile<HammerThrow>(Hammer.transform.position, velo, 1, this,
                            targetPos.x, targetPos.y, Hammer.transform.eulerAngles.z, Utils.SignNoZero(Visual.transform.localScale.x), bounceCount, Mathf.Abs(Visual.transform.localScale.x));
                        HammerExpendedTimer = 0;
                        RB.velocity -= toPlayer * 0.5f;
                        AudioManager.PlaySound(SoundID.Teleport, transform.position, 1f, 1.2f);
                    }
                    if (throwPercent > 1.0f)
                    {
                        int bonusThrows = DifficultyLevel - 1;
                        if (AITimer2 > bonusThrows)
                        {
                            AIState = 0;
                            AITimer = -HammerThrowRecoveryTime;
                            AITimer2 = 0;
                        }
                        else
                        {
                            AIState = 1;
                            AITimer = -HammerThrowRecoveryTime;
                            AITimer2++;
                        }
                    }
                }
                else
                {
                    RB.velocity *= Inertia;
                    HasPlayedChargeSound = false;
                    SetAnimationDefaults(0.05f);
                }
            }
            else
            {
                AccelerationTimer += 0.005f;
                if(AITimer < 0)
                    ++AITimer;
                AITimer2 = 0;
                SetAnimationDefaults(0.05f);
                DefaultMovement(moveDir);
            }
        }

        if (HammerExpendedTimer < 1 && AITimer > -HammerThrowRecoveryTime * 0.5f && AITimer < 5)
            HammerExpendedTimer += 2f / HammerThrowRecoveryTime;
        HammerExpendedTimer = Mathf.Clamp01(HammerExpendedTimer);
        Hammer.transform.localScale = Vector3.one * (Mathf.Sin(Mathf.PI * HammerExpendedTimer) * 0.7f + HammerExpendedTimer);
        AccelerationTimer = Mathf.Clamp(AccelerationTimer, 0, 1 + DifficultyLevel);

        float dir = Utils.SignNoZero(Visual.transform.localScale.x);
        float tilt = Mathf.Sqrt(Mathf.Abs(RB.velocity.x)) * dir * -1f;
        tilt += RB.velocity.y * 1.0f * dir;
        if(FakeJumpTimer > 0)
        {
            FakeJumpTimer -= 1.5f / HammerReboundHitSpeed;
            FakeJumpTimer = Mathf.Clamp01(FakeJumpTimer);
            float jumpSin = Mathf.Sin(Mathf.PI * FakeJumpTimer);
            tilt += jumpSin * 5f * dir;
            Visual.transform.localPosition = new Vector2(0, jumpSin * 0.5f);
        }
        else
        {
            Visual.transform.localPosition = Vector2.zero;
        }
        Visual.transform.localEulerAngles = Vector3.forward * Mathf.LerpAngle(Visual.transform.localEulerAngles.z, tilt, 0.05f);
        Plume.transform.LerpLocalEulerZ(Mathf.Clamp(RB.velocity.x * -4f * Utils.SignNoZero(Visual.transform.localScale.x) + RB.velocity.y * 8f, -15, 15), 0.1f);
    }
    public override void OnKill()
    {
        base.OnKill();
        if (GorePieces != null)
        {
            UpdateRendererColorToDefault(1);
            foreach (var piece in GorePieces)
            {
                Vector2 fromCenter = piece.transform.position - transform.position;
                Gore.TransformIntoGore(piece.gameObject, MyShadow, RB.velocity * Utils.RandFloat(1) + fromCenter.normalized * Utils.RandFloat(0, 7) + Utils.RandCircle(2.4f));
            }
        }
        DeathParticles(50, 0.5f, ColorHelper.LesserGray);
        AudioManager.PlaySound(SoundID.BathBombBurst, transform.position, 0.5f, 0.9f);
        AudioManager.PlaySound(SoundID.GhostDeath, transform.position, 1.1f, 0.25f);
        for(int j = 1; j <= 3; ++j)
        {
            int count = j * 2 + 6;
            for (int i = 0; i < count; ++i)
                Projectile.NewProjectile<Bullet>(transform.position, new Vector2(0, 6 + j * 1).RotatedBy(Utils.TwoPI * i / count), 1, this);
        }
        if(Partner1 == null && Partner2 == null && DifficultyLevel == 3)
        {
            int count = 10;
            for (int i = 0; i < count; ++i)
            {
                float p = Utils.TwoPI * i / (float)count;
                Vector2 velo = new Vector2(0, 10).RotatedBy(Utils.TwoPI * i / count);
                Projectile.NewProjectile<Bullet>(transform.position, velo, 1, this, 1.25f, 1, 0, 0, 1, 2f);
                Projectile.NewProjectile<Bullet>(transform.position, velo, 1, this, 1.25f, 1, 0, 0, 1, -2f);
            }
        }
    }
    public override void UIAI()
    {
        Hammer.transform.localScale = Vector3.one;
    }
}
