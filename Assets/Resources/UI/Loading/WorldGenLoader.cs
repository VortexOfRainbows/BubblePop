using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class WorldGenLoader : MonoBehaviour
{
    [SerializeField] GameObject LoadingScreen;
    [SerializeField] Image BarImage;
    [SerializeField] GameObject Spinner;
    [SerializeField] float RotationSpeed = 250f;
    [SerializeField] TextMeshProUGUI TextComponent;
    //[SerializeField] float StartValue = 0f;

    [SerializeField] float progressSpeed = 0.3f;
    public int totalSteps = 0;
    public int currentStep = 0;
    private float targetProgress = 0f;

    public void WorldLoader(int maxSteps)
    {
        currentStep = 0;
        totalSteps = maxSteps;
        LoadingScreen.SetActive(true);
    }

    private void Update() // TODO: Check if step has changed so that it can surge past
    {
        if (!LoadingScreen.activeSelf) return;

        targetProgress = (float)currentStep / totalSteps;
        float displayValue = BarImage.fillAmount;

        if (displayValue < (float)(currentStep - 1) / totalSteps)
        {
            displayValue = Mathf.MoveTowards(displayValue, targetProgress, (progressSpeed * 1.5f) * Time.deltaTime); // Gives 50% speed boost if bar is a step behind
        }
        else
        {
            displayValue = Mathf.MoveTowards(displayValue, targetProgress, progressSpeed * Time.deltaTime);
        }

        BarImage.fillAmount = displayValue;
        TextComponent.text = (displayValue * 100).ToString("F2") + "%";
        Spinner.transform.Rotate(0, 0, -RotationSpeed * Time.deltaTime);
    }

    public async Task LoadFinished()
    {
        while (!Mathf.Approximately(BarImage.fillAmount, 1f))
        {
            await Task.Delay(100); // Keeps stalling to let the bar finish
        }
        await Task.Delay(500); // Lets the bar sit at full for a second
        LoadingScreen.SetActive(false);
    }
}