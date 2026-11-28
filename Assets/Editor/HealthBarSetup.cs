using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Menu command that builds the two health bars in the open scene. Safe to run again.
// Each bar sits in its own top corner and empties toward the middle of the screen.
public static class HealthBarSetup
{
    const float Width = 720f, Height = 42f, Border = 5f;

    [MenuItem("Jojolion/Setup Health Bars")]
    public static void Run()
    {
        if (EditorApplication.isPlaying) { Debug.LogError("Stop Play mode first."); return; }

        var bars = Object.FindObjectsByType<HealthBarUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (bars.Length == 0) { Debug.LogError("No HealthBarUI found in the open scene."); return; }

        var canvas = bars[0].GetComponentInParent<Canvas>(true).rootCanvas;

        // Scale the UI with the window, so the bars look the same at every resolution
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var match = Object.FindFirstObjectByType<MatchManager>();
        if (match != null && match.resultText != null)
        {
            Place(match.resultText.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000f, 240f));
            match.resultText.fontSize = 64;
            match.resultText.alignment = TextAnchor.MiddleCenter;
            EditorUtility.SetDirty(match.resultText);
        }

        var sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        var flat = FlatSprite();
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        foreach (var old in bars)
        {
            Health target = old.target;
            if (target == null) continue;
            bool isEnemy = target.GetComponent<DummyAIInput>() != null;
            string side = isEnemy ? "Enemy" : "Player";
            Object.DestroyImmediate(old.gameObject);

            var corner = new Vector2(isEnemy ? 1f : 0f, 1f);
            var root = NewRect(side + "Bar", canvas.transform);
            Place(root, corner, new Vector2(isEnemy ? -48f : 48f, -78f), new Vector2(Width, Height));

            var frame = NewImage("Frame", root, sprite, new Color(0.95f, 0.8f, 0.35f));
            Stretch(frame.rectTransform, -Border);
            var back = NewImage("Back", root, sprite, new Color(0.08f, 0.05f, 0.1f));
            Stretch(back.rectTransform, 0f);

            var chip = NewFill("Chip", root, flat, new Color(1f, 0.93f, 0.85f), isEnemy);
            var fill = NewFill("Fill", root, flat, Color.green, isEnemy);

            var label = NewText("Name", root, font, side.ToUpper(), 38,
                                isEnemy ? TextAnchor.LowerRight : TextAnchor.LowerLeft);
            Place(label.rectTransform, corner, new Vector2(0f, 52f), new Vector2(Width, 48f));

            var value = NewText("Value", root, font, target.maxHealth.ToString(), 28,
                                isEnemy ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);
            Stretch(value.rectTransform, 14f);

            var heavy = NewText("Heavy", root, font, "HEAVY", 28,
                                isEnemy ? TextAnchor.UpperRight : TextAnchor.UpperLeft);
            Place(heavy.rectTransform, corner, new Vector2(0f, -Height - 8f), new Vector2(Width, 36f));

            var bar = root.gameObject.AddComponent<HealthBarUI>();
            bar.heavy = heavy;
            bar.target = target;
            bar.fill = fill;
            bar.chip = chip;
            bar.value = value;
            bar.shakeRoot = root;
        }

        var scene = canvas.gameObject.scene;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Health bar setup finished.");
    }

    // A plain white square: the built-in sprites have soft edges that smear when a bar is filled
    static Sprite FlatSprite()
    {
        const string path = "Assets/UI/BarWhite.png";
        if (!System.IO.File.Exists(path))
        {
            System.IO.Directory.CreateDirectory("Assets/UI");
            var texture = new Texture2D(4, 4);
            texture.SetPixels32(Enumerable.Repeat(new Color32(255, 255, 255, 255), 16).ToArray());
            System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer };
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static Image NewImage(string name, Transform parent, Sprite sprite, Color colour)
    {
        var image = NewRect(name, parent).gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.type = Image.Type.Sliced;
        image.color = colour;
        image.raycastTarget = false;
        return image;
    }

    static Image NewFill(string name, Transform parent, Sprite sprite, Color colour, bool fromRight)
    {
        var image = NewImage(name, parent, sprite, colour);
        image.type = Image.Type.Filled; // a Filled image needs a sprite, or fillAmount does nothing
        image.fillMethod = Image.FillMethod.Horizontal;
        image.fillOrigin = (int)(fromRight ? Image.OriginHorizontal.Right : Image.OriginHorizontal.Left);
        Stretch(image.rectTransform, 0f);
        return image;
    }

    static Text NewText(string name, Transform parent, Font font, string content, int size, TextAnchor anchor)
    {
        var text = NewRect(name, parent).gameObject.AddComponent<Text>();
        text.font = font;
        text.text = content;
        text.fontSize = size;
        text.fontStyle = FontStyle.BoldAndItalic;
        text.alignment = anchor;
        text.color = Color.white;
        text.raycastTarget = false;
        var outline = text.gameObject.AddComponent<Outline>();
        outline.effectColor = Color.black;
        outline.effectDistance = new Vector2(2f, -2f);
        return text;
    }

    static void Place(RectTransform rect, Vector2 corner, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = corner;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    static void Stretch(RectTransform rect, float inset)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(inset, Mathf.Min(inset, 0f));
        rect.offsetMax = new Vector2(-inset, -Mathf.Min(inset, 0f));
    }
}
