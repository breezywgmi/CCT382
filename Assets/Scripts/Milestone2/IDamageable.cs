using UnityEngine;

/// <summary>Anything the Arcane Burst spell can hurt (practice dummies and guards).</summary>
public interface IDamageable
{
    /// <summary>Returns true if this hit defeated the target.</summary>
    bool TakeHit(float damage, Color hitFlash);
    Vector3 Position { get; }
}
