using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

/// <summary>
/// When activated on a body part, converts it into temporary gore that falls to the ground
/// </summary>
public class Gore : MonoBehaviour
{
    public const float Gravity = 0.07f;
    public SpriteRenderer[] renderers;
    //For now we are assuming gore alpha is always 1, as the gore for the knights is untinted, though in the future a system for color persistence may need to be implemented
    //public List<float> originalAlpha = new List<float>();
    public Vector3 Velocity;
    public float ZVelocity;
    public float Z = 0;
    public float AliveTimer = 0;
    public float AlphaCurve = 1;
    public float DespawnTime = 5.0f;
    public bool CanBounce = true;
    public static Gore TransformIntoGore(GameObject obj, Transform shadow, Vector2 releaseVelocity)
    {
        float distanceFromShadow = obj.transform.position.y - shadow.position.y;
        if (distanceFromShadow < 0)
            distanceFromShadow = 0;
        return TransformIntoGore(obj, releaseVelocity, distanceFromShadow + 0.1f);
    }
    public static Gore TransformIntoGore(GameObject obj, Vector2 releaseVelocity, float HeightFromGround)
    {
        obj.transform.parent = Main.GenericSuperParent;
        Gore g = obj.AddComponent<Gore>();

        SortingGroup layer = obj.GetComponent<SortingGroup>();
        layer = layer == null ? obj.AddComponent<SortingGroup>() : layer;
        layer.sortingOrder = LayerHelper.EnemyGore;

        g.Z = HeightFromGround;
        g.Velocity = releaseVelocity;
        g.ZVelocity = 2.0f * Utils.RandFloat(0.9f, 1.1f); //arbitrary number for now
        g.DespawnTime = 5.0f * Utils.RandFloat(0.9f, 1.1f); //arbitrary number for now

        g.renderers = obj.GetComponentsInChildren<SpriteRenderer>();
        return g;
    }
    public void FixedUpdate()
    {
        if (CanBounce)
        {
            ref World.TileData data = ref World.SafeGetTileData(World.RealPosToTilePos(transform.position));
            if (data.IsLiquid || data.IsSolid)
            {
                Velocity *= -0.5f;
                CanBounce = false;
            }
        }
        AliveTimer += Time.fixedDeltaTime;
        if (Z <= 0)
        {
            Z = 0;
            ZVelocity = 0;
            Velocity *= 0.9575f;
        }
        else
        {
            ZVelocity -= Gravity;
            Z += ZVelocity * Time.fixedDeltaTime;
            Velocity *= 0.994f;
        }
        Vector3 positionAugment = Velocity;
        positionAugment.y += ZVelocity;
        transform.position += positionAugment * Time.fixedDeltaTime;
        float dir = Utils.SignNoZero(Velocity.x * transform.localScale.x);
        float magnitudeSqrt = Mathf.Sqrt(Mathf.Abs(Velocity.x));
        transform.SetLocalEulerZ(transform.localEulerAngles.z + magnitudeSqrt * 2.4f * dir);
        if(AliveTimer > DespawnTime)
        {
            Kill();
        }
        else
        {
            float percentExpired = AliveTimer / DespawnTime;
            AlphaCurve = 1 - percentExpired * percentExpired;
        }
        foreach (var renderer in renderers)
        {
            renderer.color = renderer.color.WithAlpha(AlphaCurve);
        }
    }
    public void Update() => CreateShadow();
    public void CreateShadow()
    {
        float percent = Mathf.Clamp01(AliveTimer) * AlphaCurve;
        Vector3 drawPos = new(transform.position.x, transform.position.y - Z, 0);
        drawPos.y -= 0.5f;
        SpriteBatch.Draw(Main.TextureAssets.Shadow, drawPos, new Vector2(1.0f, 0.5f), 0, new Color(0, 0, 0, 0.5f * percent), LayerHelper.ShadowSortingOrder, Main.TextureAssets.AlphaShader);
    }
    public void Kill()
    {
        Destroy(gameObject);
    }
}
