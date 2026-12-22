using System.Data.SqlTypes;
using UnityEngine;

public class WavePylon : PylonBase
{
    public GameObject Portal;
    public Sound sound;
    public bool SoundActive => sound != null;
    public bool WaveActive { get; private set; } = false;
    public int WavesRequired = 2;
    public byte ProgressionNumber { get; set; } = 0;
    public int WavesPassed { get; private set; } = 0;
    public bool EndlessPylon = false;
    public bool Complete { get; private set; } = false;
    public bool Purified { get; private set; } = false;
    public bool PlayersNearby { get; private set; } = false;
    public Player ClosestPlayer => Player.FindClosest(transform.position, out _, out _);
    public virtual float ActivationDist => Main.PylonActivationDist;
    public void FixedUpdate()
    {
        if (!World.FinishedLoadingWorld) return; // Necessary as world now doesn't all load at once so it must wait for completion
        PlayersNearby = true;
        foreach(Player p in Player.AllPlayers)
            if(p.Distance(gameObject) > ActivationDist)
                PlayersNearby = false;
        if (PlayersNearby)
            if (!SoundActive)
                sound = AudioManager.PlaySound(SoundID.PylonDrone, transform.position, 1f, 1, 0);
        if (!Complete)
        {
            if (PlayersNearby || WaveActive || (this is BossPylon bp && bp.AutoActivateTimer > 0))
                ActiveAnim();
            else
                DisableAnimation();
        }
        else
        {
            if (WaveDirector.SkullEnemiesActive <= 0 || CompleteAnimCounter > 0)
                CompletionAnimation();
            else
                ActiveAnim();
            if(CompleteAnimCounter >= 200 && Main.CurrentPylon == this)
            {
                Purified = true;
                int nextLevel = ProgressionNumber + 1;
                foreach (Roadblock rb in World.Roadblocks)
                    if ((rb.ProgressionLevel == nextLevel && !rb.IsEndRoadblock) || (rb.ProgressionLevel == ProgressionNumber && rb.IsEndRoadblock))
                        ParticleManager.SummonLightningPylon(Crystal.transform.position, rb.transform.position, CompletionColor(), Color.red);
                Main.FinishPylon();
            }
        }
        if(SoundActive)
            sound.PylonSoundUpdate(this);
    }
    public void Update()
    {
        bool awaitingPurification = Complete && !Purified;
        bool nextPylon = (this == Main.NextPylon && Main.CurrentPylon == null) || (Main.CurrentPylon == this && !WaveDirector.WaveActive && !Complete && WavesPassed == 0);
        if (awaitingPurification || nextPylon)
            CreatePointers();
    }
    public float animCounter = 0;
    public int CompleteAnimCounter = 0;
    public void ActiveAnim()
    {
        Main.SetClosestPylon(this);
        animCounter++;

        float sin = Mathf.Sin(animCounter * Mathf.Deg2Rad * 1.4f) * 0.3f;
        float lerp = 0.035f;
        Crystal.transform.localPosition = Crystal.transform.localPosition.Lerp(new Vector3(0, 3 + sin, 1), lerp);
        Crystal.transform.localScale = Crystal.transform.localScale.Lerp(Vector3.one * 0.8f, lerp);

        if (WaveActive && Main.CurrentPylon == this)
        {
            if (!Portal.activeSelf)
            {
                for (int i = -1; i <= 1; ++i)
                {
                    Vector2 offset = new Vector2(0, 1).RotatedBy(Mathf.Deg2Rad * 33 * i);
                    ParticleManager.SummonLightningPylon((Vector2)Portal.transform.position + offset * 24, (Vector2)Portal.transform.position + offset * 2, Color.red, Type: ParticleManager.ID.LineForeground,
                        2f, 0.5f);
                }
                Portal.SetActive(true);
                AudioManager.PlaySound(SoundID.PylonStart, transform.position, 2f, 1, 0);
            }
            else if(Utils.RandFloat(1) < 0.01f)
            {
                ParticleManager.SummonLightningPylon((Vector2)Portal.transform.position + new Vector2(0, Utils.RandFloat(3, 6.5f)).RotatedBy(Utils.RandFloat(-Mathf.PI, Mathf.PI)), Portal.transform.position, Color.red);
            }
            //float percent = WaveDirector.WaveProgressPercent >= 1 ? 0 : WaveDirector.WaveProgressPercent;
            //percent = (WavesPassed + percent) / Mathf.Max(1, WavesRequired);
            Color c = Color.red;// Color.Lerp(Color.red, CompletionColor(), percent * 0.75f);
            Crystal.color = Color.Lerp(Crystal.color, c, 0.1f).WithAlpha(Crystal.color.a);
            Glow.color = Color.Lerp(Glow.color, c * 0.55f, 0.1f);
            Glow.transform.localScale = Glow.transform.localScale.Lerp(Vector3.one * 20f, lerp);
            Crystal.material = Main.TextureAssets.SpriteGlowmask;
        }
    }
    public void DisableAnimation()
    {
        float lerp = 0.045f;
        Crystal.transform.localPosition = Crystal.transform.localPosition.Lerp(new Vector3(0, 1, 1), lerp);
        Crystal.transform.localScale = Crystal.transform.localScale.Lerp(Vector3.one * 0.6f, lerp);
    }
    public Color CompletionColor()
    {
        float sin = Mathf.Sin(animCounter * Mathf.Deg2Rad * 1.4f);
        return Color.Lerp(new Color(0.3f, 1f, 0.4f), new Color(0.4f, 1.0f, 0.3f), sin * 0.5f + 0.5f);//.WithAlpha(0.95f);
    }
    public void CompletionAnimation()
    {
        animCounter++;
        float sin = Mathf.Sin(animCounter * Mathf.Deg2Rad * 1.4f);
        float lerp = 0.02f;
        if(CompleteAnimCounter >= 1 || ClosestPlayer.Distance(gameObject) < ActivationDist)
        {
            if(CompleteAnimCounter == 0)
                AudioManager.PlaySound(SoundID.ChestSpawn, transform.position, 0.5f, 0.2f, 0);
            if(CompleteAnimCounter >= 186 && Portal != null)
                Portal.GetComponent<Wormhole>().Closing = true;
            CompleteAnimCounter++;
        }
        //if (Input.GetKey(KeyCode.G))
        //    CompleteAnimCounter = 0;

        Color c = CompletionColor();
        float percent = Mathf.Min(1, CompleteAnimCounter / 200f);
        float perSin = Mathf.Sin(percent * percent * Mathf.PI);
        if (perSin < 0)
            perSin = 0;
        sin *= 1 - perSin;
        if(percent > 0 && CompleteAnimCounter % 4 == 0 && percent < 1)
            CompletionCircle(percent);
        if (CompleteAnimCounter >= 200)
        {
            if (CompleteAnimCounter == 200)
            {
                AudioManager.PlaySound(SoundID.PylonStart, transform.position, 0.5f, 0.5f, 0);
                float amt = 100;
                for(int i = 0; i < amt; ++i)
                {
                    float p = i / amt * Mathf.PI * 2;
                    Vector2 circular = new Vector2(0, 1.5f + 0.5f * Mathf.Sin(p * 5)).RotatedBy(p - Mathf.PI / 10f);
                    ParticleManager.NewParticle((Vector2)Crystal.transform.position + circular, Utils.RandFloat(0.35f, 0.4f), circular * 6f + Vector2.down * 2.4f, 0.7f, Utils.RandFloat(1.2f, 1.3f), ParticleManager.ID.Trail, c);
                }
                Crystal.transform.localScale = Vector2.one * 0.9f;
            }
            else if(Utils.RandFloat() < 0.1f)
            {
                float p = Utils.RandFloat() * Mathf.PI * 2;
                Vector2 circular = new Vector2(0, 2f).RotatedBy(p - Mathf.PI / 10f);
                ParticleManager.NewParticle((Vector2)Crystal.transform.position + circular, Utils.RandFloat(2.0f, 3.0f), circular * Utils.RandFloat(), 0.7f, Utils.RandFloat(1.4f, 1.6f), ParticleManager.ID.Pixel, c);
            }
            Crystal.color = c.WithAlpha(Crystal.color.a);
            Glow.color = c * 0.5f;
            Crystal.transform.localScale = Crystal.transform.localScale.Lerp(Vector3.one * 0.8f, lerp);
        }
        else
        {
            percent *= 0.75f;
            Glow.color = Color.Lerp(Color.red * 0.55f, c * 0.5f, percent);
            Crystal.color = Color.Lerp(Color.red, c, percent).WithAlpha(Crystal.color.a);
            Crystal.transform.localScale = Crystal.transform.localScale.Lerp(Vector3.one * (0.8f - percent * 0.1f), lerp);
        }
        Crystal.transform.localPosition = Crystal.transform.localPosition.Lerp(new Vector3(0, 3 + sin * 0.3f + Mathf.Sqrt(perSin) * 1.5f * percent, 1), lerp);

    }
    public void CompletionCircle(float percent)
    {
        Color c = Color.Lerp(Color.red, CompletionColor(), percent * percent) * (0.25f + Mathf.Sqrt(percent));
        float iPer = 1 - percent;
        float prevPercent = percent - 0.02f;
        float prevIPer = 1 - prevPercent;
        float total = 6f;
        for(int i = 0; i < total; ++i)
        {
            float bonus = i * Mathf.PI * 2 / total;
            float r = percent * Mathf.PI * 2 + bonus;
            float r2 = prevPercent * Mathf.PI * 2 + bonus;
            Vector2 circular = new Vector2(6 * iPer + 1.5f, 0).RotatedBy(r);
            Vector2 prev = new Vector2(6 * prevIPer + 1.5f, 0).RotatedBy(r2);
            Vector2 toPrev = prev - circular;
            Vector2 pos = (Vector2)Crystal.transform.position + circular;
            float mag = toPrev.magnitude;
            r = -toPrev.ToRotation() * Mathf.Rad2Deg;
            ParticleManager.NewParticle(pos, new Vector2(mag, 0.2f + 0.2f * iPer), Vector2.zero, 0, 0.5f, ParticleManager.ID.Line, c, r);
            if(Utils.RandFloat() < 0.5f)
            {
                ParticleManager.NewParticle(pos, 2.0f + 2.5f * iPer, Vector2.zero, 6f, 0.5f, ParticleManager.ID.Pixel, c);
            }
        }
    }
    public virtual void AddQuests()
    {
        //Now boss fights do this behavior, so all normal pylons should use normal behavior
        //if (WavesRequired == 1) 
        //{
        //    WaveMeter.Instance.AddQuest(new Quest.QuestData(
        //        "Survive against the invaders", $"Waves: 0/{WavesRequired}", Quest.QuestType.SurviveAgainstInvaders, new Quest.QuestData(
        //            "Stabilize the Pylon,", "Distance: 0", Quest.QuestType.StabilizePylon, new Quest.QuestData(
        //                "Travel to the next Destination,", "Distance: 0", Quest.QuestType.Escape))));
        //}
        //else if (WavesPassed == 0)
        WaveMeter.Instance.AddQuest(new Quest.QuestData(
            "Survive against the invaders", $"Waves: 0/{WavesRequired}", Quest.QuestType.SurviveAgainstInvaders, new Quest.QuestData(
                "Stabilize the Pylon,", "Distance: 0", Quest.QuestType.StabilizePylon, new Quest.QuestData(
                    "Activate the next Pylon,", "Distance: 0", Quest.QuestType.ActivatePylon))));
    }
    public void IncrementWave()
    {
        WavesPassed++;
        if(!EndlessPylon)
        {
            if (WavesPassed >= WavesRequired)
                CompletePylon();
        }
        else
            WavesRequired++;
    }
    public void CompletePylon()
    {
        Complete = true;
    }
    public void Enable()
    {
        WaveActive = true;
    }
    public override void OnActivation()
    {
        WaveDirector.StartCardWave(this);
        if(!HasBeenActivated)
            AddQuests();
    }
}
