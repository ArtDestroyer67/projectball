using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    [Header("Scenes")]
    public string levelSceneName = "Level1";
    [Tooltip("Cutscene shown when Play is pressed. Empty or not in Build Settings = go straight to the level")]
    public string introSceneName = "Intro";

    [Header("Scrolling background (use a SEAMLESS texture)")]
    [Tooltip("Empty = a default seamless pattern is generated")]
    public Texture2D backgroundTexture;
    [Tooltip("Texture repeats per second. Example (0.05, 0.03) = slow diagonal scroll")]
    public Vector2 scrollSpeed = new Vector2(0.05f, 0.03f);
    [Tooltip("How many tiles fit across the screen")]
    public float tileCount = 4f;

    [Header("Menu UI")]
    public Text titleText;
    public Button playButton;
    public Button quitButton;
    public Button settingsButton;
    public Text bestText;

    public static string MenuSceneName(string fallback = "MainMenu")
    {
        if (SceneManager.sceneCountInBuildSettings > 0)
        {
            string path = SceneUtility.GetScenePathByBuildIndex(0);
            if (!string.IsNullOrEmpty(path)) return System.IO.Path.GetFileNameWithoutExtension(path);
        }
        return fallback;
    }

    [Tooltip("Settings panel under the menu canvas. Empty = looked up under the menu canvas")]
    public SettingsPanel settingsPanel;

    private void Awake()
    {
        Time.timeScale = 1f;
        AudioManager.Instance.PlayBgm();
    }

    private void Start()
    {
        if (settingsPanel == null && playButton != null)
        {
            var c = playButton.GetComponentInParent<Canvas>();
            if (c != null) settingsPanel = c.rootCanvas.GetComponentInChildren<SettingsPanel>(true);
        }
        if (settingsPanel != null)
        {
            settingsPanel.onProgressReset = RefreshBest;
            settingsPanel.gameObject.SetActive(false);
        }
        RefreshBest();
    }

    private void Update()
    {
        if (titleText != null)
        {
            float s = 1f + 0.025f * Mathf.Sin(Time.unscaledTime * 2.2f);
            titleText.rectTransform.localScale = new Vector3(s, s, 1f);
        }
    }

    private void RefreshBest()
    {
        if (bestText == null) return;
        int cleared = Gamemanager.ClearedCount();
        if (cleared == 0) { bestText.text = ""; return; }
        bestText.text = "ชนะแล้ว   " + cleared + " / " + Gamemanager.LevelCount
                        + "      ดาว   " + Gamemanager.TotalStars() + " / " + (Gamemanager.LevelCount * 3);
    }

    public void OnPlayClicked()
    {
        Time.timeScale = 1f;
        AudioManager.Instance.PlayClick();

        bool hasIntro = !string.IsNullOrEmpty(introSceneName) && Application.CanStreamedLevelBeLoaded(introSceneName);
        SceneManager.LoadScene(hasIntro ? introSceneName : levelSceneName);
    }

    public void OnSettingsClicked()
    {
        AudioManager.Instance.PlayClick();
        if (settingsPanel == null)
        {
            var canvas = (settingsButton != null ? settingsButton : playButton).GetComponentInParent<Canvas>();
            if (canvas == null) return;
            settingsPanel = canvas.rootCanvas.GetComponentInChildren<SettingsPanel>(true);
            if (settingsPanel == null) return;
            settingsPanel.onProgressReset = RefreshBest;
        }
        settingsPanel.Open();
    }

    public void OnQuitClicked()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
