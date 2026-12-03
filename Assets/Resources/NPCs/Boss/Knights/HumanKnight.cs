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
    public override void AI()
    {
        Vector2 toPlayer = Target.Position - (Vector2)transform.position;
        Vector2 moveDir = GetPathfindingToPlayerNorm();
        DefaultMovement(moveDir);
    }
    public override void OnKill()
    {
        DeathParticles(20, 0.5f, Color.white);
        AudioManager.PlaySound(SoundID.DuckDeath, transform.position, 0.25f, 1.2f);
    }
}
