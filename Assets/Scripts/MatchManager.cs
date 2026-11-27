using UnityEngine;
using UnityEngine.SceneManagement; // lets us reload the scene
using UnityEngine.InputSystem;     // lets us read the R key
using UnityEngine.UI;              // the Legacy Text component

// Watches both fighters. When one is defeated it shows a result message,
// and pressing R restarts the fight.
public class MatchManager : MonoBehaviour
{
    public Fighter player;   // drag the Player here
    public Fighter enemy;    // drag the Enemy here
    public Text resultText;  // drag the ResultText object here

    bool matchOver;

    void Start()
    {
        resultText.gameObject.SetActive(false); // hide the message at the start

        // Fighter announces "Defeated" when its health reaches 0. We listen for it here.
        player.Defeated += OnDefeated;
        enemy.Defeated += OnDefeated;
    }

    void OnDestroy()
    {
        // Stop listening when this object is destroyed (good habit)
        if (player != null) player.Defeated -= OnDefeated;
        if (enemy != null) enemy.Defeated -= OnDefeated;
    }

    // "loser" is whichever fighter just ran out of health
    void OnDefeated(Fighter loser)
    {
        if (matchOver) return; // only the first defeat counts
        matchOver = true;
        resultText.gameObject.SetActive(true);
        resultText.text = (loser == player ? "YOU LOSE" : "YOU WIN") + "\nPress R to restart";
    }

    void Update()
    {
        if (!matchOver) return;

        Keyboard kb = Keyboard.current;
        if (kb != null && kb.rKey.wasPressedThisFrame)
        {
            // Reload the current scene, which resets everything
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }
}