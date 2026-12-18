using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BossPylon : WavePylon
{
    public override void AddQuests()
    {
        WaveMeter.Instance.AddQuest(new Quest.QuestData(
            "Defeat the Boss", $"Waves: 0/{WavesRequired}", Quest.QuestType.SurviveAgainstInvaders, new Quest.QuestData(
                "Stabilize the Pylon,", "Distance: 0", Quest.QuestType.StabilizePylon, new Quest.QuestData(
                    "Activate the next Pylon,", "Distance: 0", Quest.QuestType.ActivatePylon))));
    }
}
