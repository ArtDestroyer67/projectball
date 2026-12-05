using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Lists every sound in the game. Click one to hear it, or press Play All.
// Build the scene with:  Tools > Sound Tester > Create Sound Test Scene
public class SoundTester : MonoBehaviour
{
    [Header("Scene objects (filled in by the Create Sound Test Scene tool)")]
    public ScrollRect scroll;
    public RectTransform listRoot;
    public Text nowPlayingText;
    public Text infoText;
    public Button stopButton;
    public Button playAllButton;
    public Text playAllLabel;

    [Header("Play All")]
    [Tooltip("Pause after each sound (seconds)")] public float gap = 0.8f;
    [Tooltip("Longest time one sound or music track gets before moving on")] public float maxSeconds = 5f;

    private static readonly Color RowColor = new Color(0.17f, 0.17f, 0.22f, 1f);
    private static readonly Color RowActiveColor = new Color(0.70f, 0.18f, 0.18f, 1f);

    private readonly List<AudioManager.SoundEntry> sounds = new List<AudioManager.SoundEntry>();
    private readonly List<Image> rowImages = new List<Image>();
    private int[] rowPos;
    private int totalRows;
    private int index = -1;
    private Coroutine playAllRoutine;

    private void Awake()
    {
        // Must happen before AudioManager.Start so the game music does not start.
        AudioManager.Instance.playBgmOnStart = false;
    }

    private void Start()
    {
        if (listRoot == null || nowPlayingText == null)
        {
            Debug.LogError("[SoundTester] Scene objects are missing. Run Tools > Sound Tester > Create Sound Test Scene.");
            enabled = false;
            return;
        }

        var a = AudioManager.Instance;
        a.StopBgm();
        sounds.AddRange(a.GetAllSounds());
        BuildRows();

        if (stopButton != null) stopButton.onClick.AddListener(StopEverything);
        if (playAllButton != null) playAllButton.onClick.AddListener(TogglePlayAll);

        nowPlayingText.text = "Click a sound";
        if (infoText != null) infoText.text = sounds.Count + " sounds";
    }

    private void BuildRows()
    {
        rowPos = new int[sounds.Count];
        string lastGroup = null;
        int pos = 0;
        for (int i = 0; i < sounds.Count; i++)
        {
            var s = sounds[i];
            if (s.group != lastGroup)
            {
                lastGroup = s.group;
                MakeHeader(s.group);
                pos++;
            }
            rowPos[i] = pos++;
            MakeRow(i, s);
        }
        totalRows = pos;
    }

    private void MakeHeader(string title)
    {
        var rt = UIBuilder.NewRect("Header " + title, listRoot);
        rt.gameObject.AddComponent<LayoutElement>().preferredHeight = 54;
        var t = UIBuilder.MakeText(rt, "Text", title, 30, TextAnchor.LowerLeft,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        UIBuilder.Stretch(t.rectTransform);
        t.rectTransform.offsetMin = new Vector2(16f, 0f);
        t.color = new Color(1f, 0.55f, 0.35f);
    }

    private void MakeRow(int i, AudioManager.SoundEntry s)
    {
        var rt = UIBuilder.NewRect("Sound " + s.name, listRoot);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = RowColor;
        rt.gameObject.AddComponent<LayoutElement>().preferredHeight = 64;

        var btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.navigation = new Navigation { mode = Navigation.Mode.None };
        int idx = i;
        btn.onClick.AddListener(() => PlayAt(idx, false));
        rowImages.Add(img);

        var nameText = UIBuilder.MakeText(rt, "Name", (i + 1).ToString("00") + "    " + s.name, 34,
            TextAnchor.MiddleLeft, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        UIBuilder.Stretch(nameText.rectTransform);
        nameText.rectTransform.anchorMax = new Vector2(0.55f, 1f);
        nameText.rectTransform.offsetMin = new Vector2(20f, 0f);

        string source = s.custom ? "YOUR FILE: " + s.clip.name : "generated";
        var src = UIBuilder.MakeText(rt, "Source", source + "   " + s.clip.length.ToString("0.00") + "s", 28,
            TextAnchor.MiddleRight, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        UIBuilder.Stretch(src.rectTransform);
        src.rectTransform.anchorMin = new Vector2(0.55f, 0f);
        src.rectTransform.offsetMax = new Vector2(-20f, 0f);
        src.color = s.custom ? new Color(0.55f, 1f, 0.6f) : new Color(0.7f, 0.7f, 0.75f);
    }

    public void PlayAt(int i, bool scrollToRow = true)
    {
        if (i < 0 || i >= sounds.Count) return;

        var a = AudioManager.Instance;
        a.StopAll();

        index = i;
        var s = sounds[i];
        s.play();

        for (int r = 0; r < rowImages.Count; r++)
            rowImages[r].color = r == i ? RowActiveColor : RowColor;

        nowPlayingText.text = s.name;
        if (infoText != null)
        {
            string src = s.custom ? "YOUR FILE  " + s.clip.name : "GENERATED  (this is the one to replace with your recording)";
            infoText.text = s.group + "   |   " + src + "   |   " + s.clip.length.ToString("0.00") + "s   |   " + (i + 1) + "/" + sounds.Count;
        }
        if (scrollToRow) ScrollTo(i);

        Debug.Log("[SoundTester] " + (i + 1) + "/" + sounds.Count + "  " + s.name);
    }

    private void ScrollTo(int i)
    {
        if (scroll == null || totalRows <= 1) return;
        scroll.verticalNormalizedPosition = 1f - rowPos[i] / (float)(totalRows - 1);
    }

    private void TogglePlayAll()
    {
        if (playAllRoutine != null) CancelPlayAll();
        else
        {
            playAllRoutine = StartCoroutine(RunAll());
            if (playAllLabel != null) playAllLabel.text = "Pause";
        }
    }

    private IEnumerator RunAll()
    {
        for (int i = 0; i < sounds.Count; i++)
        {
            PlayAt(i);
            yield return new WaitForSecondsRealtime(Mathf.Min(sounds[i].clip.length, maxSeconds) + gap);
        }
        AudioManager.Instance.StopAll();
        playAllRoutine = null;
        if (playAllLabel != null) playAllLabel.text = "Play All";
        Debug.Log("[SoundTester] done");
    }

    private void CancelPlayAll()
    {
        if (playAllRoutine != null) StopCoroutine(playAllRoutine);
        playAllRoutine = null;
        if (playAllLabel != null) playAllLabel.text = "Play All";
    }

    private void StopEverything()
    {
        CancelPlayAll();
        AudioManager.Instance.StopAll();
    }

#if ENABLE_LEGACY_INPUT_MANAGER
    private void Update()
    {
        if (sounds.Count == 0) return;

        int step;
        if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.DownArrow)) step = 1;
        else if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.UpArrow)) step = -1;
        else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)) step = 0;
        else return;

        CancelPlayAll();
        PlayAt(Mathf.Clamp(index < 0 ? 0 : index + step, 0, sounds.Count - 1));
    }
#endif
}
