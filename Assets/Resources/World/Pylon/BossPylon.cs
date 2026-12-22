using UnityEngine;
using static CameraManager;

public class BossPylon : WavePylon
{
    public enum BossSpawnType
    {
        RandomMeadows = 0,
        Knights = 1,
    }
    public BossSpawnType BossType = BossSpawnType.RandomMeadows;
    public bool HasSpawnedBoss { get; set; } = false;
    public bool CanAutomaticallyActivate = true;
    public float AutoActivateTimer { get; set; } = 0;
    public float TimeToAutoActivate { get; private set; } = 2.0f;
    public override float ActivationDist => base.ActivationDist * 2;
    public new void FixedUpdate()
    {
        base.FixedUpdate();
        if (Main.CurrentPylon == this || Main.NextPylon == this || Purified)
        {
            if (!HasSpawnedBoss)
            {
                InitBoss();
                HasSpawnedBoss = true;
            }
            bool cameraShouldFollowMe = !WaveDirector.BossWaveActive || !WaveDirector.BossesFinishedSpawnAnimations;
            if (Purified)
            {
                if(AutoActivateTimer > TimeToAutoActivate)
                    AutoActivateTimer = TimeToAutoActivate;
                AutoActivateTimer -= Time.fixedDeltaTime;
            }
            if ((PlayersNearby || ((HasBeenActivated || AutoActivateTimer > 0) && !Complete)) && cameraShouldFollowMe && (!Purified || AutoActivateTimer > 0))
            {
                if(CameraFollowData != null)
                    CameraManager.EnqueueCameraFollower(CameraFollowData);
                if(!Purified)
                    AutoActivateTimer += Time.fixedDeltaTime;
                if(AutoActivateTimer >= TimeToAutoActivate && !HasBeenActivated)
                    Activate();
            }
        }
    }
    public CameraFollowData CameraFollowData { get; private set; }
    public void InitBoss()
    {
        if(BossType == BossSpawnType.RandomMeadows) 
            BossType = BossSpawnType.Knights;

        if (BossType == BossSpawnType.Knights)
        {
            Vector2 pos = transform.position;
            pos.y += 2;
            float rad = 120 * Mathf.Deg2Rad;
            Vector2 circularOffset = new Vector2(0, -7.5f).RotatedBy(-rad);
            int order = Utils.RandInt(2);
            int[] spawnDelay = { 0, 2, 1 };
            GameObject[] Bosses;
            if (order == 0)
                Bosses = new GameObject[3] { EnemyID.BirdKnightBoss, EnemyID.HumanKnightBoss, EnemyID.EntKnightBoss };
            else
                Bosses = new GameObject[3] { EnemyID.EntKnightBoss, EnemyID.HumanKnightBoss, EnemyID.BirdKnightBoss };
            KnightBoss[] spawnedBosses = new KnightBoss[3];
            for (int i = 0; i < Bosses.Length; i++)
            {
                KnightBoss boss = Enemy.Spawn(Bosses[i], pos + circularOffset, true) as KnightBoss;
                int j = spawnDelay[i];
                boss.AssemblyTimer = -0.4f + -0.4f * j;
                boss.WaitingTime = 1.2f + -0.3f * j;
                circularOffset = circularOffset.RotatedBy(rad);
                spawnedBosses[i] = boss;
            }
            spawnedBosses[0].Partner1 = spawnedBosses[1];
            spawnedBosses[0].Partner2 = spawnedBosses[2];
            spawnedBosses[1].Partner1 = spawnedBosses[0];
            spawnedBosses[1].Partner2 = spawnedBosses[2];
            spawnedBosses[2].Partner1 = spawnedBosses[0];
            spawnedBosses[2].Partner2 = spawnedBosses[1];
        }
        CameraFollowData = new CameraFollowData(transform.position, 20, 0.04f, 0.04f, 1);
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
        WaveDirector.StartBossWave(this);
        if (!HasBeenActivated)
            AddQuests();
    }
}
