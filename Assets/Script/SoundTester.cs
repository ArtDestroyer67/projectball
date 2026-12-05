using System;
using System.Collections;
using UnityEngine;

public class SoundTester : MonoBehaviour
{
    public bool autoPlay = true;
    public float gap = 3f;

    private struct Entry
    {
        public string name;
        public Action play;
    }

    private Entry[] list;
    private AudioSource blipSource;
    private Coroutine routine;
    private int index = -1;

    private void Start()
    {
        var a = AudioManager.Instance;
        blipSource = gameObject.AddComponent<AudioSource>();
        blipSource.playOnAwake = false;

        list = new[]
        {
            new Entry { name = "coin",         play = a.PlayCoin },
            new Entry { name = "damage",       play = a.PlayDamage },
            new Entry { name = "key",          play = a.PlayKey },
            new Entry { name = "jump",         play = a.PlayJump },
            new Entry { name = "slam start",   play = a.PlaySlamStart },
            new Entry { name = "slam land",    play = a.PlaySlamLand },
            new Entry { name = "dash",         play = () => a.PlayGrapple(true) },
            new Entry { name = "impulse",      play = () => a.PlayGrapple(false) },
            new Entry { name = "hit",          play = a.PlayHit },
            new Entry { name = "splat 1",      play = a.PlaySplat },
            new Entry { name = "splat 2",      play = a.PlaySplat },
            new Entry { name = "splat 3",      play = a.PlaySplat },
            new Entry { name = "splat 4",      play = a.PlaySplat },
            new Entry { name = "splat 5",      play = a.PlaySplat },
            new Entry { name = "splat 6",      play = a.PlaySplat },
            new Entry { name = "boss intro",   play = a.PlayBossIntro },
            new Entry { name = "boss warning", play = a.PlayBossWarning },
            new Entry { name = "boss shoot",   play = a.PlayBossShoot },
            new Entry { name = "boss hit",     play = a.PlayBossHit },
            new Entry { name = "explosion",    play = a.PlayExplosion },
            new Entry { name = "win",          play = a.PlayWin },
            new Entry { name = "lose",         play = a.PlayLose },
            new Entry { name = "click",        play = a.PlayClick },
            new Entry { name = "typing blip",  play = () => blipSource.PlayOneShot(AudioManager.BlipClip, 0.35f) },
        };

        a.StopBgm();
        if (autoPlay) routine = StartCoroutine(RunAll());
    }

    private IEnumerator RunAll()
    {
        yield return new WaitForSecondsRealtime(2f);
        for (int i = 0; i < list.Length; i++)
        {
            PlayAt(i);
            yield return new WaitForSecondsRealtime(gap);
        }
        Debug.Log("[SoundTester] done");
    }

    private void Update()
    {
        if (list == null) return;

        int step = 0;
        if (Input.GetKeyDown(KeyCode.RightArrow)) step = 1;
        else if (Input.GetKeyDown(KeyCode.LeftArrow)) step = -1;
        else if (Input.GetKeyDown(KeyCode.Return)) step = 0;
        else return;

        if (routine != null) { StopCoroutine(routine); routine = null; }
        PlayAt(Mathf.Clamp(index + step, 0, list.Length - 1));
    }

    private void PlayAt(int i)
    {
        index = i;
        AudioManager.Instance.StopBgm();
        list[i].play();
        Debug.Log("[SoundTester] " + (i + 1) + "/" + list.Length + "  " + list[i].name);
    }

    private void OnGUI()
    {
        if (list == null || index < 0) return;
        GUI.Label(new Rect(20, 20, 600, 30), (index + 1) + "/" + list.Length + "  " + list[index].name);
    }
}
