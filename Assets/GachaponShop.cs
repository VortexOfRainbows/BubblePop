using System.Collections.Generic;
using UnityEngine;
using System.Collections;

public class GachaponShop : GemUtility
{
    public const int DefaultRestockCount = 2;
    public RestockMachine RestockMachine;
    public static int SetDefaultGemRestockCost() => 5;
    public static int GlobalRestockCost { get; set; } = SetDefaultGemRestockCost();
    public int RestockCost => GlobalRestockCost;
    public int RestockRemaining { get; set; } = DefaultRestockCount;
    public int PreviousStock { get; set; } = DefaultRestockCount;
    public static List<GachaponShop> AllShops { get; set; } = new();
    public GameObject[] Pedastal;
    public PowerUpObject[] Stock { get; private set; }
    public static int TotalPowersPurchased { get; set; } = 0;
    public static float PriceMultiplier { get; set; } = 1f;
    public bool BlackMarketShop = false;
    public float FillStockTimer = 0;
    public int NextToFillUp = -1;
    public byte ProgressionNumber { get; set; } = 0;
    public int NextFillUp = 0;
    public float FillUpTimer = 0;
    public bool InfiniteStock = false;
    IEnumerator Start()
    {
        yield return new WaitUntil(() => World.FinishedLoadingWorld); // Necessary as world now doesn't all load at once so it must wait for completion
        AllShops.Add(this);
        ProgressionNumber = World.SafeGetTileData(World.RealPosToTilePos(transform.position)).ProgressionNumber;
        RestockRemaining += Player.Instance.BonusStocks;
        RestockMachine.SetRestockAmountToShopStock(this);
        RestockMachine.UpdateUI(this);
        Player.ObjectsConsideredForUIInteraction.Add(RestockMachine.gameObject);
    }
    public void TryAddingRemainingRestocks(int gemCost = 0)
    {
        if (CoinManager.CurrentGems < gemCost)
            return;
        CoinManager.ModifyGems(-gemCost);
        float bonusChance = Player.Instance.BonusRestockChance;
        int extra = (int)bonusChance;
        //float roll = bonusChance - extra;
        //if (Utils.RandFloat() < roll)
        //    extra++;
        int restockAmt = 3 + extra;
        GlobalRestockCost += 1;
        NextFillUp = restockAmt;

        FillUpTimer = 1;
        if (GlobalRestockCost > 50)
            GlobalRestockCost = 50;
        int gemAnimation = Mathf.Min(50, gemCost);
        for(int i = 0; i < gemAnimation; ++i)
            AddGem(0.5f * (1 - i * FillUpTimer / gemAnimation));
    }
    public void FixedUpdate()
    {
        if (Main.FirstWaveStarted && ProgressionNumber <= Main.PylonProgressionNumber)
        {
            FillStockTimer += Time.fixedDeltaTime;
            if(Stock == null)
            {
                Stock = new PowerUpObject[Pedastal.Length];
                for (int i = 0; i < Pedastal.Length; ++i)
                    AddStock(i);
            }
            if(NextToFillUp == -1)
                CheckMissingStock();
            else
                TryRestocking();
        }
        if(RestockRemaining != PreviousStock)
        { 
            RestockMachine.SetRestockAmountToShopStock(this);
            PreviousStock = RestockRemaining;
        }
        FillUpTimer -= Time.fixedDeltaTime;
        if (NextFillUp > 0 && FillUpTimer <= 0)
        {
            RestockRemaining += NextFillUp;
            NextFillUp = 0;
            FillUpTimer = 0;
        }
        if(InfiniteStock)
        {
            RestockRemaining = 99999;
        }
    }
    public void Update()
    {
        if (RestockRemaining <= 0)
            RestockMachine.UpdateUI(this);
        AnimateGems(RestockMachine.transform.position);
    }
    public void Restock()
    {
        ++TotalPowersPurchased;
        AddStock(NextToFillUp);
        NextToFillUp = -1;
        --RestockRemaining;
        //if (RestockRemaining <= 0) //This is just for testing the restock machine
        //    RestockRemaining = 10;
    }
    public void TryRestocking()
    {
        if (RestockRemaining > 0 && FillStockTimer > 0.5f)
        {
            FillStockTimer = 0;
            Restock();
        }
    }
    public bool CheckMissingStock()
    {
        for(int i = 0; i < Pedastal.Length; ++i)
        {
            GameObject p = Pedastal[i];
            PowerUpObject s = Stock[i];
            if(s == null)
            {
                NextToFillUp = i;
                return true;
            }
        }
        return false;
    }
    public void AddStock(int i)
    {
        float mult = PriceMultiplier * (1.0f + 0.05f * TotalPowersPurchased - Player.Instance.ShopDiscount);
        float bmChance = BlackMarketShop ? 1 : .015f * Player.Instance.BlackmarketMult;
        Vector3 pillowPosition = Pedastal[i].transform.position + new Vector3(0, 1.2f);
        Vector3 spawnPosition = RestockMachine != null ? RestockMachine.transform.position + new Vector3(0, 0.05f) : pillowPosition;
        int p = PowerUp.RandomFromPool(0.05f, bmChance);
        int quantity = GetQuantityToSell(PowerUp.Get(p));
        PowerUpObject obj = PowerUp.Spawn(p, spawnPosition, quantity).GetComponent<PowerUpObject>();
        obj.Cost = Mathf.Max(0, (int)(obj.BaseCostAdjustedForQuantity() * mult));
        obj.FinalPosition = pillowPosition;
        obj.VelocityStyle = 1;
        obj.velocity = new Vector2(0, 8);
        if (RestockMachine != null)
        {
            if(spawnPosition.Distance(CameraManager.MainCamera.transform.position) < 32)
                AudioManager.PlaySound(SoundID.ChestDrop, spawnPosition, 1, 1);
            float r = Utils.rand.NextFloat(Mathf.PI * 2);
            for (int a = 0; a < 30; ++a)
            {
                Vector2 circular = new Vector2(1, 0).RotatedBy(Mathf.PI * a / 15f + r);
                ParticleManager.NewParticle(spawnPosition, Utils.RandFloat(2, 3), circular * Utils.RandFloat(2.5f, 4), 0.2f, Utils.RandFloat(0.7f, 1.5f), ParticleManager.ID.Pixel,
                    obj.glow.color * 0.7f);
            }
        }
        Stock[i] = obj;
    }
    public int GetQuantityToSell(PowerUp p)
    {
        int maximumIWantToSell = WaveDirector.WaveNum / 4 + 3 - p.Rarity;
        if (p is Choice)
            maximumIWantToSell -= 2;
        if (maximumIWantToSell > 1 && !p.IsBlackMarket())
        {
            float chanceToSellBonus = 1 - p.Rarity / 5f; //1 = 0.8, 2 = 0.6, 3 = 0.4, 4 = 0.2, 5 = 0.0
            chanceToSellBonus += Mathf.Clamp( (WaveDirector.WaveNum - 4) * 0.005f, 0, 0.16f);
            if(chanceToSellBonus > Utils.RandFloat())
            {
                return Mathf.Max(Utils.RandInt(1, maximumIWantToSell + 1), Utils.RandInt(1, maximumIWantToSell + 1));
            }
        }
        return 1;
    }
}
