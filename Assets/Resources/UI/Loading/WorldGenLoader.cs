using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections;

public class WorldGenLoader : MonoBehaviour
{
    public static WorldGenLoader Instance { get; private set; }
    public void LoadScene(int sceneID)
    {
        StartCoroutine(LoadSceneAsync(sceneID));
    }
    IEnumerator LoadSceneAsync(int sceneID)
    {
        AsyncOperation operation = SceneManager.LoadSceneAsync(sceneID);
        LoadingScreen.SetActive(true);
        while (!operation.isDone)
            yield return null;
    }

    [SerializeField] GameObject LoadingScreen;
    [SerializeField] Transform Spinner;
    [SerializeField] TextMeshProUGUI TextComponent;
    [SerializeField] float progressSpeed = 0.3f;
    public CanvasGroup MyCanvasGroup;
    public Transform JollyFella;
    public int totalSteps = 0;
    public int currentStep = 0;
    private float targetProgress = 0f;
    public float ProgressFollower { get; private set; }

    public void WorldLoader(int maxSteps)
    {
        currentStep = 0;
        totalSteps = maxSteps;
        LoadingScreen.SetActive(true);
    }
    public void Start()
    {
        Instance = this;
    }
    public void Update() // TODO: Check if step has changed so that it can surge past
    {
        Instance = this;
        if (!LoadingScreen.activeSelf) return;

        targetProgress = (float)currentStep / totalSteps;

        if (ProgressFollower < (float)(currentStep - 1) / totalSteps)
        {
            ProgressFollower = Mathf.MoveTowards(ProgressFollower, targetProgress, (progressSpeed * 1.5f) * Time.unscaledDeltaTime); // Gives 50% speed boost if bar is a step behind
        }
        else
        { 
            ProgressFollower = Mathf.MoveTowards(ProgressFollower, targetProgress, progressSpeed * Time.unscaledDeltaTime);
        }

        //BarImage.fillAmount = displayValue;
        TextComponent.text = (ProgressFollower * 100).ToString("F0") + "%";
        float rotationTotal = Utils.QuarterPI - Utils.TwoPI * ProgressFollower;
        Spinner.SetLocalEulerZ(rotationTotal * Mathf.Rad2Deg);
    }

    public async Task LoadFinished()
    {
        while (!Mathf.Approximately(ProgressFollower, 1f))
        {
            await Task.Delay(100); // Keeps stalling to let the bar finish
        }
        await Task.Delay(500); // Lets the bar sit at full for a second
        LoadingScreen.SetActive(false);
    }
}