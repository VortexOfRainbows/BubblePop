using UnityEngine;

public class HubCharacters : MonoBehaviour
{
    public Transform GachaponParent;
    public Transform FizzyParent;
    public Transform OilKingParent;
    public Transform ThoughtBubbleParent;
    public Transform BubblemancerParent;
    public void Start() => CheckUnlockVisibility();
    public void CheckUnlockVisibility()
    {
        GachaponParent.gameObject.SetActive(UnlockCondition.Get<GachaponUnlock>().IsComplete);
        FizzyParent.gameObject.SetActive(UnlockCondition.Get<FizzyUnlock>().IsComplete);
        OilKingParent.gameObject.SetActive(UnlockCondition.Get<KingOilUnlock>().IsComplete);
        BubblemancerParent.gameObject.SetActive(false); //Since default character is bubblemancer, he probably shouldn't appear as an NPC in the hub.
        ThoughtBubbleParent.gameObject.SetActive(true); //Probably always active, as the main secondary story character is Thought Bubble
    }
}
