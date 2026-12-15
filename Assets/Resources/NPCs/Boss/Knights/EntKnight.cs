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
    public override float MoveSpeed => 0.5f;
    public override float Inertia => 0.9f;
    public float AITimer = 0;
    public float AITimer2 = 0;
    public int AIState = 0;
    public void DefaultMovement(Vector2 toTarget)
    {
        RB.velocity += toTarget * MoveSpeed;
        RB.velocity *= Inertia;
        if (Mathf.Abs(RB.velocity.x) > 0.1f)
            UpdateDirection(RB.velocity.x);
    }
    public override void AI()
    {
        Vector2 toPlayer = Target.Position - (Vector2)transform.position;
        float toPlayerMagnitude = toPlayer.magnitude;
        Vector2 moveDir = GetPathfindingToPlayerNorm();

        if (AIState == 0) //Sword Swing
        {
            if (toPlayerMagnitude < 10 || AITimer > 0)
            {
                AITimer++;
                if(AITimer > 50) //Hammer throw attack!
                {
                    float windUpPercent = (AITimer - 50) / 100f;
                    if (windUpPercent > 1f)
                    {
                        //throw hammer
                    }

                    if(windUpPercent < 0.9f)
                        UpdateDirection(toPlayer.x);
                    RB.velocity *= Inertia;
                }
                else
                {
                    DefaultMovement(moveDir);
                }
            }
            else
            {
                DefaultMovement(moveDir);
            }
        }

        float dir = Utils.SignNoZero(Visual.transform.localScale.x);
        float tilt = Mathf.Sqrt(Mathf.Abs(RB.velocity.x)) * dir * -1f;
        tilt += RB.velocity.y * 1.0f * dir;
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
