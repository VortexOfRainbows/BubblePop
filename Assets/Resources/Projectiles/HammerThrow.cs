using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public class HammerThrow : Projectile
{
    public Vector2 Destination = Vector2.zero;
    public float TravelTime = 8.75f;
    public float HeightMult = .3f;
    public int BounceNumber => (int)Data[4];
    public int Dir => (int)Utils.SignNoZero(transform.localScale.x);
    public override bool OnInsideTile() => false;
    public override bool OnTileCollide(Collider2D collision) => false;
    public override void Init()
    {
        //SpriteRendererGlow.color = new Color(245 / 255f, 191 / 255f, 7 / 255f);
        SpriteRenderer.sprite = Main.TextureAssets.EntHammer;
        SpriteRendererGlow.transform.localScale = Vector3.one;
        SpriteRendererGlow.color = Color.white;
        SpriteRendererGlow.material = Main.TextureAssets.AdditiveShader;
        SpriteRendererGlow.transform.localScale *= 0.8f;
        Friendly = Hostile = false;
        startPos = transform.position;
        timer = 0;
        transform.localScale = new Vector3(1.45f * Data[3], 1.45f, 1f); //This is the size of the ent multiplier rn?
        transform.SetLocalEulerZ(Data[2]);
        Destination = new(Data1, Data2);
        HeightMult = .4f + BounceNumber * 0.1f;
        TravelTime = 8f;
        AI();
    }
    public override void AI()
    {
        transform.SetLocalEulerZ(transform.localEulerAngles.z - 4 * Dir);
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
        int count = 3 + BounceNumber;
        if(BounceNumber > 0)
        {
            Vector2 velocity = RB.velocity;
            if (EnemyOwner != null && EnemyOwner.Target != null)
            {
                Player Target = EnemyOwner.Target;
                Vector2 toTarget = (Vector2)(Target.transform.position - transform.position);
                velocity = Vector2.Lerp(velocity, toTarget, 0.5f).normalized * velocity.magnitude;
            }
            Vector2 targetPos = (Vector2)transform.position + velocity;
            NewProjectile<HammerThrow>(transform.position, velocity, 1, EnemyOwner, targetPos.x, targetPos.y, transform.localEulerAngles.z, Dir, BounceNumber - 1);

            AudioManager.PlaySound(SoundID.BathBombBurst, transform.position, 0.5f, 0.9f - BounceNumber * 0.1f);
            for (int i = 0; i < 20; ++i)
            {
                Vector2 circular = new Vector2(1, 0).RotatedBy(Utils.RandFloat(Mathf.PI * 2));
                ParticleManager.NewParticle(transform.position, Utils.RandFloat(0.4f, 0.5f), circular * Utils.RandFloat(5, 6) + Vector2.up, 1, Utils.RandFloat(.4f, .5f), ParticleManager.ID.Trail, Color.red.WithAlpha(0.5f));
            }
        }
        else
        {
            AudioManager.PlaySound(SoundID.WoodBreak, transform.position, 0.5f, 1.6f);
            for (int i = 0; i < 24; ++i)
                ParticleManager.NewParticle((Vector2)transform.position + Utils.RandCircle(0.5f), Utils.RandFloat(0.5f, 0.7f), Vector2.up * 5, 4, Utils.RandFloat(.6f, .8f), ParticleManager.ID.Square, new Color(.56f, .36f, .25f));
        }
        for (int i = 0; i < count; ++i)
        {
            NewProjectile<Bullet>(transform.position, RB.velocity.RotatedBy((float)i / count * Utils.TwoPI) + Utils.RandCircle(), 1, null);
        }
    }
}
