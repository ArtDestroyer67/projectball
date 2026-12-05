using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[RequireComponent(typeof(Collider2D))]
public class TriggerNextStage : MonoBehaviour
{
    public string nextSceneName = "Level2";
    public string requiredTag = "Player";
    public KeyCode hotkey = KeyCode.Return;
    public Button button;

    private int inside;
    private bool loading;

    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void Awake()
    {
        if (button == null) return;
        button.gameObject.SetActive(false);
        button.onClick.AddListener(GoNext);
    }

    private void OnDestroy()
    {
        if (button != null) button.onClick.RemoveListener(GoNext);
    }

    private void Update()
    {
        if (inside > 0 && hotkey != KeyCode.None && Input.GetKeyDown(hotkey)) GoNext();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag(requiredTag)) return;
        inside++;
        if (button != null) button.gameObject.SetActive(true);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag(requiredTag)) return;
        inside = Mathf.Max(0, inside - 1);
        if (inside == 0 && button != null) button.gameObject.SetActive(false);
    }

    public void GoNext()
    {
        if (loading || !Application.CanStreamedLevelBeLoaded(nextSceneName)) return;
        loading = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(nextSceneName);
    }
}
