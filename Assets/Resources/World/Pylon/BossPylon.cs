using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BossPylon : WavePylon
{
    public enum BossSpawnType
    {
        RandomMeadows = 0,
        Knights = 1,
    }
    public BossSpawnType BossType = BossSpawnType.RandomMeadows;
    public bool HasSpawnedBoss { get; set; } = false;
    public new void FixedUpdate()
    {
        base.FixedUpdate();
        if(!HasSpawnedBoss && (Main.CurrentPylon == this || Main.NextPylon == this))
        {
            InitBoss();
            HasSpawnedBoss = true;
        }
    }
    public void InitBoss()
    {
        if(BossType == BossSpawnType.RandomMeadows) 
            BossType = BossSpawnType.Knights;

        if(BossType == BossSpawnType.Knights)
        {
            Vector2 pos = transform.position;
            float rad = 120 * Mathf.Rad2Deg;
            Vector2 circularOffset = new Vector2(0, 6).RotatedBy(rad + Utils.RandFloat(Mathf.PI));
            Enemy.Spawn(EnemyID.BirdKnightBoss, pos + circularOffset, true);
            circularOffset = circularOffset.RotatedBy(rad);
            Enemy.Spawn(EnemyID.EntKnightBoss, pos + circularOffset, true);
            circularOffset = circularOffset.RotatedBy(rad);
            Enemy.Spawn(EnemyID.HumanKnightBoss, pos + circularOffset, true);
        }
    }
    public override void AddQuests()
    {
        WaveMeter.Instance.AddQuest(new Quest.QuestData(
            "Defeat the Boss", $"Remaining: {WaveDirector.BossEnemiesActive}", Quest.QuestType.DefeatTheBoss, new Quest.QuestData(
                "Stabilize the Pylon,", "Distance: 0", Quest.QuestType.StabilizePylon, new Quest.QuestData(
                        "Travel to the next Destination,", "Distance: 0", Quest.QuestType.Escape))));
    }
    public new void Enable()
    {
        base.Enable(); //Set WaveActive = true;
    }
    public override void OnActivation()
    {
        WaveDirector.StartBossWave();
    }
}
