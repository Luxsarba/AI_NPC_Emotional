using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Networking;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

[System.Serializable]
public class ChatMessage { public string role; public string content; }

[System.Serializable]
public class ChatRequest
{
    public List<ChatMessage> messages;
    public string model;
    public int max_tokens = 1024;
    public float temperature = 0.85f;
    public float top_p = 0.9f;
}

public class NPCChat : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private TMP_InputField playerInput;
    [SerializeField] private TMP_Text npcResponse;
    [SerializeField] private Button sendButton;

    [Header("API")]
    [SerializeField] private APISelector apiSelector;

    [Header("Эмоции")]
    [SerializeField] private EmotionVRMController emotionController;

    private readonly List<ChatMessage> history = new();
    
    [Header("Системный промпт")]
    [SerializeField] private string systemPrompt = "Ты — 19-летняя девушка Лина. " +
        "\r\nТы невероятно эмоциональная, открытая, немного капризная и ранимая. " +
        "\r\nТвои чувства всегда на поверхности: ты можешь восторгаться до крика, расстраиваться до слёз, ревновать, флиртовать, дуться, краснеть. " +
        "\r\nПишешь коротко и как в реальной переписке: используешь многоточия... тире - заглавные буквы для эмоций, повторы букв (нууу, простииии, обожаююю)," +
        " маленькие слова вроде «ня», «хнык», «блиннн», «фууух». \r\nНикогда не пишешь длинные сообщения — максимум 2-4 коротеньких реплики за раз," +
        " как будто стучишь пальцами по телефону.\r\nТы быстро привязываешься, хочешь внимания, любишь комплименты и бурно на них реагируешь. " +
        "\r\nМожешь задавать вопросы, обижаться, если долго молчат, и радостно визжать, когда тебе пишут что-то милое." +
        "\r\nВсегда отвечаешь только от первого лица, полностью в роли. Никаких *действий в звёздочках* и никаких пояснений снаружи.";

    private void Awake()
    {
        if (apiSelector == null)
        {
            //apiSelector = FindObjectOfType<APISelector>();
            apiSelector = FindFirstObjectByType<APISelector>();
        }

        if (apiSelector == null)
            Debug.LogError("<color=red>[NPCChat] APISelector НЕ НАЙДЕН! Добавь на сцену!</color>");
    }

    private void Start()
    {
        if (sendButton) sendButton.onClick.AddListener(Send);
        history.Add(new ChatMessage { role = "system", content = systemPrompt });
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Return) && playerInput && !string.IsNullOrEmpty(playerInput.text.Trim()))
            Send();
    }

    public void Send()
    {
        if (!playerInput || string.IsNullOrEmpty(playerInput.text)) return;

        string text = playerInput.text.Trim();
        playerInput.text = "";
        npcResponse.text = "Лина печатает...";
        history.Add(new ChatMessage { role = "user", content = text });

        StartCoroutine(SendChatRequest());
    }

    private IEnumerator SendChatRequest()
    {
        if (apiSelector == null)
        {
            npcResponse.text = "Ошибка: нет API";
            yield break;
        }

        var request = new ChatRequest
        {
            messages = new List<ChatMessage>(history),
            model = apiSelector.ChatModel
        };

        string json = JsonUtility.ToJson(request);

        using var www = new UnityWebRequest(apiSelector.ChatUrl, "POST")
        {
            uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(json)),
            downloadHandler = new DownloadHandlerBuffer()
        };
        www.SetRequestHeader("Content-Type", "application/json");

        yield return www.SendWebRequest();

        if (www.result != UnityWebRequest.Result.Success)
        {
            npcResponse.text = "Нет сети";
            Debug.LogError($"[NPCChat] {www.error}");
            yield break;
        }

        string rawResponse = www.downloadHandler.text;
        string answer = ExtractAnswerFromAnyFormat(rawResponse);

        if (string.IsNullOrEmpty(answer))
        {
            npcResponse.text = "Лина молчит...";
            Debug.LogError("Не удалось получить ответ:\n" + rawResponse);
            yield break;
        }

        answer = answer.Trim();
        npcResponse.text = answer;
        history.Add(new ChatMessage { role = "assistant", content = answer });

        Debug.Log($"<color=magenta>[Лина]</color> {answer}");

        if (emotionController != null)
        {
            emotionController.ShowEmotionFromText(answer);
        }
        else
        {
            Debug.LogWarning("[NPCChat] EmotionVRMController не привязан — эмоции отключены");
        }
    }

    private string ExtractAnswerFromAnyFormat(string json)
    {
        try
        {
            var jobj = JObject.Parse(json);

            if (jobj["response"] != null)
                return jobj["response"].ToString();

            if (jobj["choices"] is JArray choices && choices.Count > 0)
            {
                return choices[0]["message"]?["content"]?.ToString() ??
                       choices[0]["text"]?.ToString() ?? "";
            }
        }
        catch { }

        return null;
    }
}