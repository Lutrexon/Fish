using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
internal static class ApplyPirataOneTitle
{
    static ApplyPirataOneTitle()
    {
        EditorApplication.delayCall += Apply;
    }

    private static void Apply()
    {
        const string fontPath = "Assets/Fonts/PirataOne-Regular.ttf";
        Font font = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
        if (font == null)
            return;

        TextMeshProUGUI title = null;
        foreach (TextMeshProUGUI candidate in Resources.FindObjectsOfTypeAll<TextMeshProUGUI>())
        {
            if (candidate.gameObject.scene.IsValid() && candidate.text.Contains("REEL THE DEAL"))
            {
                title = candidate;
                break;
            }
        }

        if (title == null || title.transform.Find("Pirata One Title") != null)
            return;

        GameObject titleObject = new GameObject("Pirata One Title", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        titleObject.transform.SetParent(title.transform, false);
        RectTransform titleRect = titleObject.GetComponent<RectTransform>();
        titleRect.anchorMin = Vector2.zero;
        titleRect.anchorMax = Vector2.one;
        titleRect.offsetMin = Vector2.zero;
        titleRect.offsetMax = Vector2.zero;
        Text legacyText = titleObject.GetComponent<Text>();
        legacyText.text = "REEL THE DEAL";
        legacyText.font = font;
        legacyText.fontSize = 31;
        legacyText.fontStyle = FontStyle.Normal;
        legacyText.color = new Color32(247, 224, 172, 255);
        legacyText.alignment = TextAnchor.MiddleCenter;
        legacyText.horizontalOverflow = HorizontalWrapMode.Wrap;
        legacyText.verticalOverflow = VerticalWrapMode.Overflow;
        legacyText.raycastTarget = false;
        legacyText.supportRichText = false;

        UnityEngine.UI.Outline outline = titleObject.AddComponent<UnityEngine.UI.Outline>();
        outline.effectColor = new Color32(22, 46, 52, 255);
        outline.effectDistance = new Vector2(2.5f, -2.5f);
        outline.useGraphicAlpha = true;

        Shadow shadow = titleObject.AddComponent<Shadow>();
        shadow.effectColor = new Color32(12, 27, 34, 190);
        shadow.effectDistance = new Vector2(4, -5);
        shadow.useGraphicAlpha = true;

        title.enabled = false;
        AssetDatabase.DeleteAsset("Assets/Fonts/PirataOne SDF.asset");
        EditorSceneManager.MarkSceneDirty(title.gameObject.scene);
        EditorSceneManager.SaveScene(title.gameObject.scene);
        Debug.Log("Applied Pirata One to the MainMenu title.");
    }
}
