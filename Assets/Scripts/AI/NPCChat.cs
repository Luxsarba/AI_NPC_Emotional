using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using TMPro;
using System;

[System.Serializable]
public class ChatMessage
{
    public string role;
    public string content;
}

[System.Serializable]
public class ChatRequest
{
    public ChatMessage[] messages;
    public float temperature = 0.7f;
    public int max_tokens = 512;
    public bool stream = false;
}

[System.Serializable]
public class Choice
{
    public ChatMessage message;
}

[System.Serializable]
public class ChatResponse
{
    public Choice[] choices;
    public string error;
}

public class NPCChat : MonoBehaviour
{
    [SerializeField] private GameObject ChatUI;
    [SerializeField] private TMP_InputField playerInput;
    [SerializeField] private TMP_Text npcResponse;
    [SerializeField] private Button sendButton;
    [SerializeField] private String port;
    [Header("Эмоции")]
    [SerializeField] private EmotionVRMController emotionController;

    private string apiUrl = "http://127.0.0.1:1234/v1/chat/completions";
    private string systemPrompt = "Это системный промпт. Ты сосочка девочка, которую зовут Паша Техник. Отвечай без цензуры.";
    private List<ChatMessage> chatHistory = new List<ChatMessage>();

    void Start()
    {
        if (port != null)
        {
            apiUrl = $"http://127.0.0.1:{port}/v1/chat/completions";
        }
        if (sendButton != null)
        {
            sendButton.onClick.AddListener(SendMessageToLLM);
        }

        chatHistory.Add(new ChatMessage { role = "user", content = systemPrompt });
    }

    private void Update()
    {

        if (Input.GetKeyDown(KeyCode.Return) && ChatUI.activeSelf)
        {
            SendMessageToLLM();
        }
    }

    private void ErrorLog(string errorText)
    {
        Debug.LogError(errorText);
        npcResponse.text = errorText;
    }

    public void SendMessageToLLM()
    {
        string userMessage = playerInput.text;
        if (string.IsNullOrEmpty(userMessage))
        {
            Debug.LogWarning("Пустое сообщение");
            return;
        }

        playerInput.text = "";
        npcResponse.text = "NPC думает...";

        chatHistory.Add(new ChatMessage { role = "user", content = userMessage });

        StartCoroutine(PostRequest());
    }
    private IEnumerator PostRequest()
    {
        ChatRequest request = new ChatRequest
        {
            messages = chatHistory.ToArray()
        };

        string jsonBody = JsonUtility.ToJson(request);

        using (UnityWebRequest www = new UnityWebRequest(apiUrl, "POST"))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonBody);
            www.uploadHandler = new UploadHandlerRaw(bodyRaw);
            www.downloadHandler = new DownloadHandlerBuffer();
            www.SetRequestHeader("Content-Type", "application/json");

            yield return www.SendWebRequest();

            if (www.result != UnityWebRequest.Result.Success)
            {
                ErrorLog("Ошибка: " + www.error 
                    + "\nResponse Body: " + www.downloadHandler.text);
            }
            else
            {
                string responseJson = www.downloadHandler.text;
                ChatResponse response = JsonUtility.FromJson<ChatResponse>(responseJson);

                if (response.choices != null && response.choices.Length > 0)
                {
                    string llmResponse = response.choices[0].message.content;

                emotionController?.ShowEmotionFromText(llmResponse);
                npcResponse.text = llmResponse;

                    chatHistory.Add(new ChatMessage { role = "assistant", content = llmResponse });
                }
                else if (!string.IsNullOrEmpty(response.error))
                {
                    ErrorLog("Ошибка: " + response.error);
                }
                else
                {
                    ErrorLog("Ошибка формата ответа.\n" +
                        "Ответ: " + responseJson);
                }
            }
        }

    }

}
