using UnityEngine;

public class CollisionTransfer : MonoBehaviour, IImpactedByProjIFrames
{
    public Enemy Target;
    public void ReceiveProjectileImpact(Projectile p)
    {
        Target.ReceiveProjectileImpact(p);
    }
}
