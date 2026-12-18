using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public abstract class KnightBoss : Enemy
{
    public Transform[] GorePieces;
    public KnightPiece[] KnightPieces;
    public float AssemblyTimer = -1;
    public Vector2 originalPosition = Vector2.zero;
    public override void OnSpawn()
    {
        base.OnSpawn();
        if(GorePieces != null)
        {
            KnightPieces = new KnightPiece[GorePieces.Length];
            for (int i = 0; i < GorePieces.Length; i++)
            {
                Transform piece = GorePieces[i];
                Vector2 toCenter = transform.position - piece.position;
                Vector2 groundPosition = new(piece.position.x, MyShadow.position.y);
                groundPosition += new Vector2(Utils.RandFloat(-2, 2), Utils.RandFloat(-0.05f, 0.05f));
                Vector2 releaseVelo = toCenter * 2.0f + Utils.RandCircle(1);
                releaseVelo.y = -Mathf.Abs(releaseVelo.y);
                KnightPieces[i] = new KnightPiece(piece.position, groundPosition, releaseVelo);
                piece.position = KnightPieces[i].FallenPosition;
            }
            originalPosition = transform.position;
        }
    }
    public void UpdateArmorPositions(float t)
    {
        Vector2 toOriginalPosition = (Vector2)transform.position - originalPosition;
        float finalAssemblyQuantity = t * t * t;
        finalAssemblyQuantity = Mathf.Clamp(finalAssemblyQuantity, 0, 0.5f);
        if (t > 0.7f)
        {
            float snapRemainder = (t - 0.7f) / 0.3f;
            finalAssemblyQuantity += snapRemainder * snapRemainder * 0.5f;
        }
        float sin = Mathf.Sin(t * t * Mathf.PI);
        for (int i = 0; i < GorePieces.Length; i++)
        {
            Transform piece = GorePieces[i];
            KnightPiece p = KnightPieces[i];

            Vector2 finalPosition = Vector2.Lerp(p.FallenPosition, p.OriginalPosition, finalAssemblyQuantity);
            finalPosition -= (Vector2)(sin * sin * p.ReassembleVelocityThing);
            finalPosition += Utils.RandCircle(sin * 0.05f);

            piece.position = finalPosition + toOriginalPosition;
        }
    }
    public sealed override void AI()
    {
        //if(AssemblyTimer >= 1)
        //{
        //    UpdateArmorPositions(1);
        //    AssemblyTimer = 0;
        //    //OnAI();
        //    //Animate();
        //}
        //else
        {
            if (Target.Distance(gameObject) < 10)
                AssemblyTimer += Time.fixedDeltaTime * 0.5f;
            else
                AssemblyTimer = 0;
            AssemblyTimer = Mathf.Clamp01(AssemblyTimer);
            UpdateArmorPositions(AssemblyTimer);
        }
    }
    public virtual void OnAI()
    {

    }
}
public class KnightPiece
{
    public Vector3 OriginalPosition;
    public Vector3 FallenPosition;
    public Vector3 ReassembleVelocityThing;
    public KnightPiece(Vector3 originalPosition, Vector3 fallenPosition, Vector3 reassembleVelocityThing)
    {
        OriginalPosition = originalPosition;
        FallenPosition = fallenPosition;
        ReassembleVelocityThing = reassembleVelocityThing;
    }
}

