using TMPro;
using UnityEditor;
using UnityEngine;
public class Coin : MonoBehaviour
{
    public enum YieldType
    {
        Coin,
        Heart,
        Key,
        Token,
        Gem,
        Shard,
        Shield
    }
    public bool IsCoin => Type == YieldType.Coin;
    public bool IsHeart => Type == YieldType.Heart;
    public bool IsKey => Type == YieldType.Key;
    public bool IsToken => Type == YieldType.Token;
    public bool IsGem => Type == YieldType.Gem;
    public bool IsShard => Type == YieldType.Shard;
    public bool IsShield => Type == YieldType.Shield;
    public Rigidbody2D rb;
    public Collider2D c2D;
    public YieldType Type = 0;
    public int Value;
    public float AttractTimer = 0;
    public Color PopupColor;
    public float BeforeCollectableTimer = 0;
    public GameObject HeartVisual;
    public TextMeshPro Text;
    public bool ForceAllowPickupBeforeWaveStart = false;
    public bool CanCollect()
    {
        if (ForceAllowPickupBeforeWaveStart)
            return true;
        if (IsToken)
            return Player.Instance.MaxTokens > CoinManager.CurrentTokens;
        if (IsHeart)
            return Player.Instance.Life < Player.Instance.TotalMaxLife;
        if (IsShield)
            return Player.Instance.GetShield() < Player.Instance.TotalMaxShield;
        if (IsKey)
            return Main.AllowGameworldInteractions();
        return true;
    }
    public void TryCollecting()
    {
        float radius = (IsHeart || IsShield) ? 0.35f : 0.7025f;
        radius *= transform.localScale.x;
        radius += 0.75f;
        Player p = Player.FindClosest(transform.position, out _, out float dist);
        if (p != null)
        {
            if (dist < radius)
            {
                if (!CanCollect())
                    return;
                OnCollected();
                return;
            }
            else if (p.HasMagnetBook && p.Weapon is PhysicsBook pb)
            {
                radius *= p.ZapRadiusMult * 1.25f;
                foreach (GameObject magnet in pb.MagnetBalls)
                {
                    if (magnet == null)
                        continue;
                    dist = Vector2.SqrMagnitude(transform.position - magnet.transform.position);
                    if(dist < radius * radius)
                    {
                        if (!CanCollect())
                            return;
                        OnCollected();
                        return;
                    }
                }
            }
        }
    }
    private Player p { get; set; }
    private int getPlayerTimer = 0;
    private float timer;
    public void FixedUpdate()
    {
        if (!World.FinishedLoadingWorld) return; // Necessary as world now doesn't all load at once so it must wait for completion
        if (BeforeCollectableTimer <= 0 || IsHeart)
            TryCollecting();
        if(++getPlayerTimer % 10 == 0 || p == null)
            p = Player.FindClosest(transform.position, out _, out _);
        if (IsCoin || IsToken)
            rb.rotation += rb.velocity.magnitude * 0.5f * -Mathf.Sign(rb.velocity.x);
        else if(IsGem)
            HeartVisual.transform.localEulerAngles = new Vector3(HeartVisual.transform.localEulerAngles.x, HeartVisual.transform.localEulerAngles.y, rb.velocity.x - 70);
        else if(IsShard)
            HeartVisual.transform.localEulerAngles = new Vector3(HeartVisual.transform.localEulerAngles.x, HeartVisual.transform.localEulerAngles.y, rb.velocity.x);
        float attractDist = IsHeart || IsKey || IsShield ? 3.5f : 4 + p.Magnet * 3f;
        if (IsToken)
            attractDist *= 3;
        else
            attractDist *= 1.25f;
        if (!p.AwaitingWaveEnd)
        {
            if(IsCoin)
                attractDist *= 5;
            else if (IsGem)
                attractDist *= 3;
        }
        Vector2 toPlayer = p.transform.position - transform.position;
        float length = toPlayer.magnitude;
        bool beingAttracted = false;
        if (length < attractDist && (BeforeCollectableTimer <= 0 || IsHeart) && CanCollect())
        {
            float attractSpeed = 3 + p.Magnet + (++AttractTimer) / 30f;
            if (IsToken)
                attractSpeed *= 3;
            float percent = length / attractDist;
            rb.velocity = Vector2.Lerp(rb.velocity, toPlayer.normalized * attractSpeed, (1 - percent) * 0.2f);
            float speed = rb.velocity.magnitude;
            float maxSpeed = attractDist + attractSpeed;
            if (speed > maxSpeed)
                rb.velocity *= maxSpeed / speed; //Max out the velocity at the length to player, so it doesn't move to fast when it is close
            beingAttracted = true;
        }
        else
        {
            rb.velocity *= IsKey ? 0.9725f : ((IsHeart || IsShield) && Value > 0) ? 0.935f : 0.985f;
            AttractTimer = 0;
        }
        BeforeCollectableTimer -= Time.fixedDeltaTime;
        if(IsCoin)
        {
            transform.LerpLocalScale(Vector3.one * 0.75f, 0.1f);
        }
        else if(IsToken)
        {
            transform.LerpLocalScale(Vector3.one * 0.9f, 0.1f);
            timer++;
            float percent = timer / 400f;
            float deathPercent = 0.75f;
            if(percent > deathPercent)
            {
                percent = (percent - deathPercent) / (1 - deathPercent);
                percent *= percent;
                var renderer = GetComponent<SpriteRenderer>();
                renderer.color = renderer.color.WithAlpha(1 - percent);
                if (percent >= 1)
                {
                    Destroy(gameObject);
                    return;
                }
            }
        }
        else if (IsHeart || IsShield)
        {
            if (Utils.RandFloat(1) < 0.2f)
            {
                Vector2 circular = new Vector2(Utils.RandFloat(0.3f, 0.5f), 0).RotatedBy(Mathf.PI * Utils.RandFloat(2));
                circular.y -= 0.2f;
                ParticleManager.NewParticle((Vector2)transform.position + circular, Utils.RandFloat(0.2f, 0.25f), circular * Utils.RandFloat(1.5f, 2) + new Vector2(0, Utils.RandFloat(-1, 2)),
                    1.6f, Utils.RandFloat(0.3f, 0.4f), 0, PopupColor.WithAlpha(0.4f) * 1.2f);
            }
            transform.LerpLocalScale(Vector3.one * 1.6f, 0.07f);
            HeartVisual.transform.localPosition = new Vector3(0, 0.1f * Mathf.Sin(++timer * Mathf.PI / 225f) - 0.1f, HeartVisual.transform.localPosition.z);
            if(Value < 0 && rb.velocity.magnitude < 0.05f)
            {
                Value = -Value;
            }
        }
        else if(IsKey || IsGem || IsShard)
        {
            if(IsKey)
            {
                transform.LerpLocalScale(Vector3.one * 1.6f, 0.07f);
                for (int i = -1; i <= 1; i += 2)
                {
                    if (Utils.RandFloat(1) < 0.6f)
                    {
                        Vector2 circular = new Vector2(1.15f * i, 0).RotatedBy(Mathf.PI * Time.fixedTime);
                        circular.y *= 0.85f;
                        circular.y -= 0.025f;
                        ParticleManager.NewParticle((Vector2)transform.position + circular, Utils.RandFloat(0.2f, 0.25f), circular * Utils.RandFloat(0.1f, 0.2f) + new Vector2(0, Utils.RandFloat(0, 2)),
                            1.6f, Utils.RandFloat(0.3f, 0.4f), ParticleManager.ID.Circle, PopupColor.WithAlpha(0.2f) * 1.25f);
                    }
                }
            }
            else if(IsGem)
            {
                transform.LerpLocalScale(Vector3.one * 1f, 0.07f);
                if (Utils.RandFloat(1) < 0.1f)
                {
                    Vector2 circular = new Vector2(1, 0).RotatedBy(Utils.RandFloat(-Mathf.PI, Mathf.PI));
                    circular.x *= 0.75f;
                    circular = circular.RotatedBy(Mathf.Deg2Rad * (-40 + rb.rotation));
                    circular.y += 0.05f;
                    ParticleManager.NewParticle((Vector2)HeartVisual.transform.position + circular * 0.8f, Utils.RandFloat(1f, 2f), circular * Utils.RandFloat(0.1f, 1f),
                        0.2f, Utils.RandFloat(0.3f, 0.4f), ParticleManager.ID.Pixel, PopupColor.WithAlpha(0.2f) * 1.25f);
                }
            }
            else
            {
                transform.LerpLocalScale(Vector3.one * 1f, 0.07f);
                ++timer;
                if (Utils.RandFloat(1) < 0.5f)
                {
                    float r = Utils.RandFloat(-Mathf.PI, Mathf.PI);
                    Vector2 circular = new Vector2(1, 0).RotatedBy(r);
                    circular.x *= 0.65f;
                    ParticleManager.NewParticle((Vector2)HeartVisual.transform.position + circular * 0.8f, Utils.RandFloat(1.0f, 2.0f), circular * Utils.RandFloat(1.0f, 2f),
                        0.2f, Utils.RandFloat(0.3f, 0.4f), ParticleManager.ID.Pixel, 
                        Utils.PastelRainbow(timer * Mathf.Deg2Rad + r, 0.5f) * 0.9f);
                }
                HeartVisual.transform.localPosition = new Vector3(HeartVisual.transform.localPosition.x, HeartVisual.transform.localPosition.y, -1.535f);
            }
            HeartVisual.transform.localPosition = new Vector3(0, 0.1f * Mathf.Sin(++timer * Mathf.PI / 200f) + 0.1f, HeartVisual.transform.localPosition.z);
        }

        if (!beingAttracted && !World.WithinBorders(transform.position, false, true))
        {
            ++TimeStuckInTile;
            if (TimeStuckInTile > 500)
                Entity.PushIntoClosestPossibleTile(transform, rb, 20, false, pushWhenInWater: true);
        }
        else
            TimeStuckInTile = 0;

        c2D.enabled = !beingAttracted;
    }
    public float TimeStuckInTile = 0;
    public void OnCollected()
    {
        if(IsShard)
        {
            CoinManager.ModifyShards(Value);
            AudioManager.PlaySound(SoundID.ChestSpawn, transform.position, 1.5f, 0.45f);
            PopupText.NewPopupText(transform.position + (Vector3)Utils.RandCircle(0.5f) + Vector3.forward, Utils.RandCircle(2) + Vector2.up * 4, PopupColor, $"+{Value}", true, 1f);
        }
        else if (IsGem)
        {
            CoinManager.ModifyGems(Value);
            AudioManager.PlaySound(SoundID.CoinPickup, transform.position, 1.1f, 0.5f, 2);
            PopupText.NewPopupText(transform.position + (Vector3)Utils.RandCircle(0.5f) + Vector3.forward, Utils.RandCircle(2) + Vector2.up * 4, PopupColor, $"+{Value}", true, 1f);
        }
        else if(IsToken)
        {
            CoinManager.ModifyTokens(Value);
            AudioManager.PlaySound(SoundID.CoinPickup, transform.position, 1.1f, 0.5f, 1);
            PopupText.NewPopupText(transform.position + (Vector3)Utils.RandCircle(0.5f) + Vector3.forward, Utils.RandCircle(2) + Vector2.up * 4, PopupColor, $"Token", true, 0.8f, 90);
        }
        else if(IsKey)
        {
            CoinManager.ModifyKeys(Value);
            AudioManager.PlaySound(SoundID.CoinPickup, transform.position, 1.2f, 0.25f, 2);
            PopupText.NewPopupText(transform.position + (Vector3)Utils.RandCircle(0.5f) + Vector3.forward, Utils.RandCircle(2) + Vector2.up * 4, PopupColor, $"+{Value}");
        }
        else if (IsHeart)
        {
            if (Value < 0)
                Value = -Value;
            foreach(Player player in Player.AllPlayers)
                player.SetLife(player.Life + Value);
            AudioManager.PlaySound(SoundID.PickupPower, transform.position, 1.1f, 0.76f, 0);
            AudioManager.PlaySound(SoundID.CoinPickup, transform.position, 0.9f, 0.4f, 0);
            PopupText.NewPopupText(transform.position + (Vector3)Utils.RandCircle(0.5f) + Vector3.forward, Utils.RandCircle(2) + Vector2.up * 4, PopupColor, $"+{Value}");
        }
        else if(IsShield)
        {
            foreach (Player player in Player.AllPlayers)
                player.SetShield(player.GetShield() + Value);
            AudioManager.PlaySound(SoundID.PickupPower, transform.position, 1.1f, 0.6f, 0);
            AudioManager.PlaySound(SoundID.CoinPickup, transform.position, 0.9f, 0.25f, 0);
            PopupText.NewPopupText(transform.position + (Vector3)Utils.RandCircle(0.5f) + Vector3.forward, Utils.RandCircle(2) + Vector2.up * 4, PopupColor, $"+{Value}");
        }
        else
        {
            CoinManager.ModifyCoins(Value);
            PopupText.NewPopupText(transform.position + (Vector3)Utils.RandCircle(0.5f) + Vector3.forward, Utils.RandCircle(2) + Vector2.up * 4, PopupColor, $"${Value}");
            if (Value <= 1)
                AudioManager.PlaySound(SoundID.CoinPickup, transform.position, 1, 0.85f, 0);
            else if (Value <= 5)
                AudioManager.PlaySound(SoundID.CoinPickup, transform.position, 1, 0.85f, 1);
            else
                AudioManager.PlaySound(SoundID.CoinPickup, transform.position, 1, 0.85f, 2);
        }
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
}
