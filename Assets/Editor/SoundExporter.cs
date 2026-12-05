using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class SoundExporter
{
    private const string OutFolder = "Assets/Audio/GeneratedWav";

    [MenuItem("Tools/Sound Tester/Export Generated Sounds To WAV")]
    public static void ExportAll()
    {
        // Awake does not run in edit mode, so this temporary object only gives us the sound list.
        var go = new GameObject("TempAudioManager");
        go.hideFlags = HideFlags.HideAndDontSave;
        int count = 0;
        try
        {
            var am = go.AddComponent<AudioManager>();
            Directory.CreateDirectory(OutFolder);

            foreach (var s in am.GetAllSounds())
            {
                if (s.custom || s.clip == null) continue;
                string file = Path.Combine(OutFolder, Sanitize(s.name) + ".wav");
                WriteWav(file, s.clip);
                count++;
            }
        }
        finally
        {
            Object.DestroyImmediate(go);
        }

        AssetDatabase.Refresh();
        Debug.Log("[SoundExporter] Exported " + count + " generated sounds to " + OutFolder);
        EditorUtility.DisplayDialog("Export done", count + " WAV files saved to\n" + OutFolder, "OK");
        EditorUtility.RevealInFinder(OutFolder);
    }

    private static string Sanitize(string n)
    {
        n = n.Replace(" (generated theme)", "").Replace("bgm scene: ", "bgm_");
        foreach (char c in Path.GetInvalidFileNameChars()) n = n.Replace(c, '_');
        return n.Replace(' ', '_');
    }

    // 16-bit PCM WAV
    private static void WriteWav(string path, AudioClip clip)
    {
        var samples = new float[clip.samples * clip.channels];
        clip.GetData(samples, 0);

        using (var fs = new FileStream(path, FileMode.Create))
        using (var w = new BinaryWriter(fs))
        {
            int dataBytes = samples.Length * 2;
            w.Write(Encoding.ASCII.GetBytes("RIFF"));
            w.Write(36 + dataBytes);
            w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            w.Write(16);
            w.Write((short)1);
            w.Write((short)clip.channels);
            w.Write(clip.frequency);
            w.Write(clip.frequency * clip.channels * 2);
            w.Write((short)(clip.channels * 2));
            w.Write((short)16);
            w.Write(Encoding.ASCII.GetBytes("data"));
            w.Write(dataBytes);
            foreach (float f in samples)
                w.Write((short)(Mathf.Clamp(f, -1f, 1f) * short.MaxValue));
        }
    }
}
