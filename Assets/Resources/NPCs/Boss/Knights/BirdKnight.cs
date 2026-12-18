using UnityEngine;

public class BirdKnight : Enemy
{
    public Transform[] GorePieces;
    public override void ModifyInfectionShaderProperties(ref Color outlineColor, ref Color inlineColor, ref float inlineThreshold, ref float outlineSize, ref float additiveColorPower)
    {
        inlineThreshold = 0.05f;
        outlineSize *= 0.5f;
    }
    public override float MoveSpeed => 0.1f;
    public override float Inertia => 0.96f;
    public override void InitStatics(ref EnemyID.StaticEnemyData data)
    {
        data.BaseMaxLife = 100;
        data.BaseMaxCoin = 25;
        data.BaseMinCoin = 25;
        data.Cost = 10;
        data.WaveNumber = 10;
        data.Rarity = 6;
        data.BossEnemy = true;
    }
    public override void ModifyUIOffsets(ref Vector2 offset, ref float scale)
    {
        scale *= 0.775f;
        offset.x -= 0.34f;
        offset.y -= 0.7f;
    }
    public void UpdateDirection(float i)
    {
        i = i >= 0 ? 1 : -1;
        Visual.transform.localScale = new Vector3(i * 1.25f, 1.25f, 1);
    }
    public Transform Feather;
    public Transform LanceHand;
    public Transform ClawHand;
    public CircleCollider2D LanceTip;
    public int AIState = 0;
    public float AITimer = 0;
    public int FeathersThrown = 0;
    public bool HasPlayedChargeSound = false;
    public bool CanFireFeathers = false;
    public const float AttackDelay = 100;
    public const float WindUpTime = 75;
    public const float PrepareChargeTime = 25;
    public const float ChargeTime = 50;
    public const float FeatherThrowWindUpTime = 20;
    public const float FeatherThrowRate = 35;
    public Vector2 LockedInMoveDirection = Vector2.zero;
    public void SetAnimationDefaults(float p)
    {
        p = Mathf.Clamp01(p);
        LanceHand.transform.LerpLocalPosition(Vector2.zero, p);
        LanceHand.transform.LerpLocalEulerZ(0, p);
        ClawHand.transform.LerpLocalPosition(Vector2.zero, p);
        ClawHand.transform.LerpLocalEulerZ(0, p);
    }
    public void WindupAnimation(float p)
    {
        p = Mathf.Clamp01(p);
        LanceHand.transform.LerpLocalPosition(new Vector2(0.4f, 0.25f + p * 0.4f) + Utils.RandCircleEdge(0.02f * p), p * p);
        LanceHand.transform.LerpLocalEulerZ(78, p);
        ClawHand.transform.LerpLocalPosition(new Vector2(p * -0.2f, -0.1f), p);
    }
    public void PrepareAnimation(float p)
    {
        p = Mathf.Clamp01(p);
        LanceHand.transform.LerpLocalPosition(new Vector2(-0.5f, 0.2f), p);
        Vector2 toPlayer = (Target.Position - (Vector2)LanceHand.transform.position);
        toPlayer.x *= Utils.SignNoZero(Visual.transform.localScale.x);
        LanceHand.transform.LerpLocalEulerZ(-12 + toPlayer.ToRotation() * Mathf.Rad2Deg, p * p);
        ClawHand.transform.LerpLocalPosition(new Vector2(0.3f, 0.45f), p);
    }
    public void ChargeWindUpAnimation(float p)
    {
        p = Mathf.Clamp01(p);
        LanceHand.transform.LerpLocalPosition(new Vector2(0.7f, 0.0f), p);
        Vector2 offset = new Vector2(-Mathf.Sin(p * Mathf.PI * 1.5f) * (p * 0.75f + 0.75f), 0).RotatedBy(LanceHand.transform.localEulerAngles.z * Mathf.Deg2Rad);
        LanceHand.transform.localPosition = LanceHand.transform.localPosition + (Vector3)(offset);
    }
    public void FeatherThrowWindUpAnimation(float p)
    {
        p = Mathf.Clamp01(p);
        Vector2 toPlayer = Target.Position - (Vector2)transform.position;
        toPlayer.x *= Utils.SignNoZero(Visual.transform.localScale.x);
        toPlayer = toPlayer.normalized;
        ClawHand.transform.LerpLocalPosition(toPlayer * 0.25f + (toPlayer * 0.75f).RotatedBy(Utils.TwoPI / 3f), p * p);
        ClawHand.transform.LerpLocalEulerZ(45, p);

        LanceHand.transform.LerpLocalPosition(new Vector2(-0.7f, 0.3f), p);
        LanceHand.transform.LerpLocalEulerZ(-24, p * p);
    }
    public void ThrowShotgunAnimation(float p)
    {
        p = Mathf.Clamp01(p);
        if (p <= 0)
            return;
        Vector2 toPlayer = Target.Position - (Vector2)transform.position;
        toPlayer.x *= Utils.SignNoZero(Visual.transform.localScale.x);
        toPlayer = toPlayer.normalized;

        ClawHand.transform.LerpLocalPosition(toPlayer * 0.25f + (toPlayer * 0.75f).RotatedBy(Mathf.Lerp(Utils.TwoPI / 3f, -Utils.HalfPI, p)), p);
        ClawHand.transform.LerpLocalEulerZ(Mathf.Lerp(60, -45, p), p);
        LanceHand.transform.LerpLocalPosition(new Vector2(-0.6f, 0.3f), p);
        LanceHand.transform.LerpLocalEulerZ(-24 + Mathf.Sin(p * Mathf.PI) * 2, p );

        if (p > 0.25f && p < 0.9f)
        {
            Vector2 offset = (Vector2)ClawHand.transform.localPosition * 7;
            offset.x *= Utils.SignNoZero(Visual.transform.localScale.x);
            Vector2 ClawToPlayer = (Target.Position - (Vector2)ClawHand.transform.position).normalized;
            ParticleManager.NewParticle((Vector2)ClawHand.transform.position + ClawToPlayer * 0.25f, Utils.RandFloat(1.6f, 1.8f), ClawToPlayer * 5 + offset, 2, Utils.RandFloat(0.6f, .8f), ParticleManager.ID.Pixel, Color.red.WithAlpha(0.5f));
        }
    }
    public void DefaultMovement(Vector2 moveDir)
    {
        SetAnimationDefaults(0.1f + (AITimer / AttackDelay) * (AITimer / AttackDelay));
        RB.velocity += moveDir * MoveSpeed;
        RB.velocity *= Inertia;
        if (Mathf.Abs(RB.velocity.x) > 0.1f)
            UpdateDirection(RB.velocity.x);
    }
    public override void AI()
    {
        Vector2 toPlayer = Target.Position - (Vector2)transform.position;
        Vector2 moveDir = GetPathfindingToPlayerNorm();
        if(AITimer > AttackDelay || AITimer < 0 || (HasLineOfSightWithTarget && toPlayer.magnitude < 24))
            AITimer++;
        else
            AITimer = 0;
        if (AIState == 0) //ChargeAttack
        {
            if (AITimer > AttackDelay) // Begin winding up attack
            {
                float prepDelay = AttackDelay + WindUpTime + 40;
                float chargeDelay = prepDelay + PrepareChargeTime + 5;
                float windUpPercent = (AITimer - AttackDelay) / WindUpTime;
                float preparePercent = (AITimer - prepDelay) / PrepareChargeTime;
                float chargePercent = (AITimer - chargeDelay) / ChargeTime;

                SetAnimationDefaults(1);
                WindupAnimation(windUpPercent);
                PrepareAnimation(preparePercent);
                ChargeWindUpAnimation(chargePercent);

                if (windUpPercent > 0.8f && windUpPercent < 1.4f)
                {
                    if (!HasPlayedChargeSound && windUpPercent > 1.2f)
                    {
                        HasPlayedChargeSound = true;
                        AudioManager.PlaySound(SoundID.Infect, transform.position, 1.0f, 1.6f);
                    }
                    Vector2 randCircle = Utils.RandCircleEdge(1);
                    ParticleManager.NewParticle((Vector2)LanceTip.bounds.center + randCircle + new Vector2(0, Utils.RandFloat(-2.5f, 0.25f)), Utils.RandFloat(1, 2), -randCircle * 5, 1, 0.3f, ParticleManager.ID.Pixel, Color.red);
                }
                else
                    HasPlayedChargeSound = false;

                if (chargePercent >= 1f) 
                {
                    AITimer = -110;
                    RB.velocity *= 0.5f;
                    RB.velocity += 24 * toPlayer.normalized;
                    LockedInMoveDirection = RB.velocity;
                    AudioManager.PlaySound(SoundID.GolemMultiShoot, transform.position, 1.5f, 1.5f);
                }
                else if (windUpPercent < 1.0f)
                {
                    RB.velocity += 0.05f * MoveSpeed * moveDir;
                    UpdateDirection(RB.velocity.x);
                    RB.velocity *= Inertia;
                }
                else
                {
                    RB.velocity += 1.2f * Mathf.Clamp01(chargePercent) * moveDir;
                    UpdateDirection(toPlayer.x);
                    RB.velocity *= Inertia;
                }
            }
            else if (AITimer < 0)
            {
                if (LockedInMoveDirection.magnitude > 1)
                {
                    for (int i = 0; i < Utils.RandInt(1, 3); ++i)
                        ParticleManager.NewParticle(LanceTip.bounds.center, Utils.RandFloat(2, 2.5f), LockedInMoveDirection * Utils.RandFloat(-0.2f, 0.8f), 1, Utils.RandFloat(0.5f, 1.4f), ParticleManager.ID.Pixel, Color.red);
                }
                if (AITimer % 10 == 0)
                {
                    AudioManager.PlaySound(SoundID.GolemMultiShoot, transform.position, 1.5f, 2.5f);
                }
                if (AITimer % 20 == 0)
                {
                    Vector2 norm = LockedInMoveDirection.normalized;
                    for (int i = -1; i <= 1; i += 2)
                        Projectile.NewProjectile<RedFeather>(LanceTip.bounds.center, (norm * 2).RotatedBy(Mathf.PI * i / 2f), 1, this, 1);
                }
                if (AITimer == -1)
                {
                    Vector2 norm = LockedInMoveDirection.normalized;
                    for (int i = -1; i <= 1; ++i)
                        Projectile.NewProjectile<RedFeather>(LanceTip.bounds.center, (norm * 3).RotatedBy(Mathf.PI * i * 0.15f), 1, this, 1);
                    AITimer = 0;
                    AIState = 1;
                }
                UpdateDirection(RB.velocity.x);
            }
            else //Default move behavior
                DefaultMovement(moveDir);
        }
        else if(AIState == 1) //ShotgunAttack
        {
            if(AITimer >= AttackDelay)
            {
                UpdateDirection(toPlayer.x);
                RB.velocity *= Inertia * 0.95f;

                float windUpPercent = (AITimer - AttackDelay) / FeatherThrowWindUpTime;
                float throwPercent = (AITimer - AttackDelay - FeatherThrowWindUpTime) / FeatherThrowRate;
                Vector2 ClawToPlayer = (Target.Position - (Vector2)ClawHand.transform.position).normalized;
                if(throwPercent > 0.65f)
                {
                    if(CanFireFeathers)
                    {
                        int count = FeathersThrown + 2;
                        for (int i = 0; i < count; ++i)
                        {
                            Vector2 circular = ClawToPlayer.RotatedBy(Mathf.Lerp(-1, 1, (i + 0.5f) / count) * (10 + count * 10f) * Mathf.Deg2Rad);
                            Projectile.NewProjectile<RedFeather>((Vector2)ClawHand.transform.position + circular * 0.75f, circular * (3f - FeathersThrown), 1, this, 1);
                        }
                        AudioManager.PlaySound(SoundID.GolemShoot, ClawHand.transform.position, 1.5f, 1.5f);
                        CanFireFeathers = false;
                        RB.velocity += -toPlayer * (0.05f * count);
                        ++FeathersThrown;
                    }
                }
                if (throwPercent > 1)
                {
                    if(FeathersThrown < 3)
                    {
                        AITimer = AttackDelay + FeatherThrowWindUpTime + 10;
                        CanFireFeathers = true;
                    }
                    else if(throwPercent > 1.5f)
                    {
                        AITimer = 0;
                        AIState = 0;
                        RB.velocity *= 0.1f;
                        RB.velocity += toPlayer * 0.1f;
                    }
                    else
                        SetAnimationDefaults(0.1f);
                }
                else
                    ThrowShotgunAnimation(throwPercent);
                if (throwPercent < 0)
                {
                    SetAnimationDefaults(1);
                    FeatherThrowWindUpAnimation(windUpPercent);
                }
            }
            else
            {
                FeathersThrown = 0;
                CanFireFeathers = true;
                DefaultMovement(moveDir);
            }
        }
        float tilt = Mathf.Sqrt(Mathf.Abs(RB.velocity.x)) * Utils.SignNoZero(Visual.transform.localScale.x) * -0.5f;
        tilt += RB.velocity.y * 1.0f * Utils.SignNoZero(Visual.transform.localScale.x);
        if (AITimer < 0)
            tilt = 0;
        Visual.transform.localEulerAngles = Vector3.forward * Mathf.LerpAngle(Visual.transform.localEulerAngles.z, tilt, 0.05f);
        Feather.transform.LerpLocalEulerZ(Mathf.Clamp(RB.velocity.x * 15f * Utils.SignNoZero(Visual.transform.localScale.x) + RB.velocity.y * 10f, -25, 25), 0.1f);
    }
    public override void OnKill()
    {
        if(GorePieces != null)
        {
            UpdateRendererColorToDefault(1);
            foreach(var piece in GorePieces)
            {
                Vector2 fromCenter = piece.transform.position - transform.position;
                float distanceFromShadow = piece.transform.position.y - MyShadow.transform.position.y;
                if (distanceFromShadow < 0)
                    distanceFromShadow = 0;
                Gore.TransformIntoGore(piece.gameObject, RB.velocity * Utils.RandFloat(1) + fromCenter.normalized * Utils.RandFloat(0, 7) + Utils.RandCircle(2.4f), distanceFromShadow + 0.1f);
            }
        }
        DeathParticles(50, 0.5f, ColorHelper.LesserGray);
        AudioManager.PlaySound(SoundID.DuckDeath, transform.position, 0.25f, 1.2f);
    }
}
