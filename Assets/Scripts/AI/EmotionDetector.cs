using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using Newtonsoft.Json;

[System.Serializable]
public class EmotionsRequest {
    public string text; public string model; 
}

[System.Serializable]
public class EmotionResult {
    public string emotion; public float score;
}

[System.Serializable]
public class EmotionsResponse
{
    public List<EmotionResult> emotions;
    public string error;
}

public class EmotionDetector : MonoBehaviour
{
    [SerializeField] private APISelector apiSelector;
    [SerializeField] private bool debug = true;

    private void Awake()
    {
        if (apiSelector == null) { 
            //apiSelector = FindObjectOfType<APISelector>();
            apiSelector = FindFirstObjectByType<APISelector>();
        }
    }

    public void Detect(string text, Action<List<EmotionResult>> onSuccess, Action<string> onError = null)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            onError?.Invoke("Пустой текст");
            return;
        }

        if (apiSelector == null)
        {
            onError?.Invoke("APISelector не найден");
            return;
        }

        StartCoroutine(Send(text, onSuccess, onError));
    }

    private IEnumerator Send(string text, Action<List<EmotionResult>> onSuccess, Action<string> onError)
    {
        var request = new EmotionsRequest
        {
            text = text,
            model = apiSelector.EmotionsModel  // всегда cedr или что укажешь
        };

        string json = JsonConvert.SerializeObject(request);

        using var www = new UnityWebRequest(apiSelector.EmotionsUrl, "POST")
        {
            uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(json)),
            downloadHandler = new DownloadHandlerBuffer()
        };
        www.SetRequestHeader("Content-Type", "application/json");

        if (debug) Debug.Log($"[Emotion] → {apiSelector.EmotionsUrl}\n{text}");

        yield return www.SendWebRequest();

        if (www.result != UnityWebRequest.Result.Success)
        {
            string err = www.error;
            Debug.LogError($"[Emotion] Сеть: {err}");
            onError?.Invoke(err);
            yield break;
        }

        try
        {
            var response = JsonConvert.DeserializeObject<EmotionsResponse>(www.downloadHandler.text);

            if (!string.IsNullOrEmpty(response.error))
            {
                onError?.Invoke(response.error);
                yield break;
            }

            if (response.emotions == null || response.emotions.Count == 0)
            {
                onError?.Invoke("Нет эмоций");
                yield break;
            }

            if (debug)
            {
                var top = response.emotions[0];
                Debug.Log($"[Emotion] {top.emotion} — {top.score:P1}");
            }

            onSuccess?.Invoke(response.emotions);
        }
        catch (Exception e)
        {
            Debug.LogError($"[Emotion] JSON ошибка: {e}\nОтвет: {www.downloadHandler.text}");
            onError?.Invoke("Parse error");
        }
    }
}