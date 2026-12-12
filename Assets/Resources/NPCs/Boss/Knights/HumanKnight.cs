using UnityEngine;

public class HumanKnight : Enemy
{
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
    public override float MoveSpeed => 0.125f;
    public override float Inertia => 0.95f;
    public override void InitStatics(ref EnemyID.StaticEnemyData data)
    {
        data.BaseMaxLife = 100;
        data.BaseMaxCoin = 25;
        data.BaseMinCoin = 25;
        data.Cost = 10;
        data.WaveNumber = 10;
        data.Rarity = 6;
    }
    public SpecialTrail SwordTrail { get; set; }
    public Transform LeftLeg, RightLeg;
    public Transform Body;
    public Transform ShieldArm;
    public Transform SwordArm;
    public CircleCollider2D SwordCollider;
    public Transform SwordTip;
    public float AITimer = 0;
    public void UpdateDirection(float i)
    {
        i = i >= 0 ? 1 : -1;
        Visual.transform.localScale = new Vector3(i * 1.25f, 1.25f, 1);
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
    public void WindupAnimation(float p)
    {
        p = Mathf.Clamp01(p);
        SwordArm.transform.LerpLocalPosition(new Vector2(-0.6f, p * -0.05f) + Utils.RandCircleEdge(0.02f * p), p * p);
        SwordArm.transform.LerpLocalEulerZ(-10, p);
        ShieldArm.transform.LerpLocalPosition(new Vector2(p * -0.4f, -0.4f + Mathf.Sin(Mathf.PI * p) * 0.7f), p);

        Body.transform.LerpLocalPosition(new Vector2(-0.3f, -0.25f), p);
        Body.transform.LerpLocalEulerZ(-15f * p, p);
        LeftLeg.transform.LerpLocalPosition(new Vector2(-1.65f, -0.75f), p);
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
    public override void AI()
    {
        Vector2 toPlayer = Target.Position - (Vector2)transform.position;
        Vector2 moveDir = GetPathfindingToPlayerNorm();

        if(toPlayer.magnitude < 10 || AITimer > 0)
        {
            AITimer++;
            if(AITimer > 20)
            {
                float windUpPercent = (AITimer - 20) / 40f;
                float chargePercent = (AITimer - 60) / 50f;
                float swingPercent = (AITimer - 110) / 60f;
                SetAnimationDefaults(1);
                WindupAnimation(windUpPercent);
                ChargeAnimation(chargePercent);
                SwingAnimation(swingPercent);
                if (swingPercent > 0.0f && swingPercent < 1)
                {
                    RB.velocity += (MoveSpeed * Mathf.Sin(Mathf.PI * swingPercent) * 5f) * 1.5f * moveDir;
                    if (SwordTrail == null && swingPercent < 0.5f && swingPercent > 0.2f)
                    {
                        AudioManager.PlaySound(SoundID.Teleport, transform.position, 0.5f, .5f); //Placeholder for sword swing sound
                        SwordTrail = SpecialTrail.NewTrail(SwordTip, Color.red, .5f, .5f, 0.2f, true, orderInLayer: LayerHelper.Enemy - 1);
                    }
                    if(AITimer % 3 == 0 && swingPercent > 0.5f)
                    {
                        //AudioManager.PlaySound(SoundID.GolemShoot, SwordTip.transform.position, 1, 2);
                        float dir = Utils.SignNoZero(Visual.transform.localScale.x);
                        Vector2 away = new Vector2(-8 * dir, 0).RotatedBy(SwordArm.transform.localEulerAngles.z * Mathf.Deg2Rad * dir);
                        Projectile.NewProjectile<Bullet>(SwordTip.transform.position, away, 1, this, 1, 1, 0, 0, 1, 2.1f * dir);
                    }
                }
                else
                    RB.velocity *= Inertia * 0.9f;
                if(swingPercent < 0.2f)
                    UpdateDirection(RB.velocity.x);
                if (swingPercent > 1.1f)
                {
                    AITimer = -100;
                }
                if(swingPercent > .95f && SwordTrail != null)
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
        }
    }
    public override void OnKill()
    {
        DeathParticles(20, 0.5f, Color.white);
        AudioManager.PlaySound(SoundID.DuckDeath, transform.position, 0.25f, 1.2f);
    }
}
