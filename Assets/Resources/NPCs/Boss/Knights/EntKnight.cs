using UnityEngine;

public class EntKnight : Ent
{
    public Transform Plume;
    public override void ModifyInfectionShaderProperties(ref Color outlineColor, ref Color inlineColor, ref float inlineThreshold, ref float outlineSize, ref float additiveColorPower)
    {
        inlineThreshold = 0.02f;
        outlineSize *= 0.5f;
    }
    public override void ModifyUIOffsets(ref Vector2 offset, ref float scale)
    {
        offset.y += 0.15f;
        scale *= 1.4f;
    }
    public override void InitStatics(ref EnemyID.StaticEnemyData data)
    {
        data.BaseMaxLife = 100;
        data.BaseMaxCoin = 25;
        data.BaseMinCoin = 25;
        data.Cost = 10;
        data.WaveNumber = 10;
        data.Rarity = 6;
    }
    public override float MoveSpeed => 0.5f * (1 + AccelerationTimer);
    public override float Inertia => 0.9f;
    public float AITimer = 0;
    public float AITimer2 = 0;
    public float AccelerationTimer = 0;
    public float FakeJumpTimer = 0;
    public int AIState = 0;
    public bool HasPlayedChargeSound = false;
    public Transform Helmet;
    public Transform HammerArm;
    public Transform OtherArm;
    public SpriteRenderer Hammer;
    public Transform HammerTop;
    public Transform HammerEdge;
    public void DefaultMovement(Vector2 toTarget)
    {
        RB.velocity += toTarget * MoveSpeed;
        RB.velocity *= Inertia;
        if (Mathf.Abs(RB.velocity.x) > 0.1f)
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
        Hammer.transform.LerpLocalEulerZ(-35, p);
        Hammer.transform.LerpLocalScale(Vector3.one, p);
        HammerArm.transform.LerpLocalScale(Vector3.one, p);
    }
    public void WindupAnimation(float p)
    {
        float originalP = p;
        p = Mathf.Clamp01(p);
        HammerArm.LerpLocalPosition(new Vector2(-0.25f + Mathf.Sin(Mathf.PI * p) * 0.65f, 0.4f + p * 0.4f) + Utils.RandCircleEdge(0.02f * p), p * p);
        HammerArm.LerpLocalEulerZ(100, p);


        Hammer.transform.LerpLocalEulerZ(-90, p);

        Helmet.transform.LerpLocalEulerZ(15, p);
        if (originalP > 0.8f)
        {
            HammerArm.LerpLocalScale(Vector3.one * 1.1f, originalP - 0.8f);
            Hammer.transform.LerpLocalScale(Vector3.one * 1.3f, originalP - 0.8f);
            if (originalP < 1.5f)
            {
                Vector2 toTop = (Vector2)HammerTop.position - (Vector2)Hammer.transform.position;
                ParticleManager.NewParticle(Hammer.transform.position, Utils.RandFloat(1.8f, 2.4f) * originalP, toTop * 4, 4, Utils.RandFloat(.5f, 1.0f), ParticleManager.ID.Pixel, Color.red.WithAlpha(0.5f));
            }
        }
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
        Hammer.transform.LerpLocalEulerZ(-90, pSQR);

        Helmet.transform.LerpLocalEulerZ(-20, pSQR);
    }
    public void RecoveryAnimation(float p)
    {
        p = Mathf.Clamp01(p);
        float pSin = Mathf.Sin(Mathf.PI * p);
        HammerArm.LerpLocalPosition(new Vector2(0.35f, -0.1f), pSin);
        HammerArm.LerpLocalEulerZ(40, pSin);
        Hammer.transform.LerpLocalEulerZ(-70, pSin);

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
            if (toPlayerMagnitude < 8 || AITimer > 0)
            {
                AITimer++;
                if(AITimer > 50) //Hammer throw attack!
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
                    if(slamPercent > 1 && AITimer2 <= 0)
                    {
                        AITimer2 = 1;
                        shockWave = true;
                    }
                    else if (recoveryPercent > 1f)
                    {
                        if(AITimer2 < 2)
                        {
                            AITimer = 160;
                            AITimer2++;
                            shockWave = true;
                        }
                        else
                        {
                            AIState = 1;
                            AITimer2 = 0;
                            AITimer = -100;
                            shockWave = true;
                        }
                    }
                    if(shockWave)
                    {
                        FakeJumpTimer = 1;
                        AudioManager.PlaySound(SoundID.WoodBreak, HammerEdge.position, 0.3f, 1.5f);
                        Vector2 HammerToPlayer = Target.Position - (Vector2)HammerEdge.position;
                        HammerToPlayer = HammerToPlayer.normalized;
                        int hitNumber = (int)AITimer2 == 1 ? 0 : (int)AITimer2 == 2 ? 1 : 2;
                        HammerToPlayer *= 7 + hitNumber * 2.5f;
                        int max = 4 + 4 * hitNumber;
                        for (int i = 0; i < max; ++i)
                        {
                            float p = Utils.TwoPI * i / (float)max;
                            Projectile.NewProjectile<Bullet>(HammerEdge.position, HammerToPlayer.RotatedBy(p), 1, this, 1 + hitNumber * 0.1f);
                        }
                        for(int i = 0; i < 30; ++i)
                        {
                            Vector2 circular = new Vector2(1, 0).RotatedBy(Utils.RandFloat(Mathf.PI * 2));
                            circular.y *= 0.5f;
                            ParticleManager.NewParticle(HammerEdge.position, Utils.RandFloat(0.5f, 0.6f), circular * Utils.RandFloat(8, 10) + Vector2.up, 1, Utils.RandFloat(.5f, .6f), ParticleManager.ID.Trail, Color.red.WithAlpha(0.5f));
                        }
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
                AITimer = AITimer2 = 0;
                SetAnimationDefaults(0.05f);
                DefaultMovement(moveDir);
            }
        }
        else if(AIState == 1) //Hammer Throw
        {
            if (toPlayerMagnitude < 8 || AITimer > 0)
            {
                AITimer++;
                if (AITimer > 20) //Hammer throw attack!
                {
                    float windUpPercent = (AITimer - 20) / 60f;
                    RB.velocity *= Inertia;

                    if(windUpPercent > 2.0)
                    {
                        AIState = 1;
                        AITimer = 20;
                        AITimer2 = 0;
                        //Throw hammer to test 
                        Projectile.NewProjectile<HammerThrow>(Hammer.transform.position, toPlayer.normalized * 10, 1, this, Target.Position.x, Target.Position.y);
                    }

                    SetAnimationDefaults(1);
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
                AITimer = AITimer2 = 0;
                SetAnimationDefaults(0.05f);
                DefaultMovement(moveDir);
            }
        }

        if (toPlayerMagnitude < 10)
        {
            AccelerationTimer -= 0.015f;
        }
        else if (AITimer < 50)
        {
            AccelerationTimer += 0.005f;
        }
        AccelerationTimer = Mathf.Clamp(AccelerationTimer, 0, 2);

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
        DeathParticles(20, 0.5f, new Color(.56f, .36f, .25f));
        AudioManager.PlaySound(SoundID.BathBombBurst, transform.position, 0.5f, 0.9f);
        for (int i = 0; i < 8; ++i)
            Projectile.NewProjectile<Bullet>(transform.position, new Vector2(0, 7).RotatedBy(Mathf.PI * i / 4f), 1, this);
    }
}
