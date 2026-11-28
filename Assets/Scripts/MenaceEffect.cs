using System.Collections;
using UnityEngine;

// Manga-style menace: sound-effect letters drift up around a fighter when the Stand appears.
// Put this on the fighter, next to StandSummon.
[RequireComponent(typeof(StandSummon))]
public class MenaceEffect : MonoBehaviour
{
    public Color colour = new Color(0.55f, 0.3f, 1f);
    public int letters = 6;
    public float lifetime = 1.4f;
    public float rise = 0.9f;        // units each letter floats upward

    const string Letter = "ゴ";  // the Japanese "go" of a rumbling sound effect

    StandSummon stand;

    void Awake()
    {
        stand = GetComponent<StandSummon>();
        stand.Toggled += OnToggled;
    }

    void OnDestroy()
    {
        if (stand != null) stand.Toggled -= OnToggled;
    }

    void OnToggled(bool isOut)
    {
        if (!isOut) return;
        for (int i = 0; i < letters; i++) StartCoroutine(Float(i));
    }

    // Fades in over the first quarter, holds, then fades out over the last third
    public static float AlphaAt(float progress) =>
        Mathf.Clamp01(Mathf.Min(progress / 0.25f, (1f - progress) / 0.35f));

    IEnumerator Float(int index)
    {
        yield return new WaitForSeconds(index * 0.09f); // the letters arrive one after another

        var go = new GameObject("Menace");
        var text = go.AddComponent<TextMesh>();
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.font = font;
        text.text = Letter;
        text.fontSize = 90;
        text.fontStyle = FontStyle.Bold;
        text.anchor = TextAnchor.MiddleCenter;
        text.characterSize = Random.Range(0.045f, 0.07f);
        go.GetComponent<MeshRenderer>().sharedMaterial = font.material;

        // Alternate left and right of the fighter, getting higher each time
        float side = index % 2 == 0 ? -1f : 1f;
        Vector3 start = transform.position + new Vector3(side * Random.Range(0.8f, 1.4f), -0.3f + index * 0.3f, -0.4f);
        go.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(-18f, 18f));

        for (float age = 0f; age < lifetime; age += Time.deltaTime)
        {
            float progress = age / lifetime;
            Vector3 jitter = (Vector3)Random.insideUnitCircle * 0.025f; // the rumbling shiver
            go.transform.position = start + Vector3.up * (rise * progress) + jitter;
            text.color = new Color(colour.r, colour.g, colour.b, AlphaAt(progress));
            yield return null;
        }
        Destroy(go);
    }
}
