using System;
using UnityEngine;

// Keeps track of how much health a fighter has left.
// It also announces changes with an "event", so the health bar can update itself
// without Health needing to know the bar exists (this is the Observer pattern).
public class Health : MonoBehaviour
{
    public int maxHealth = 100;

    public int Current { get; private set; }
    public bool IsDead => Current <= 0;
    public float Normalized => (float)Current / maxHealth; // 0 to 1, handy for bars

    // Anyone can subscribe to this to be told "health changed, here is the new 0 to 1 value"
    public event Action<float> Changed;

    void Awake()
    {
        Current = maxHealth; // start with full health
    }

    public void TakeDamage(int amount)
    {
        Current = Mathf.Max(0, Current - amount); // never go below 0
        Debug.Log(name + " health: " + Current);
        Changed?.Invoke(Normalized);              // tell the listeners
    }

    public void ResetHealth()
    {
        Current = maxHealth;
        Changed?.Invoke(Normalized);
    }
}
