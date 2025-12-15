using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

public enum APIMode
{
    LocalAPI = 0,   // Чат 
    LMStudio = 1  // Чат через LM Studio
}

public class APISelector : MonoBehaviour
{
    [Header("Переключатель API")]
    public APIMode apiMode = APIMode.LocalAPI;

    [Header("Твоя API (всегда используется для эмоций!)")]
    public string localPort = "8000";
    public string localChatModel = "darkidol";
    public string localEmotionsModel = "cedr";

    [Header("LM Studio (только для чата, если выбран)")]
    public string lmStudioPort = "1234";

    public string ChatUrl => apiMode == APIMode.LocalAPI
        ? $"http://127.0.0.1:{localPort}/chat/completions"
        : $"http://127.0.0.1:{lmStudioPort}/v1/chat/completions";

    public string EmotionsUrl => $"http://127.0.0.1:{localPort}/emotions";

    public string ChatModel => apiMode == APIMode.LocalAPI
        ? localChatModel
        : "lm-studio-model";

    public string EmotionsModel => localEmotionsModel; 

    [ContextMenu("Показать текущие URL")]
    public void ShowUrls()
    {
        Debug.Log($"<color=#00ffaa>[APISelector]</color> Режим: <b>{apiMode}</b>\n" +
                  $"Чат → {ChatUrl}\n" +
                  $"Эмоции → {EmotionsUrl} (модель: {EmotionsModel})\n" +
                  $"Чат-модель: {ChatModel}");
    }

    private void OnValidate() => ShowUrls();
}

#if UNITY_EDITOR
[CustomEditor(typeof(APISelector))]
public class APISelectorEditor : Editor
{
    public override void OnInspectorGUI()
    {
        APISelector sel = (APISelector)target;

        GUILayout.BeginHorizontal("HelpBox");
        GUILayout.FlexibleSpace();
        GUILayout.Label("Режим чата", EditorStyles.boldLabel);
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();

        EditorGUILayout.Space(10);

        EditorGUILayout.BeginHorizontal();

        GUI.backgroundColor = sel.apiMode == APIMode.LocalAPI ? Color.cyan : Color.gray;
        if (GUILayout.Button("API", GUILayout.Height(40)))
            sel.apiMode = APIMode.LocalAPI;

        GUI.backgroundColor = sel.apiMode == APIMode.LMStudio ? Color.magenta : Color.gray;
        if (GUILayout.Button("LM Studio", GUILayout.Height(40)))
            sel.apiMode = APIMode.LMStudio;

        GUI.backgroundColor = Color.white;
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.HelpBox("Эмоции не обрабатываются через LM Studio", MessageType.Info);

        EditorGUILayout.Space(15);

        if (sel.apiMode == APIMode.LMStudio)
            sel.lmStudioPort = EditorGUILayout.TextField("Порт LM Studio", sel.lmStudioPort);
        sel.localPort = EditorGUILayout.TextField("Порт API", sel.localPort);
        sel.localChatModel = EditorGUILayout.TextField("Модель чата", sel.localChatModel);
        sel.localEmotionsModel = EditorGUILayout.TextField("Модель эмоций", sel.localEmotionsModel);


        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("Чат URL:", sel.ChatUrl, EditorStyles.miniLabel);
        EditorGUILayout.LabelField("Эмоции URL:", sel.EmotionsUrl, EditorStyles.miniLabel);

        if (GUI.changed)
        {
            EditorUtility.SetDirty(sel);
            sel.ShowUrls();
        }
    }
}
#endif