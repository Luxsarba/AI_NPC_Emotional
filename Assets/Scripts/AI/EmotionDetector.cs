// EmotionDetector.cs
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using Newtonsoft.Json; // ? Добавь через Package Manager: Newtonsoft Json
using System.Collections.Generic;

[System.Serializable]
public class PredictRequest
{
    public string text;
}

[System.Serializable]
public class EmotionResult
{
    public string emotion;
    public float score;
}

[System.Serializable]
public class PredictResponse
{
    public List<EmotionResult> emotions;
}

public class EmotionDetector : MonoBehaviour
{
    [Header("API Settings")]
    public string apiUrl = "http://localhost:8000/predict"; // ? твой FastAPI

    [Header("Debug")]
    public bool logResponse = true;

    // === Отправить текст и получить эмоцию ===
    public void DetectEmotion(string text, System.Action<List<EmotionResult>> onSuccess, System.Action<string> onError = null)
    {
        StartCoroutine(SendRequest(text, onSuccess, onError));
    }

    private IEnumerator SendRequest(string text, System.Action<List<EmotionResult>> onSuccess, System.Action<string> onError)
    {
        var request = new PredictRequest { text = text };
        string jsonData = JsonConvert.SerializeObject(request);

        using (UnityWebRequest www = new UnityWebRequest(apiUrl, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonData);
            www.uploadHandler = new UploadHandlerRaw(bodyRaw);
            www.downloadHandler = new DownloadHandlerBuffer();
            www.SetRequestHeader("Content-Type", "application/json");

            if (logResponse)
                Debug.Log($"[EmotionAPI] Отправляю: {text}");

            yield return www.SendWebRequest();

            if (www.result == UnityWebRequest.Result.Success)
            {
                string responseText = www.downloadHandler.text;
                if (logResponse)
                    Debug.Log($"[EmotionAPI] Ответ: {responseText}");

                try
                {
                    var response = JsonConvert.DeserializeObject<PredictResponse>(responseText);
                    onSuccess?.Invoke(response.emotions);
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"[EmotionAPI] Ошибка парсинга JSON: {e.Message}");
                    onError?.Invoke("JSON parse error");
                }
            }
            else
            {
                Debug.LogError($"[EmotionAPI] Ошибка: {www.error}\nОтвет: {www.downloadHandler.text}");
                onError?.Invoke(www.error);
            }
        }
    }

    // === Пример использования ===
    [ContextMenu("Test: Я в ахуе!")]
    private void TestAngry()
    {
        DetectEmotion("Я в ахуе!", OnEmotionReceived, OnError);
    }

    [ContextMenu("Test: Я счастлив")]
    private void TestHappy()
    {
        DetectEmotion("Я счастлив", OnEmotionReceived, OnError);
    }

    private void OnEmotionReceived(List<EmotionResult> emotions)
    {
        if (emotions == null || emotions.Count == 0)
        {
            Debug.Log("[EmotionAPI] Нет эмоций");
            return;
        }

        var top = emotions[0];
        Debug.Log($"[EmotionAPI] Главная эмоция: {top.emotion} ({top.score:P1})");
    }

    private void OnError(string error)
    {
        Debug.LogError($"[EmotionAPI] Ошибка: {error}");
    }
}