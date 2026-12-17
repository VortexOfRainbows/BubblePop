using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public class HammerThrow : Projectile
{
    public Vector2 Destination = Vector2.zero;
    public float TravelTime = 8.75f;
    public float HeightMult = .3f;
    public override bool OnInsideTile() => false;
    public override bool OnTileCollide(Collider2D collision) => false;
    public override void Init()
    {
        //SpriteRendererGlow.color = new Color(245 / 255f, 191 / 255f, 7 / 255f);
        SpriteRenderer.sprite = Main.TextureAssets.EntHammer;
        SpriteRendererGlow.transform.localScale *= 1.1f;
        SpriteRendererGlow.color = new Color(1f, 0.1f, 0.1f);
        SpriteRendererGlow.material = Main.TextureAssets.AdditiveShader;
        SpriteRendererGlow.transform.localScale *= 0.8f;
        Friendly = Hostile = false;
        startPos = transform.position;
        timer = -1;
        transform.localScale *= 1.0f;
        Destination = new(Data1, Data2);
    }
    public override void AI()
    {
        if (Utils.RandFloat() < 0.5f)
            ParticleManager.NewParticle((Vector2)transform.position, 0.6f, RB.velocity * Utils.RandFloat(-0.1f, 0.5f) + Utils.RandCircle(), 1f, 0.5f, ParticleManager.ID.Snow, Color.white.WithAlpha(0.5f));
        else
            ParticleManager.NewParticle((Vector2)transform.position + 0.4f * transform.localScale.x * Utils.RandCircle(), 0.3f, RB.velocity * -0.5f + Utils.RandCircle() * 3, 1f, 0.3f, ParticleManager.ID.Snow, Color.white.WithAlpha(0.5f));

        transform.SetLocalEulerZ(transform.localEulerAngles.z + 0.5f * RB.velocity.x);
        if (timer > TravelTime)
            Kill();

        float dist = startPos.Distance(Destination);
        float timeNeeded = dist;
        float percent2 = timer / TravelTime;
        timer += 1.0f / timeNeeded;
        if (percent2 > 1)
        {
            Kill();
            return;
        }
        Vector2 pos = Vector2.Lerp(startPos, Destination, percent2);
        float arcY = Mathf.Sin(percent2 * Mathf.PI) * dist * HeightMult;
        pos.y += arcY;
        RB.MovePosition(pos);
        if (percent2 > 0.5f && arcY < 0.3f)
        {
            Hostile = true;
        }
    }
    public void Update()
    {
        DoShadow();
    }
    public void DoShadow()
    {
        float percent = timer / TravelTime;
        float sin = Mathf.Sin(percent * Mathf.PI);
        Vector3 drawPos = Vector2.Lerp(startPos, Destination, percent);
        drawPos.y -= 0.5f;
        bool solidTile = World.SolidTile(drawPos);
        drawPos.y += World.GetZOffset(drawPos);
        SpriteBatch.Draw(Main.TextureAssets.Shadow, drawPos, new Vector2(2.0f, 1.3f), 0,
            new Color(0, 0, 0, 0.5f * sin), solidTile ? LayerHelper.SolidTileSortingOrder + 1 : -40, Main.TextureAssets.AlphaShader);
    }
    public override void OnKill()
    {
        for (int i = 0; i < 15; i++)
        {
            Vector2 circular = new Vector2(Utils.RandFloat(3, 6), 0).RotatedBy(i / 15f * Utils.TwoPI);
            ParticleManager.NewParticle((Vector2)transform.position, Utils.RandFloat(0.5f, 0.6f), circular + Vector2.up * 0.2f + Utils.RandCircle(0.4f), 1f, Utils.RandFloat(0.5f, 1.0f), ParticleManager.ID.Snow, Color.white);
        }
        AudioManager.PlaySound(SoundID.BathBombBurst, transform.position, 0.5f, 0.9f);
        int count = 8;
        for (int i = 0; i < count; ++i)
        {
            NewProjectile<Bullet>(transform.position, new Vector2(0, Utils.RandFloat(5, 6)).RotatedBy((float)i / count * Utils.TwoPI) + Utils.RandCircle(), 1, null);
        }
    }
}
