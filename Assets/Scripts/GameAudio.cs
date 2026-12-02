using UnityEngine;

/// <summary>Звук без файлов: клипы генерируются кодом. Шаги игрока, городской фон, двигатели машин.</summary>
public class GameAudio : MonoBehaviour
{
    static AudioClip stepClip, ambientClip, engineClip;
    AudioSource steps, ambient;
    PlayerController pl;
    CharacterController cc;
    float stepTimer;

    public static GameAudio Create(Transform parent, PlayerController player)
    {
        var go = new GameObject("GameAudio");
        go.transform.SetParent(parent, false);
        var a = go.AddComponent<GameAudio>();
        a.pl = player;
        a.cc = player.GetComponent<CharacterController>();
        a.steps = go.AddComponent<AudioSource>(); a.steps.spatialBlend = 0f; a.steps.volume = 0.35f; a.steps.playOnAwake = false;
        a.ambient = go.AddComponent<AudioSource>(); a.ambient.spatialBlend = 0f; a.ambient.loop = true; a.ambient.volume = 0.18f;
        a.ambient.clip = Ambient(); a.ambient.Play();
        return a;
    }

    void Update()
    {
        if (pl == null) return;
        bool inside = pl.transform.position.x >= CityStreamer.IslandX;
        ambient.volume = Mathf.MoveTowards(ambient.volume, inside ? 0.04f : 0.18f, Time.unscaledDeltaTime * 0.3f);
        float s = pl.CurrentSpeed;
        bool grounded = cc != null && cc.isGrounded;
        if (grounded && s > 0.6f)
        {
            stepTimer -= Time.deltaTime;
            if (stepTimer <= 0f)
            {
                stepTimer = Mathf.Lerp(0.6f, 0.28f, Mathf.Clamp01((s - 2f) / 5.5f));
                steps.pitch = Random.Range(0.85f, 1.15f);
                steps.PlayOneShot(Step());
            }
        }
        else stepTimer = 0.05f;
    }

    static AudioClip Step()
    {
        if (stepClip != null) return stepClip;
        int sr = 22050, n = sr / 8;
        var d = new float[n];
        var rng = new System.Random(5);
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n;
            float noise = (float)(rng.NextDouble() * 2 - 1);
            lp += (noise - lp) * 0.25f;
            d[i] = lp * Mathf.Pow(1f - t, 4f);
        }
        stepClip = AudioClip.Create("step", n, 1, sr, false); stepClip.SetData(d, 0);
        return stepClip;
    }

    static AudioClip Ambient()
    {
        if (ambientClip != null) return ambientClip;
        int sr = 16000, n = sr * 6;
        var d = new float[n];
        var rng = new System.Random(11);
        float b1 = 0f, b2 = 0f;
        for (int i = 0; i < n; i++)
        {
            float w = (float)(rng.NextDouble() * 2 - 1);
            b1 += (w - b1) * 0.02f;        // низкий гул города
            b2 += (b1 - b2) * 0.05f;
            d[i] = b2 * 3.2f;
        }
        // стык цикла: плавное затухание краёв
        int f = sr / 4;
        for (int i = 0; i < f; i++) { float k = i / (float)f; d[i] *= k; d[n - 1 - i] *= k; }
        ambientClip = AudioClip.Create("city", n, 1, sr, false); ambientClip.SetData(d, 0);
        return ambientClip;
    }

    public static AudioSource AddEngine(GameObject car)
    {
        if (engineClip == null)
        {
            int sr = 16000, n = sr; // 1 секунда, 55 Гц с гармониками — целое число периодов
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                d[i] = 0.5f * Mathf.Sin(2 * Mathf.PI * 55f * t) + 0.25f * Mathf.Sin(2 * Mathf.PI * 110f * t) + 0.12f * Mathf.Sin(2 * Mathf.PI * 165f * t);
            }
            engineClip = AudioClip.Create("engine", n, 1, sr, false); engineClip.SetData(d, 0);
        }
        var s = car.AddComponent<AudioSource>();
        s.clip = engineClip; s.loop = true; s.spatialBlend = 1f; s.rolloffMode = AudioRolloffMode.Linear;
        s.minDistance = 4f; s.maxDistance = 60f; s.volume = 0.3f;
        s.Play();
        return s;
    }
}
