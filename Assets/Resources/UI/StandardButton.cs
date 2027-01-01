using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class StandardButton : Button
{
    public enum ButtonAnimationType
    {
        None = 0,
        ScaleUp = 1,
    }
    public enum ButtonColorType
    {
        WhiteToYellow = 0,
        CyanToYellow = 1,
        DarkYellowToYellow = 2,
        CornflowerToYellow = 3,
        RedToYellow = 4,
        DarkCornflowerToYellow = 5,
    }
    public enum ButtonDestinationType
    {
        None = 0,
        Play = 1,
        LocalMultiplayer = 2,
        Resume = 3,
        ReturnToMenu = 4,
        Restart = 5,
        ReturnToFarm = 6,
        Settings = 7,
        Quit = 8,
        DebugMenu = 9,
        CloseTutorial = 10,
        OpenCompendium = 11,
        ChangeAscensionLevel = 12,
        DynamicReturnToHub = 13,

        CrucibleQuantityUp = 20,
        CrucibleQuantityDown = 21,
        OpenCloseShardMenu = 22, 
        OpenCloseCrucibleMenu = 23,
        OpenCloseChoiceMenu = 24,

        CompendiumAuto = 30,
        CompendiumUndo = 31,
        CompendiumClear = 32,
        CompendiumExport = 33,

        AudioSettings = 50,
        GameplaySettings = 51,
        GraphicsSettings = 52,
        UIUndoButton = 100,
    }
    public static void ReturnToHub()
    {
        if (World.Hub())
            Main.CanvasManager.MainMenu();
        else
            Main.CanvasManager.PlayHub();
    }
    public static Dictionary<ButtonDestinationType, UnityEngine.Events.UnityAction> ButtonActions;
    public static Dictionary<ButtonDestinationType, UnityEngine.Events.UnityAction> InitDict()
    {
        Dictionary<ButtonDestinationType, UnityEngine.Events.UnityAction> ButtonToActionDict = new();
        ButtonToActionDict[ButtonDestinationType.None] = DoNothing;
        ButtonToActionDict[ButtonDestinationType.Play] = Main.CanvasManager.PlayHub;
        ButtonToActionDict[ButtonDestinationType.LocalMultiplayer] = Main.CanvasManager.PlayMult;
        ButtonToActionDict[ButtonDestinationType.Resume] = Main.CanvasManager.Resume;
        ButtonToActionDict[ButtonDestinationType.ReturnToMenu] = Main.CanvasManager.MainMenu;
        ButtonToActionDict[ButtonDestinationType.Restart] = Main.CanvasManager.Restart;
        ButtonToActionDict[ButtonDestinationType.ReturnToFarm] = Main.CanvasManager.PlayHub;
        ButtonToActionDict[ButtonDestinationType.Settings] = Main.CanvasManager.ToggleSettings;
        ButtonToActionDict[ButtonDestinationType.Quit] = Main.CanvasManager.QuitGame;
        ButtonToActionDict[ButtonDestinationType.DebugMenu] = Main.CanvasManager.ToggleDebugMenu;
        ButtonToActionDict[ButtonDestinationType.CloseTutorial] = Main.CanvasManager.CloseMultiplayerMenu;
        ButtonToActionDict[ButtonDestinationType.OpenCompendium] = Compendium.StaticToggleActive;
        ButtonToActionDict[ButtonDestinationType.ChangeAscensionLevel] = IncrementAscensionLevel;
        ButtonToActionDict[ButtonDestinationType.DynamicReturnToHub] = ReturnToHub;


        ButtonToActionDict[ButtonDestinationType.CrucibleQuantityUp] = PowerUpCheatUI.UpQuantity;
        ButtonToActionDict[ButtonDestinationType.CrucibleQuantityDown] = PowerUpCheatUI.DownQuantity;
        ButtonToActionDict[ButtonDestinationType.OpenCloseShardMenu] = () => PowerUpCheatUI.ShardInstance.ToggleHide();
        ButtonToActionDict[ButtonDestinationType.OpenCloseCrucibleMenu] = () => PowerUpCheatUI.CrucibleInstance.ToggleHide();
        ButtonToActionDict[ButtonDestinationType.OpenCloseChoiceMenu] = () => ChoicePowerMenu.Instance.ToggleHide();

        ButtonToActionDict[ButtonDestinationType.CompendiumAuto] = () => Compendium.Instance.ToggleAuto();
        ButtonToActionDict[ButtonDestinationType.CompendiumUndo] = () => Compendium.Instance.CancelTierListChanges();
        ButtonToActionDict[ButtonDestinationType.CompendiumClear] = () => Compendium.Instance.ClearTierList();
        ButtonToActionDict[ButtonDestinationType.CompendiumExport] = Compendium.ExportTierList;

        ButtonToActionDict[ButtonDestinationType.AudioSettings] = SettingsMenu.SwapToAudio;
        ButtonToActionDict[ButtonDestinationType.GameplaySettings] = SettingsMenu.SwapToGameplay;
        ButtonToActionDict[ButtonDestinationType.GraphicsSettings] = SettingsMenu.SwapToGraphics;
        ButtonToActionDict[ButtonDestinationType.UIUndoButton] = Main.GoBackInUIHierarchy;
        return ButtonToActionDict;
    }
    public static void IncrementAscensionLevel() 
    {
        Player.ModifyAscensionLevel(1); 
        AudioManager.PlaySound(SoundID.GhostDeath, CameraManager.MainCamera.transform.position, 0.7f, 1.2f - Player.AscensionLevel * 0.2f, 0);
    }
    public static void DoNothing()
    {

    }
    public static void RegisterButtonBehavior(StandardButton button)
    {
        ButtonActions ??= InitDict();
        if(button.SoundOnClick)
            button.onClick.AddListener(() => AudioManager.PlaySound(SoundID.BubblePop, CameraManager.MainCamera.transform.position, 1, 1.1f, 1));
        button.onClick.AddListener(ButtonActions[button.DestinationType]);
    }
    public ButtonAnimationType AnimationType = ButtonAnimationType.None;
    public ButtonColorType ColorType = ButtonColorType.WhiteToYellow;
    public ButtonDestinationType DestinationType = ButtonDestinationType.None;
    public bool SoundOnHover = true;
    public bool SoundOnClick = false;
    public new void Awake()
    {
        base.Awake();
        SetDefaults();
    }
    public void SetDefaults()
    {
        base.transition = Transition.ColorTint;

        //Navigation OFF for now, though this may change to support controller navigation in the future
        Navigation nav = base.navigation;
        nav.mode = Navigation.Mode.None;
        base.navigation = nav;

        var colors = this.colors;
        colors.colorMultiplier = 1.0f;
        colors.fadeDuration = 0.1f;
        if (ColorType == ButtonColorType.WhiteToYellow)
        {
            colors.normalColor = ColorHelper.UI.White;
            colors.highlightedColor = ColorHelper.New255(0xFD, 0xFF, 0x4A);
            colors.pressedColor = ColorHelper.New255(0xD9, 0xC3, 0x3C);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = ColorHelper.UI.DarkGreyColor;
        }
        else if(ColorType == ButtonColorType.CyanToYellow)
        {
            colors.normalColor = ColorHelper.Cyan;
            colors.highlightedColor = ColorHelper.New255(0xFD, 0xFF, 0x4A);
            colors.pressedColor = ColorHelper.New255(0xD9, 0xC3, 0x3C);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = colors.normalColor * 0.6f;
        }
        else if (ColorType == ButtonColorType.DarkYellowToYellow)
        {
            colors.normalColor = ColorHelper.New255(0xBF, 0xB8, 0x34);
            colors.highlightedColor = ColorHelper.New255(0xFD, 0xFF, 0x4A);
            colors.pressedColor = ColorHelper.New255(0xD9, 0xC3, 0x3C);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = colors.normalColor * 0.6f;
        }
        else if(ColorType == ButtonColorType.CornflowerToYellow)
        {
            colors.normalColor = ColorHelper.Cornflower;
            colors.highlightedColor = ColorHelper.New255(0xFD, 0xFF, 0x4A);
            colors.pressedColor = ColorHelper.New255(0xD9, 0xC3, 0x3C);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = colors.normalColor * 0.6f;
        }
        else if(ColorType == ButtonColorType.RedToYellow)
        {
            colors.normalColor = ColorHelper.RarityColors[5];
            colors.highlightedColor = ColorHelper.New255(0xFD, 0xFF, 0x4A);
            colors.pressedColor = ColorHelper.New255(0xD9, 0xC3, 0x3C);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = colors.normalColor * 0.6f;
        }
        else if(ColorType == ButtonColorType.DarkCornflowerToYellow)
        {
            colors.normalColor = ColorHelper.DarkCornflower;
            colors.highlightedColor = ColorHelper.New255(0xFD, 0xFF, 0x4A);
            colors.pressedColor = ColorHelper.New255(0xD9, 0xC3, 0x3C);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = colors.normalColor * 0.6f;
        }
        if (DestinationType == ButtonDestinationType.CompendiumExport) //Currently unimplemented
            interactable = true;
        base.colors = colors;

        RegisterButtonBehavior(this);
    }
    public override void OnPointerEnter(PointerEventData eventData)
    {
        base.OnPointerEnter(eventData);
        if(interactable && SoundOnHover)
        {
            if (AnimationType == ButtonAnimationType.ScaleUp)
            {
                AudioManager.PlaySound(SoundID.BubblePop, CameraManager.MainCamera.transform.position, 1, 1.1f, 1);
            }
        }
    }
    public static Button ArbitrarySceneResumeButton { get; private set; } = null;
    public void Update()
    {
        if(AnimationType == ButtonAnimationType.ScaleUp)
        {
            if (IsHighlighted())
            {
                transform.LerpLocalScale(Vector2.one * 1.1f, Utils.DeltaTimeLerpFactor(0.16f));
            }
            else
            {
                transform.LerpLocalScale(Vector2.one, Utils.DeltaTimeLerpFactor(0.12f));
            }
        }
        if(DestinationType == ButtonDestinationType.DebugMenu && Main.DebugCheats)
        {
            interactable = true;
            GetComponentInChildren<TextMeshProUGUI>().color = Color.white;
        }

        //ON GAME OVER
        if (Player.Instance != null && Player.Instance.IsDead)
        {
            if (DestinationType == ButtonDestinationType.Settings || DestinationType == ButtonDestinationType.Restart || DestinationType == ButtonDestinationType.OpenCompendium)
                gameObject.SetActive(false);
            else if (DestinationType == ButtonDestinationType.Resume)
                GetComponentInChildren<TextMeshProUGUI>().text = "Try Again";
        }
        if (DestinationType == ButtonDestinationType.DynamicReturnToHub)
            if (!World.Hub())
                GetComponentInChildren<TextMeshProUGUI>().text = "Exit to Hub";
    }
}

#if UNITY_EDITOR
[CustomEditor(typeof(StandardButton))]
[CanEditMultipleObjects]
public class StandardButtonEditor : UnityEditor.UI.ButtonEditor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        // Draw the original Button inspector (specifically onclick, which is the only non-standed field for now)
        EditorGUILayout.PropertyField(serializedObject.FindProperty("m_Interactable"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("m_TargetGraphic"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("m_OnClick"));

        //If other fields are needed look here: 
        //base.OnInspectorGUI();

        SerializedProperty prop = serializedObject.GetIterator();
        bool enterChildren = true;
        while (prop.NextVisible(enterChildren))
        {
            // Skip script reference and already drawn Button fields
            if (prop.name == "m_Script" || prop.name.StartsWith("m_") || prop.name == "size")
                continue;

            EditorGUILayout.PropertyField(prop, true);
            enterChildren = false;
        }
        serializedObject.ApplyModifiedProperties();
    }
}
#endif