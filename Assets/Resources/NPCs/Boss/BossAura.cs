using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BossAura : MonoBehaviour
{
    public ParticleSystem MySystem;
    public SpriteRenderer MyShadow;
    public Vector2 Size = new(3, 1);
    public Vector2 ParticleScaler = new(0.1f, 1.0f);
    public void Start()
    {
        ForceUpdate();
    }
    public void ForceUpdate()
    {
        var main = MySystem.main;
        var shape = MySystem.shape;
        shape.scale = Size;
        main.startSizeX = ParticleScaler.x;
        main.startSizeY = ParticleScaler.y;
        MyShadow.transform.localScale = Size;
    }
}
