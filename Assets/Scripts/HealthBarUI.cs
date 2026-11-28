using UnityEngine;
using UnityEngine.UI; // gives us the Image class

// Makes UI Images act like a fighting-game health bar. It listens to a Health component,
// so Health never needs to know that a bar exists.
public class HealthBarUI : MonoBehaviour
{
    public Health target;  // whose health to show (drag the Player or Enemy here)
    public Image fill;     // the Image set to "Filled" that shrinks as health drops
    public Image chip;     // optional: a second Filled Image behind the fill that shows recent damage
    public Text value;     // optional: the health number
    public Text heavy;     // optional: shows how close the heavy attack is to being unlocked
    public RectTransform shakeRoot; // optional: shakes when damage is taken

    [Header("Colours")]
    public Color healthy = new Color(0.25f, 0.85f, 0.35f);
    public Color hurt = new Color(0.98f, 0.76f, 0.15f);
    public Color critical = new Color(0.92f, 0.18f, 0.15f);

    [Header("Feel")]
    public float chipDelay = 0.4f;     // seconds the lost health stays visible before draining
    public float chipSpeed = 0.7f;     // bars per second
    public float shakeTime = 0.2f;
    public float shakeDistance = 9f;

    float shown = 1f;     // current health, 0 to 1
    float chipShown = 1f; // the trailing damage bar, 0 to 1
    float wait, shake;
    Vector2 home;
    Fighter fighter;

    // Start (not Awake) so that Health has already set itself to full health
    void Start()
    {
        if (target == null || fill == null)
        {
            Debug.LogWarning("HealthBarUI on " + name + " is missing its target or fill image.");
            return;
        }
        if (shakeRoot != null) home = shakeRoot.anchoredPosition;

        fighter = target.GetComponent<Fighter>();
        target.Changed += Refresh;   // call Refresh whenever health changes
        shown = chipShown = target.Normalized;
        Draw();
    }

    void OnDestroy()
    {
        if (target != null) target.Changed -= Refresh; // stop listening when we are gone
    }

    void Refresh(float normalized)
    {
        if (normalized < shown) { wait = chipDelay; shake = shakeTime; }
        shown = normalized;
        Draw();
    }

    // Unscaled time keeps the bar moving during the hit stop freeze
    void Update()
    {
        if (target == null || fill == null) return;
        float delta = Time.unscaledDeltaTime;

        wait = Mathf.Max(0f, wait - delta);
        chipShown = NextChip(chipShown, shown, wait, delta, chipSpeed);

        if (shakeRoot != null)
        {
            shake = Mathf.Max(0f, shake - delta);
            Vector2 offset = shake > 0f ? Random.insideUnitCircle * shakeDistance * (shake / shakeTime) : Vector2.zero;
            shakeRoot.anchoredPosition = home + offset;
        }
        Draw();
    }

    void Draw()
    {
        fill.fillAmount = shown; // 1 = full bar, 0 = empty

        Color colour = ColourFor(shown, healthy, hurt, critical);
        // A slow pulse warns that health is nearly gone
        if (shown > 0f && shown <= 0.25f)
            colour = Color.Lerp(colour, Color.white, 0.35f * Mathf.PingPong(Time.unscaledTime * 3f, 1f));
        fill.color = colour;

        if (chip != null) chip.fillAmount = chipShown;
        if (value != null) value.text = Mathf.CeilToInt(shown * target.maxHealth).ToString();
        if (heavy != null && fighter != null)
        {
            heavy.text = HeavyLabel(fighter.HeavyCharge, fighter.lightsForHeavy) + "     "
                         + UltLabel(fighter.UltLights, fighter.lightsForUlt, fighter.UltHeavies, fighter.heaviesForUlt);
            heavy.color = fighter.HeavyReady ? hurt : Color.white;
        }
    }

    // Filled and empty dots count the normal attacks used toward the next heavy attack
    public static string HeavyLabel(int charge, int needed) =>
        charge >= needed
            ? "HEAVY READY!"
            : "HEAVY " + new string('\u25CF', charge) + new string('\u25CB', needed - charge);

    // Progress toward the ultimate: normal attacks, then heavy combos
    public static string UltLabel(int lights, int lightsNeeded, int heavies, int heaviesNeeded) =>
        lights >= lightsNeeded && heavies >= heaviesNeeded
            ? "ULT READY!"
            : "ULT " + lights + "/" + lightsNeeded + " + C " + heavies + "/" + heaviesNeeded;

    // Where the damage bar should be next: it waits, then drains down to the real health.
    public static float NextChip(float chip, float health, float waitLeft, float delta, float speed)
    {
        if (health >= chip) return health; // healed: follow at once
        if (waitLeft > 0f) return chip;
        return Mathf.MoveTowards(chip, health, speed * delta);
    }

    public static Color ColourFor(float normalized, Color healthy, Color hurt, Color critical)
    {
        if (normalized <= 0.25f) return critical;
        if (normalized <= 0.5f) return hurt;
        return healthy;
    }
}
