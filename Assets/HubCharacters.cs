using UnityEngine;

public class HubCharacters : MonoBehaviour
{
    public Transform GachaponParent;
    public Transform FizzyParent;
    public Transform OilKingParent;
    //public Transform ThoughtBubbleParent; //Probably always active.
    public void Start() => CheckUnlockVisibility();
    public void CheckUnlockVisibility()
    {
        GachaponParent.gameObject.SetActive(UnlockCondition.Get<GachaponUnlock>().IsComplete);
        FizzyParent.gameObject.SetActive(UnlockCondition.Get<FizzyUnlock>().IsComplete);
        OilKingParent.gameObject.SetActive(UnlockCondition.Get<KingOilUnlock>().IsComplete);
    }
}
