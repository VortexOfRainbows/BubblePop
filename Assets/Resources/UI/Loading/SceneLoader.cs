using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SceneLoader : MonoBehaviour
{
    public static SceneLoader Instance { get; private set; }
    [SerializeField] GameObject LoadingScreen;
    [SerializeField] Image BarImage;
    [SerializeField] GameObject Spinner;
    [SerializeField] float RotationSpeed = 250f;
    [SerializeField] TextMeshProUGUI TextComponent;
    [SerializeField] float EndValue = 1f;

    private void Start()
    {
        Instance = this;
    }

    private void Update()
    {
        Spinner.transform.Rotate(0, 0, -RotationSpeed * Time.deltaTime);
    }

    public void LoadScene(int sceneID)
    {
        StartCoroutine(LoadSceneAsync(sceneID));
    }

    IEnumerator LoadSceneAsync(int sceneID)
    {
        AsyncOperation operation = SceneManager.LoadSceneAsync(sceneID);
        LoadingScreen.SetActive(true);

        while (!operation.isDone)
        {
            float progressValue = Mathf.Clamp01(operation.progress / 0.9f) * EndValue;
            BarImage.fillAmount = progressValue;
            TextComponent.text = (progressValue * 100).ToString("F2") + "%";
            yield return null;
        }
    }
}