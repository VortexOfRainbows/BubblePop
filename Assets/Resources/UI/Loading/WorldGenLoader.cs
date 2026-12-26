using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections;

public class WorldGenLoader : MonoBehaviour
{
    public static WorldGenLoader Instance { get; set; }
    public void LoadScene(int sceneID)
    {
        StartCoroutine(LoadSceneAsync(sceneID));
    }
    IEnumerator LoadSceneAsync(int sceneID)
    {
        ResetLoader();
        AsyncOperation op = SceneManager.LoadSceneAsync(sceneID, LoadSceneMode.Single);

        // Prevent Unity from activating/showing the new scene automatically
        op.allowSceneActivation = false;

        // Wait until BOTH the fade is complete AND Unity finishes preloading (0.9)
        while (MyCanvasGroup.alpha < 1)
        {
            Update();
            yield return null;
        }

        op.allowSceneActivation = true;
        while (!op.isDone)
        {
            yield return null;
        }
    }

    [SerializeField] GameObject LoadingScreen;
    [SerializeField] Transform Spinner;
    [SerializeField] TextMeshProUGUI TextComponent;
    public const float AlphaScaleSpeed = 2.5f;
    public const float FlatProgressSpeed = .75f;
    public const float ScalingProgressSpeed = 0.1f;
    public CanvasGroup MyCanvasGroup;
    public Transform JollyFella;
    public int totalSteps = 0;
    public int currentStep = 0;
    public float ProgressFollower { get; private set; }
    public float TrueProgress => (float)currentStep / totalSteps;
    public bool WantsOpen { get; private set; }
    public static bool FinishedLoading { get; private set; } = false;
    public void ResetLoader(int maxSteps = 1)
    {
        ProgressFollower = currentStep = 0;
        totalSteps = maxSteps;
        LoadingScreen.SetActive(true);
        WantsOpen = true;
        World.FinishedLoadingWorld = FinishedLoading = false;
        Animate();
    }
    public void Update() // TODO: Check if step has changed so that it can surge past
    {
        if (World.FinishedLoadingWorld)
            WantsOpen = false;

        if (WantsOpen)
        {
            MyCanvasGroup.alpha += Time.unscaledDeltaTime * AlphaScaleSpeed;
            if (MyCanvasGroup.alpha > 1)
                MyCanvasGroup.alpha = 1;
        }
        else
        {
            MyCanvasGroup.alpha -= Time.unscaledDeltaTime * AlphaScaleSpeed;
            if(MyCanvasGroup.alpha <= 0)
            {
                FinishedLoading = true;
                MyCanvasGroup.alpha = 0;
                LoadingScreen.SetActive(false);
                return;
            }
        }
        if (!LoadingScreen.activeSelf)
            return;

        float t = TrueProgress;
        float speedMultiplier = 1.0f;
        if (t >= 1) //Set it to complete if it is done!
            speedMultiplier = 3.0f; //Triple speed if loading is complete and needs bare to catch up
        ProgressFollower = Mathf.Lerp(ProgressFollower, t, Utils.DeltaTimeLerpFactor(ScalingProgressSpeed * speedMultiplier)); //This should contribute the reactive element
        ProgressFollower = Mathf.MoveTowards(ProgressFollower, t, FlatProgressSpeed * Time.unscaledDeltaTime * speedMultiplier); //This contributes a flat amount

        Animate();
    }
    public void Animate()
    {
        float percent = ProgressFollower;
        float percentSCurve = 3 * percent * percent - 2 * percent * percent * percent; //3x^2 - 2x^3 to create easing curve
        float rotationTotal = Utils.QuarterPI + Utils.TwoPI * percentSCurve * 2;
        TextComponent.text = (percent * 100).ToString("F0") + "%";
        float sin1 = Mathf.Sin(Utils.PI * percentSCurve);
        Spinner.SetLocalEulerZ(rotationTotal * Mathf.Rad2Deg);
        Spinner.localScale = new Vector3(1 + sin1 * 0.15f, 1 + sin1 * 0.15f, 1);

        float sin = Mathf.Sin(Utils.TwoPI * percentSCurve * 3);
        sin *= sin;
        JollyFella.SetLocalXY(JollyFella.localPosition.x, 125 + sin * 20 + sin1 * 10);
        JollyFella.localScale = new Vector3(1 - sin * 0.1f, 1 + sin * 0.075f, 1);
    }
}