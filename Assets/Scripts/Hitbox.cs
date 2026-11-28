using System.Collections.Generic;
using UnityEngine;

// Goes on the Hitbox child object (the cube in front of the fighter).
// While the object is switched on, anything it touches can be hit, but only once per punch.
public class Hitbox : MonoBehaviour
{
    public int damage = 10;
    public float knockback = 6f;
    public bool heavyBlow;       // only a heavy blow can stun
    public bool freeze = true;   // the tiny freeze on impact (off for the quick punches of a combo)

    Fighter owner;                                   // the fighter this hitbox belongs to
    readonly HashSet<Fighter> alreadyHit = new HashSet<Fighter>(); // who we already hit this punch

    void Awake()
    {
        owner = GetComponentInParent<Fighter>();
    }

    // Every time the hitbox is switched on for a new punch, forget who we hit before
    void OnEnable()
    {
        alreadyHit.Clear();
    }

    // Unity calls this when another collider enters our trigger area
    void OnTriggerEnter(Collider other)
    {
        Fighter target = other.GetComponentInParent<Fighter>();

        if (target == null) return;              // touched the floor or something else
        if (target == owner) return;             // never hit ourselves
        if (alreadyHit.Contains(target)) return; // one hit per punch only

        alreadyHit.Add(target);
        target.TakeHit(damage, owner.transform.position, knockback, heavyBlow, freeze);
    }
}