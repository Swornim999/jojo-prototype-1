using UnityEngine;

// Keeps both fighters in view. The camera sits at the midpoint between them
// and moves back when they are far apart. Put this on the Main Camera.
public class FightCamera : MonoBehaviour
{
    public Transform fighterA;         // drag the Player here
    public Transform fighterB;         // drag the Enemy here

    public float height = 2f;          // how high the camera sits
    public float minDistance = 8f;     // closest the camera gets (fighters close together)
    public float maxDistance = 18f;    // furthest the camera goes (fighters far apart)
    public float padding = 4f;         // extra space around the fighters
    public float smoothTime = 0.15f;   // bigger = smoother but slower camera

    public float shakeTime = 0.22f;    // how long a hit shakes the screen

    [Header("Ultimate close-up")]
    public float ultDistance = 5f;     // how close the camera moves in during a barrage
    public float ultHeight = 1.35f;
    public float ultRumble = 0.035f;   // a constant small shake while the punches fly

    Vector3 velocity; // used by SmoothDamp to remember the camera's speed
    Vector3 steady;   // where the camera would be without any shake
    float shakeLeft, shakeStrength;
    Health healthA, healthB;
    StandSummon standA, standB;
    Fighter bodyA, bodyB;
    float lastA = 1f, lastB = 1f;

    void Start()
    {
        steady = transform.position;
        healthA = fighterA != null ? fighterA.GetComponent<Health>() : null;
        healthB = fighterB != null ? fighterB.GetComponent<Health>() : null;
        if (healthA != null) healthA.Changed += OnHealthA;
        if (healthB != null) healthB.Changed += OnHealthB;
        standA = fighterA != null ? fighterA.GetComponent<StandSummon>() : null;
        standB = fighterB != null ? fighterB.GetComponent<StandSummon>() : null;
        bodyA = fighterA != null ? fighterA.GetComponent<Fighter>() : null;
        bodyB = fighterB != null ? fighterB.GetComponent<Fighter>() : null;
    }

    static void Include(StandSummon stand, ref float left, ref float right)
    {
        if (stand == null || stand.userModel == null) return;
        left = Mathf.Min(left, stand.userModel.position.x);
        right = Mathf.Max(right, stand.userModel.position.x);
    }

    void OnDestroy()
    {
        if (healthA != null) healthA.Changed -= OnHealthA;
        if (healthB != null) healthB.Changed -= OnHealthB;
    }

    void OnHealthA(float now) { Shake(lastA - now); lastA = now; }
    void OnHealthB(float now) { Shake(lastB - now); lastB = now; }

    void Shake(float healthLost)
    {
        float strength = ShakeFor(healthLost);
        if (strength <= 0f) return;
        shakeStrength = strength;
        shakeLeft = shakeTime;
    }

    // How far the camera jolts, in units, for losing this much health (0 to 1 of the bar)
    public static float ShakeFor(float healthLost) => Mathf.Clamp(healthLost * 1.2f, 0f, 0.4f);

    // LateUpdate runs after every other script has moved, so the camera never lags a frame behind.
    void LateUpdate()
    {
        if (fighterA == null || fighterB == null) return;

        // Frame the fighters and also any user who has stepped back behind a Stand
        float left = Mathf.Min(fighterA.position.x, fighterB.position.x);
        float right = Mathf.Max(fighterA.position.x, fighterB.position.x);
        Include(standA, ref left, ref right);
        Include(standB, ref left, ref right);

        float midX = (left + right) / 2f;
        float gap = right - left;

        // The further apart the fighters are, the further back the camera goes
        float distance = Mathf.Clamp(gap + padding, minDistance, maxDistance);
        Vector3 goal = new Vector3(midX, height, -distance);

        // During an ultimate, move in close on the two who are fighting
        bool closeUp = (bodyA != null && bodyA.IsUlting) || (bodyB != null && bodyB.IsUlting);
        if (closeUp)
            goal = new Vector3((fighterA.position.x + fighterB.position.x) / 2f, ultHeight, -ultDistance);

        // Unscaled time keeps the camera smooth even during the hit stop freeze
        steady = Vector3.SmoothDamp(
            steady, goal, ref velocity, smoothTime, Mathf.Infinity, Time.unscaledDeltaTime);

        // The shake is added on top, so it never disturbs the smooth following
        shakeLeft = Mathf.Max(0f, shakeLeft - Time.unscaledDeltaTime);
        Vector3 jolt = shakeLeft > 0f
            ? (Vector3)Random.insideUnitCircle * shakeStrength * (shakeLeft / shakeTime)
            : Vector3.zero;
        if (closeUp && Time.timeScale > 0f) jolt += (Vector3)Random.insideUnitCircle * ultRumble;
        transform.position = steady + jolt;
    }
}
