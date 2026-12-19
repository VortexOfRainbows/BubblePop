using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class WaveMeter : MonoBehaviour
{
    public List<Quest> Quests { get; set; } = new();
    public static WaveMeter Instance;
    public float FillAmt { get; set; } = 1;
    public float StartTimer { get; set; } = 0;
    public float AnimationTimer { get; set; } = 0;
    public RectTransform NonMeterStats;
    public TextMeshProUGUI HighscoreWaveText;
    public RectTransform Meter;
    public TextMeshProUGUI WaveNumber;
    public Transform Mask, QuestAnchor;
    public GameObject BlueSkull;
    public TextMeshProUGUI BlueSkullNum;
    public GameObject SkullTick => Resources.Load<GameObject>("Director/SkullTick");
    public void Update()
    {
        Instance = this;
        AnimationTimer += Time.deltaTime;
        AnimationUpdate();
    }
    public void Start()
    {
        Instance = this;
        Meter.sizeDelta = new Vector2(20, Meter.sizeDelta.y);
        AnimationTimer = StartTimer = 0;
        transform.localPosition = new Vector2(transform.localPosition.x, 150);
    }
    public void AddQuest(Quest.QuestData data)
    {
        Quest q = Quest.SpawnBlurb(QuestAnchor, data);
        int i = Quests.Count;
        q.transform.localPosition = new Vector3(q.transform.localPosition.x, -80 * i - 170, q.transform.localPosition.z);
        Quests.Add(q);
    }
    public void UpdateMeterSize()
    {
        float iFill = 1 - FillAmt;
        float defaultSize = 400;
        Meter.sizeDelta = new Vector2(defaultSize * iFill + 20, Meter.sizeDelta.y);
    }
    public void AnimationUpdate()
    {
        //float defaultQuestHeight = -35;//35 is half the height of the wave meter base rect transform
        float targetPosition = -50 + Mathf.Sin(AnimationTimer * Mathf.Deg2Rad * 40) * 5;
        float defaultPosition = 125;
        float lerpFactor = Utils.DeltaTimeLerpFactor(0.02f);
        Utils.LerpSnap(transform, new Vector2(transform.localPosition.x, Main.FirstWaveStarted ? targetPosition : defaultPosition), lerpFactor, 0.1f);
        Utils.LerpSnap(NonMeterStats.transform, new Vector2(NonMeterStats.transform.localPosition.x, Main.FirstWaveStarted ? defaultPosition : targetPosition), lerpFactor, 0.1f);
        if ((Main.FirstWaveStarted && WaveDirector.WaveActive) || Main.DebugSettings.SkipWaves)
        {
            if (StartTimer > 0.5f)
            {
                if (WaveDirector.WaveNum >= 1)
                    WaveNumber.text = WaveDirector.WaveNum.ToString();
                FillAmt = Mathf.Lerp(FillAmt, WaveDirector.WaveProgressPercent, Utils.DeltaTimeLerpFactor(0.025f));
                UpdateMeterSize();
            }
            else if(!WaveDirector.BossWaveActive || WaveDirector.BossEnemiesActive > 0)
                StartTimer += Time.deltaTime;
            //QuestAnchor.LerpLocalPosition(new Vector2(QuestAnchor.transform.localPosition.x, defaultQuestHeight), lerpFactor); 
        }
        else
        {
            if(FillAmt < 1)
            {
                FillAmt = Mathf.Lerp(FillAmt, 1, Utils.DeltaTimeLerpFactor(0.025f));
                UpdateMeterSize();
            }
            if (WaveDirector.WaveNum > 1)
            {
                WaveNumber.text = WaveDirector.WaveNum.ToString();
            }
            else
            {
                WaveNumber.text = "1";
                HighscoreWaveText.text = $"Highscore: {WaveDirector.HighScoreWaveNum}";
            }
            StartTimer = 0;
            //QuestAnchor.LerpLocalPosition(new Vector2(QuestAnchor.transform.localPosition.x, defaultQuestHeight - 25), lerpFactor); //35 is half the height of the wave meter base rect transform
        }
        //if (Main.DebugCheats && Input.GetKeyDown(KeyCode.Q))
        //{
        //    AddQuest(new Quest.QuestData("Arbitrary Test Quest", "Incomplete", Quest.QuestType.Dummy, new Quest.QuestData("Arbitrary Sequel Quest", "Incomplete", Quest.QuestType.Dummy)));
        //}
        if(Player.AscensionLevel != 0)
        {
            BlueSkullNum.text = Player.AscensionLevel.ToString();
            BlueSkull.SetActive(true);
        }
        else
            BlueSkull.SetActive(false);
        UpdateSkullsRemaining();
        UpdateNextWaveButton();
        UpdateTicks();
        UpdateQuests();
    }
    public RectTransform NextWaveButton;
    public Image NextWaveBG, Pylon;
    public RectTransform SkullEnemyRemaining;
    public TextMeshProUGUI SkullEnemyRemainingText;
    public bool SkullEnemiesActive { get; set; } = false;
    public Vector2 BarLeftPosition()
    {
        return new Vector2(400 - Meter.sizeDelta.x, Meter.transform.localPosition.y + 250);
    }
    public void UpdateSkullsRemaining()
    {
        SkullEnemiesActive = WaveDirector.SkullEnemiesActive > 0;
        Utils.LerpSnap(SkullEnemyRemaining, new Vector2(BarLeftPosition().x, BarLeftPosition().y + (SkullEnemiesActive ? (Mathf.Sin(AnimationTimer * Mathf.Deg2Rad * 60) * 4 -200) : 0)), Utils.DeltaTimeLerpFactor(0.05f), 0.1f);
        SkullEnemyRemainingText.text = WaveDirector.SkullEnemiesActive.ToString();
    }
    public void UpdateNextWaveButton()
    {
        bool AwaitingNextCard = (!WaveDirector.WaveActive && WaveDirector.WaitingForCardDraw && WaveDirector.SkullEnemiesActive <= 0) || !Main.FirstWaveStarted;
        Utils.LerpSnap(NextWaveButton, new Vector2(BarLeftPosition().x, BarLeftPosition().y + (AwaitingNextCard ? -130 : 150)), Utils.DeltaTimeLerpFactor(0.05f), 0.1f);
        Color targetColor = !Main.PlayerNearPylon ? new Color(0.9f, 0.5f, 0.5f, 1f) : Color.white;
        WavePylon UIPylon = Main.CurrentPylon == null ? Main.NextPylon : Main.CurrentPylon;
        bool nearPylon = Main.PlayerNearPylon && Player.Instance.ThisIsPlayerClosestInteractable(Main.CurrentPylon.gameObject);
        if ((!nearPylon || !AwaitingNextCard) && UIPylon != null)
            UIPylon.DisableUI();
        if (nearPylon && UIPylon != null && AwaitingNextCard)
        {
            UIPylon.EnableUI();
            bool press = Control.Interact;
            if (Utils.IsMouseHoveringOverThis(true, NextWaveBG.rectTransform, 0, CardManager.Instance.MyCanvas))
            {
                if (Control.LeftMouseClick)
                    press = true;
                targetColor = Color.yellow;
            }
            if (press)
            {
                UIPylon.DisableUI();
                UIPylon.OnActivation();
            }
        }
        else if(Utils.IsMouseHoveringOverThis(true, NextWaveBG.rectTransform, 0, CardManager.Instance.MyCanvas))
        {
            if (Player.AllPlayers.Count > 1)
                PopUpTextUI.Enable("All players must be near a pylon to start!".WithColor(ColorHelper.RarityColorHex[5]), " ");
            else
                PopUpTextUI.Enable("Must be near a pylon to start!".WithColor(ColorHelper.RarityColorHex[5]), "");
        }
        if (!AwaitingNextCard || Main.PlayerNearPylon)
            Pylon.color = Color.Lerp(Pylon.color, Color.white, Utils.DeltaTimeLerpFactor(0.2f));
        else
            Pylon.color = Color.Lerp(Pylon.color, new Color(0.75f, 0.75f, 0.75f, 0.75f), Utils.DeltaTimeLerpFactor(0.2f));
        NextWaveBG.color = Color.Lerp(NextWaveBG.color, targetColor, Utils.DeltaTimeLerpFactor(0.2f));
    }

    public List<SkullTick> SkullTicks = new();
    public void SetTicks(int amt = 0)
    {
        foreach(SkullTick g in SkullTicks)
        {
            if (g != null)
                Destroy(g.gameObject);
        }
        SkullTicks.Clear();
        for (int i = 0; i < amt; ++i)
        {
            float interval = (i + 1f) / (amt + 1f);
            var tick = Instantiate(SkullTick, Mask).GetComponent<SkullTick>();
            tick.transform.localPosition = new Vector3(-400 * interval, 25);
            tick.MyPercent = interval;
            SkullTicks.Add(tick);
        }
    }
    public void UpdateTicks()
    {
        for(int i = 0; i < SkullTicks.Count; ++i)
        {
            SkullTick tick = SkullTicks[i];
            tick.UpdateSkull(1 - FillAmt);
        }
    }
    public void UpdateQuests()
    {
        float l = Utils.DeltaTimeLerpFactor(0.1f);
        List<Quest.QuestData> sequels = new();
        for (int i = 0; i < Quests.Count; ++i)
        {
            Quest q = Quests[i];
            q.DoUpdate();
            if (q.Dead)
            {
                Quests.RemoveAt(i--);
                if (q.Data.Sequel != null)
                    sequels.Add(q.Data.Sequel);
                Destroy(q.gameObject);
            }
            else
                q.transform.localPosition = new Vector3(q.transform.localPosition.x, Mathf.Lerp(q.transform.localPosition.y, - 80 * i - 170, l), q.transform.localPosition.z);
        }
        foreach(Quest.QuestData data in sequels)
        {
            AddQuest(data);
        }
    }
}
