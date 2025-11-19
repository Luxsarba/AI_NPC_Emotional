using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EmotionVRMController : MonoBehaviour
{
    [Header("Компоненты")]
    public VRMEmotionInterface emotionInterface;
    public EmotionDetector emotionDetector;

    [Header("Настройки")]
    public float defaultEmotionDuration = 4f;   // сколько держится эмоция
    public float fadeOutTime = 1.5f;            // плавное затухание

    private Coroutine currentEmotionCoroutine;

    private void Awake()
    {
        if (!emotionInterface) emotionInterface = GetComponent<VRMEmotionInterface>();
        if (!emotionDetector) emotionDetector = GetComponent<EmotionDetector>();
    }

    // ЕДИНСТВЕННЫЙ ПУБЛИЧНЫЙ МЕТОД — вызывается извне
    public void ShowEmotionFromText(string text)
    {
        // Прерываем предыдущую эмоцию
        if (currentEmotionCoroutine != null)
            StopCoroutine(currentEmotionCoroutine);

        currentEmotionCoroutine = StartCoroutine(ProcessEmotion(text));
    }

    private IEnumerator ProcessEmotion(string text)
    {
        var tcs = new System.Threading.Tasks.TaskCompletionSource<List<EmotionResult>>();

        emotionDetector.DetectEmotion(
            text,
            emotions => tcs.SetResult(emotions),
            error => tcs.SetException(new Exception(error))
        );

        yield return new WaitUntil(() => tcs.Task.IsCompleted);

        if (tcs.Task.Exception != null)
        {
            Debug.LogError("[EmotionVRM] " + tcs.Task.Exception.InnerException?.Message);
            ApplyEmotionSafe("Neutral", 1f);
            yield break;
        }

        var emotions = tcs.Task.Result;
        if (emotions == null || emotions.Count == 0)
        {
            ApplyEmotionSafe("Neutral", 1f);
            yield break;
        }

        var top = emotions[0];
        string emotionName = MapEmotionName(top.emotion);
        float intensity = Mathf.Clamp01(top.score);

        ApplyEmotionSafe(emotionName, intensity);

        // Держим эмоцию N секунд, потом плавно в Neutral
        yield return new WaitForSeconds(defaultEmotionDuration);

        // Плавное затухание
        float timer = 0f;
        float startIntensity = intensity;
        while (timer < fadeOutTime)
        {
            timer += Time.deltaTime;
            float t = timer / fadeOutTime;
            ApplyEmotionSafe(emotionName, Mathf.Lerp(startIntensity, 0f, t));
            ApplyEmotionSafe("Neutral", Mathf.Lerp(0f, 1f, t));
            yield return null;
        }

        ApplyEmotionSafe("Neutral", 1f);
        currentEmotionCoroutine = null;
    }

    private void ApplyEmotionSafe(string emotion, float intensity)
    {
        if (emotionInterface != null)
            emotionInterface.SetEmotion(emotion, intensity);
    }

    private string MapEmotionName(string apiEmotion)
    {
        if (string.IsNullOrEmpty(apiEmotion))
            return "Neutral";

        return apiEmotion.ToLower().Trim() switch
        {
            "joy" or "happy" or "fun" => "Joy",
            "anger" or "angry" or "mean" or "mad" => "Angry",
            "sadness" or "sad" or "sorrow" => "Sorrow",
            "surprise" or "surprised" or "fear" or "scared" => "Surprised",
            "no emotion" or "neutral" or "" => "Neutral",
            _ => "Neutral"
        };
    }
}