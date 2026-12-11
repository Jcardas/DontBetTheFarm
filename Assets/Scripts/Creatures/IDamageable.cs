using UnityEngine;

// Anything a creature can fight: other creatures and farm buildings.
/// <summary>
/// Common combat contract for entities that can be targeted and damaged.
/// Creature, Buildable, and UFO implementations expose a body collider and their current state through this interface.
/// </summary>
public interface IDamageable
{
    Collider Body { get; }
    bool Down { get; }
    Vector3 Position { get; }
    void TakeDamage(int amount);
}
