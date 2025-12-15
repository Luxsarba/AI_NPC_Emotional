using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using VRM;

[RequireComponent(typeof(VRMBlendShapeProxy))]
public class VRMEmotionInterface : MonoBehaviour
{
    private VRMBlendShapeProxy proxy;

    private BlendShapeKey Neutral, Angry, Joy, Fun, Sorrow, Surprised;
    private BlendShapeKey VisemeA, VisemeI, VisemeJ, VisemeE, VisemeO;
    private BlendShapeKey LookUp, LookDown, LookLeft, LookRight;

    private BlendShapeKey Blink;
    private BlendShapeKey BlinkL, BlinkR;
    private bool useSingleBlink;

    private readonly Dictionary<string, float> targetEmotions = new();
    private readonly Dictionary<string, float> currentEmotions = new();

    private float targetViseme = 0f;
    private string currentVisemeKey = "";

    [Header("Скорость переходов")]
    [Range(1f, 30f)] public float emotionLerpSpeed = 12f;
    [Range(1f, 50f)] public float visemeLerpSpeed = 25f;

    [Header("Моргание")]
    [Range(2f, 8f)] public float blinkIntervalMin = 3f;
    [Range(4f, 12f)] public float blinkIntervalMax = 7f;
    [Range(0.08f, 0.25f)] public float blinkDuration = 0.15f;

    private float blinkTimer;
    private float blinkProgress;

    private void Awake()
    {
        proxy = GetComponent<VRMBlendShapeProxy>();
        if (!ValidateProxy()) return;

        CacheBlendShapes();
        InitializeEmotionTargets();
        ResetBlinkTimer();
    }

    private bool ValidateProxy()
    {
        if (proxy == null || proxy.BlendShapeAvatar == null)
        {
            Debug.LogError("[VRMEmotionInterface] Нет VRMBlendShapeProxy или Avatar!");
            enabled = false;

            return false;
        }
        return true;
    }

    private void CacheBlendShapes()
    {
        var map = new Dictionary<string, BlendShapeKey>();

        foreach (var clip in proxy.BlendShapeAvatar.Clips)
        {
            if (clip == null) continue;
            var key = BlendShapeKey.CreateFromClip(clip);
            map[clip.BlendShapeName] = key;
        }

        // Эмоции
        Neutral = Get(map, "Neutral");
        Angry = Get(map, "Angry");
        Joy = Get(map, "Joy");
        Fun = Get(map, "Fun");
        Sorrow = Get(map, "Sorrow");
        Surprised = Get(map, "Surprised");

        // Висемы
        VisemeA = Get(map, "A");
        VisemeI = Get(map, "I");
        VisemeJ = Get(map, "J");
        VisemeE = Get(map, "E");
        VisemeO = Get(map, "O");

        // Взгляд
        LookUp = Get(map, "LookUp");
        LookDown = Get(map, "LookDown");
        LookLeft = Get(map, "LookLeft");
        LookRight = Get(map, "LookRight");

        // Моргание
        Blink = Get(map, "Blink");
        BlinkL = Get(map, "Blink_L");
        BlinkR = Get(map, "Blink_R");
        useSingleBlink = HasKey(Blink);

        LogFound();
    }

    private void InitializeEmotionTargets()
    {
        var emotions = new[] { "Neutral", "Angry", "Joy", "Fun", "Sorrow", "Surprised" };
        foreach (var e in emotions)
        {
            targetEmotions[e] = 0f;
            currentEmotions[e] = 0f;
        }
        targetEmotions["Neutral"] = 1f;
        currentEmotions["Neutral"] = 1f;
    }

    private void ResetBlinkTimer()
    {
        blinkTimer = UnityEngine.Random.Range(blinkIntervalMin, blinkIntervalMax);
        blinkProgress = 0f;
    }


    /// <summary> Установить эмоцию (0–1). Пример: SetEmotion("Joy", 0.9f) </summary>
    public void SetEmotion(string emotion, float intensity)
    {
        intensity = Mathf.Clamp01(intensity);
        if (!targetEmotions.ContainsKey(emotion)) return;

        targetEmotions[emotion] = intensity;

        if (emotion != "Neutral")
        {
            var emotionsToReset = new List<string>(targetEmotions.Keys);
            foreach (var key in emotionsToReset)
            {
                if (key != emotion && key != "Neutral")
                    targetEmotions[key] = 0f;
            }
        }
    }

    /// <summary> Установить висемы (губы). Пример: SetViseme("A", 0.8f) </summary>
    public void SetViseme(string phoneme, float intensity)
    {
        intensity = Mathf.Clamp01(intensity);
        targetViseme = intensity;
        currentVisemeKey = phoneme.ToUpper();
    }

    /// <summary> Взгляд. Пример: LookAt("up", 0.6f) </summary>
    public void LookAt(string direction, float intensity)
    {
        intensity = Mathf.Clamp01(intensity);
        SetImmediate(LookUp, direction == "up" ? intensity : 0f);
        SetImmediate(LookDown, direction == "down" ? intensity : 0f);
        SetImmediate(LookLeft, direction == "left" ? intensity : 0f);
        SetImmediate(LookRight, direction == "right" ? intensity : 0f);
    }

    /// <summary> Принудительное моргание </summary>
    public void BlinkNow()
    {
        blinkProgress = blinkDuration;
        blinkTimer = UnityEngine.Random.Range(blinkIntervalMin, blinkIntervalMax);
    }

    private void Update()
    {
        UpdateEmotions();
        UpdateVisemes();
        UpdateBlinking();
    }

    private void UpdateEmotions()
    {
        foreach (var kvp in targetEmotions)
        {
            string name = kvp.Key;
            float target = kvp.Value;

            currentEmotions[name] = Mathf.Lerp(currentEmotions[name], target, Time.deltaTime * emotionLerpSpeed);

            var key = name switch
            {
                "Neutral" => Neutral,
                "Angry" => Angry,
                "Joy" => Joy,
                "Fun" => Fun,
                "Sorrow" => Sorrow,
                "Surprised" => Surprised,
                _ => default
            };

            if (HasKey(key))
                proxy.ImmediatelySetValue(key, currentEmotions[name]);
        }
    }

    private void UpdateVisemes()
    {
        SetImmediate(VisemeA, 0f);
        SetImmediate(VisemeI, 0f);
        SetImmediate(VisemeJ, 0f);
        SetImmediate(VisemeE, 0f);
        SetImmediate(VisemeO, 0f);

        var targetKey = currentVisemeKey switch
        {
            "A" => VisemeA,
            "I" => VisemeI,
            "J" => VisemeJ,
            "E" => VisemeE,
            "O" => VisemeO,
            _ => default
        };

        if (HasKey(targetKey))
            proxy.ImmediatelySetValue(targetKey, targetViseme);
    }

    private void UpdateBlinking()
    {
        blinkTimer -= Time.deltaTime;

        if (blinkTimer <= 0f)
        {
            blinkProgress = blinkDuration;
            blinkTimer = UnityEngine.Random.Range(blinkIntervalMin, blinkIntervalMax);
        }

        if (blinkProgress > 0f)
        {
            blinkProgress -= Time.deltaTime;
            float t = 1f - (blinkProgress / blinkDuration);
            float value = Mathf.SmoothStep(1f, 0f, t);

            if (useSingleBlink && HasKey(Blink))
            {
                proxy.ImmediatelySetValue(Blink, value);
            }
            else
            {
                if (HasKey(BlinkL)) proxy.ImmediatelySetValue(BlinkL, value);
                if (HasKey(BlinkR)) proxy.ImmediatelySetValue(BlinkR, value);
            }
        }
    }

    private BlendShapeKey Get(Dictionary<string, BlendShapeKey> map, string name)
        => map.TryGetValue(name, out var key) ? key : default;

    private bool HasKey(BlendShapeKey key) => !key.Equals(default);

    private void SetImmediate(BlendShapeKey key, float value)
    {
        if (HasKey(key))
            proxy.ImmediatelySetValue(key, value);
    }

    private void LogFound()
    {
        Debug.Log($"[VRMEmotionInterface] Загружено:\n" +
                  $"  Моргание: {(useSingleBlink ? "Blink" : "Blink_L + Blink_R")}\n" +
                  $"  Эмоции: Neutral, Angry, Joy, Fun, Sorrow, Surprised\n" +
                  $"  Висемы: A, I, J, E, O\n" +
                  $"  Взгляд: Up, Down, Left, Right");
    }

    private void OnDrawGizmosSelected()
    {
        if (proxy == null) return;
        var pos = transform.position + Vector3.up * 2.8f;
        var style = new GUIStyle { normal = { textColor = Color.cyan }, fontSize = 11 };
        Handles.Label(pos,
            $"Neutral: {currentEmotions["Neutral"]:F2}\n" +
            $"Angry: {currentEmotions["Angry"]:F2}\n" +
            $"Joy: {currentEmotions["Joy"]:F2}\n" +
            $"Viseme: {currentVisemeKey} ({targetViseme:F2})", style);
    }
}