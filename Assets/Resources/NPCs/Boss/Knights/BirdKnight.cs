using UnityEngine;

public class BirdKnight : Enemy
{
    public override void ModifyInfectionShaderProperties(ref Color outlineColor, ref Color inlineColor, ref float inlineThreshold, ref float outlineSize, ref float additiveColorPower)
    {
        inlineThreshold = 0.05f;
        outlineSize *= 0.5f;
    }
    public override float MoveSpeed => 0.1f;
    public override float Inertia => 0.96f;
    public override void InitStatics(ref EnemyID.StaticEnemyData data)
    {
        data.BaseMaxLife = 10;
        data.BaseMaxCoin = 25;
        data.BaseMinCoin = 25;
        data.Cost = 10;
        data.WaveNumber = 10;
    }
    public override void ModifyUIOffsets(ref Vector2 offset, ref float scale)
    {
        scale *= 1.1f;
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
    public float AITimer = 0;
    public bool HasPlayedChargeSound = false;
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
    public override void AI()
    {
        Vector2 moveDir = GetPathfindingToPlayerNorm();
        int soundChance = Random.Range(1, 500);
        if (soundChance == 1)
        {
            AudioManager.PlaySound(SoundID.DuckNoise, transform.position, 0.13f, 1.2f);
        }
        AITimer++;
        if(AITimer > 100) // Begin winding up attack
        {
            float windUpPercent = (AITimer - 100) / 75f;
            float preparePercent = (AITimer - 215) / 25f;
            float chargePercent = (AITimer - 245) / 50f;

            SetAnimationDefaults(1);
            WindupAnimation(windUpPercent);
            PrepareAnimation(preparePercent);
            ChargeWindUpAnimation(chargePercent);

            if (windUpPercent > 0.8f && windUpPercent < 1.4f)
            {
                if(!HasPlayedChargeSound && windUpPercent > 1.2f)
                {
                    HasPlayedChargeSound = true;
                    AudioManager.PlaySound(SoundID.Infect, transform.position, 1.0f, 1.6f);
                }
                Vector2 randCircle = Utils.RandCircleEdge(1);
                ParticleManager.NewParticle((Vector2)LanceTip.bounds.center + randCircle + new Vector2(0, Utils.RandFloat(-1.5f, 0.5f)), Utils.RandFloat(1, 2), -randCircle * 5, 1, 0.3f, ParticleManager.ID.Pixel, ColorHelper.RarityColors[5]);
            }
            else
                HasPlayedChargeSound = false;

            if (chargePercent >= 1f) //cycle for now
            {
                AITimer = -110;
                RB.velocity += 24 * moveDir;
                AudioManager.PlaySound(SoundID.GolemMultiShoot, transform.position, 1.5f, 1.5f);
            }
            else if(windUpPercent < 1.0f)
            {
                RB.velocity += (0.05f * MoveSpeed + Mathf.Clamp01(chargePercent) * 0.5f) * moveDir;
                UpdateDirection(RB.velocity.x);
                RB.velocity *= Inertia;
            }
            else
            {
                UpdateDirection(Target.Position.x - transform.position.x);
                RB.velocity *= Inertia;
            }
        }
        else if(AITimer < 0)
        {
            if(RB.velocity.magnitude > 1)
            {
                for(int i = 0; i < Utils.RandInt(1, 3); ++i)
                    ParticleManager.NewParticle(LanceTip.bounds.center, Utils.RandFloat(2, 2.5f), RB.velocity * Utils.RandFloat(-0.2f, 0.8f), 1, Utils.RandFloat(0.5f, 1.4f), ParticleManager.ID.Pixel, ColorHelper.RarityColors[5]);
            }
            if(AITimer % 10 == 0)
            {
                AudioManager.PlaySound(SoundID.GolemMultiShoot, transform.position, 1.5f, 2.5f);
            }
            if (AITimer % 20 == 0)
                for (int i = -1; i <= 1; i += 2)
                    Projectile.NewProjectile<RedFeather>(LanceTip.bounds.center, (RB.velocity.normalized * 2).RotatedBy(Mathf.PI * i / 2f), 1, this, 1);
            if(AITimer == -1)
            {
                for (int i = -1; i <= 1; ++i)
                    Projectile.NewProjectile<RedFeather>(LanceTip.bounds.center, (RB.velocity.normalized * 3).RotatedBy(Mathf.PI * i * 0.15f), 1, this, 1);
            }
            UpdateDirection(RB.velocity.x);
        }
        else //Default move behavior
        {
            SetAnimationDefaults(0.1f + (AITimer / 100f) * (AITimer / 100f));
            RB.velocity += moveDir * MoveSpeed;
            RB.velocity *= Inertia;
            if (Mathf.Abs(RB.velocity.x) > 0.1f)
                UpdateDirection(RB.velocity.x);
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
        DeathParticles(20, 0.5f, Color.white);
        AudioManager.PlaySound(SoundID.DuckDeath, transform.position, 0.25f, 1.2f);
    }
}
