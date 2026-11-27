using UnityEngine;
using UnityEngine.UI; // gives us the Image class

// Makes a UI Image act like a health bar. It listens to a Health component,
// so Health never needs to know that a bar exists.
public class HealthBarUI : MonoBehaviour
{
    public Health target;  // whose health to show (drag the Player or Enemy here)
    public Image fill;     // the Image set to "Filled" that shrinks as health drops

    // Start (not Awake) so that Health has already set itself to full health
    void Start()
    {
        if (target == null || fill == null)
        {
            Debug.LogWarning("HealthBarUI on " + name + " is missing its target or fill image.");
            return;
        }
        target.Changed += Refresh;   // call Refresh whenever health changes
        Refresh(target.Normalized);  // show the starting value
    }

    void OnDestroy()
    {
        if (target != null) target.Changed -= Refresh; // stop listening when we are gone
    }

    void Refresh(float normalized)
    {
        fill.fillAmount = normalized; // 1 = full bar, 0 = empty
    }
}
