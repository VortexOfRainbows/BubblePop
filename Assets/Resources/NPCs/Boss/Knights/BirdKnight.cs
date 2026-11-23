using UnityEngine;

public class BirdKnight : Chicken
{
    public override void ModifyInfectionShaderProperties(ref Color outlineColor, ref Color inlineColor, ref float inlineThreshold, ref float outlineSize, ref float additiveColorPower)
    {
        inlineThreshold = 0.1f;
    }
    public override float MoveSpeed => 0.1f;
    public override float Inertia => 0.96f;
    public override void InitStatics(ref EnemyID.StaticEnemyData data)
    {
        data.BaseMaxLife = 8;
        data.BaseMaxCoin = 3;
        data.Cost = 1;
        data.WaveNumber = 1;
    }
    public override void ModifyUIOffsets(ref Vector2 offset, ref float scale)
    {
        scale *= 1.1f;
    }
    public new void UpdateDirection(float i)
    {
        i = i >= 0 ? 1 : -1;
        Visual.transform.localScale = new Vector3(i * 1.0f, 1.0f, 1);
    }
}
