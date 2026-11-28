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

    Vector3 velocity; // used by SmoothDamp to remember the camera's speed

    // LateUpdate runs after every other script has moved, so the camera never lags a frame behind.
    void LateUpdate()
    {
        if (fighterA == null || fighterB == null) return;

        float midX = (fighterA.position.x + fighterB.position.x) / 2f;
        float gap = Mathf.Abs(fighterA.position.x - fighterB.position.x);

        // The further apart the fighters are, the further back the camera goes
        float distance = Mathf.Clamp(gap + padding, minDistance, maxDistance);
        Vector3 goal = new Vector3(midX, height, -distance);

        // Unscaled time keeps the camera smooth even during the hit stop freeze
        transform.position = Vector3.SmoothDamp(
            transform.position, goal, ref velocity, smoothTime, Mathf.Infinity, Time.unscaledDeltaTime);
    }
}
