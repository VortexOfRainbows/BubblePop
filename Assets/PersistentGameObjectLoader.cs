using UnityEngine;

public class PersistentGameObjectLoader : MonoBehaviour
{
    public static GameObject CompendiumPrefab => Resources.Load<GameObject>("UI/Compendium/CompendiumCanvas");
    public static GameObject SettingsPrefab => Resources.Load<GameObject>("UI/Settings/Settings");
    public static GameObject LoadingScreenPrefab => Resources.Load<GameObject>("UI/Loading/LoadingCanvas");
    //public static GameObject CursorFollowerPrefab => Resources.Load<GameObject>("UI/Cursor/CursorCanvas");
    public static PersistentGameObjectLoader Instance { get; private set; }
    private GameObject CompendiumCanvas;
    private GameObject SettingsCanvas;
    private GameObject LoadingScreen;
    private void Start()
    {
        if(Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadPersistentObjects();
        }
        else
        {
            Destroy(gameObject);
        }
    }
    public void LoadPersistentObjects()
    {
        LoadCompendium();
        LoadSettings();
        PrepareLoadScreen();
    }
    private void LoadCompendium()
    {
        CompendiumCanvas = Instantiate(CompendiumPrefab, transform);
        Compendium c = CompendiumCanvas.transform.GetChild(0).GetComponent<Compendium>();
        Compendium.ScreenResolution = new Vector2(c.MyCanvasRectTransform.rect.width, c.MyCanvasRectTransform.rect.height); //1920, 1080 in most cases
        Compendium.HalfResolution = Compendium.ScreenResolution / 2f;
        c.MoveCompendiumUpdate(1.0f);
    }
    private void LoadSettings()
    {
        SettingsCanvas = Instantiate(SettingsPrefab, transform);
        Canvas c = SettingsCanvas.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        //c.worldCamera = CameraManager.UICamera;
        SettingsCanvas.GetComponent<SettingsMenu>().Init();
    }
    private void PrepareLoadScreen()
    {
        LoadingScreen = Instantiate(LoadingScreenPrefab, transform);
        WorldGenLoader.Instance = LoadingScreen.GetComponent<WorldGenLoader>();
    }
    public void Update()
    {
        bool isMainMenu = Main.SceneMainMenu;
        if (isMainMenu)
        {
            CompendiumCanvas.SetActive(true);
            return;
        }
        if (Main.CanvasManager.PauseUIActive())
        {
            CompendiumCanvas.SetActive(true);
            if (CharacterSelect.Instance != null)
                CharacterSelect.Instance.gameObject.SetActive(false);
        }
        else
        {
            CompendiumCanvas.SetActive(false);
            if (CharacterSelect.Instance != null)
                CharacterSelect.Instance.gameObject.SetActive(true);
            if(Compendium.CurrentlySelectedPage.TierListActive)
                Compendium.CurrentlySelectedPage.ToggleTierList(Compendium.Instance.TierListText);
            Compendium.Instance.MoveCompendiumUpdate(1.0f);
        }
    }
}
