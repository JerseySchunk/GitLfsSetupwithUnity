// --- File: CastleMaterialSet.cs ---
// Unity 6 / C#
// Create the asset via: Assets > Create > MD > Castle Material Set
// Purpose: Central place to define Glass/Wood/Metal/Stone behaviour (HP, impact thresholds, and PhysicsMaterial).

using UnityEngine;

namespace MD.Castle
{
    public enum CastleMaterialKind { Glass, Wood, Metal, Stone }

    [System.Serializable]
    public class MaterialSpec
    {
        [Header("Identity")]
        public CastleMaterialKind kind = CastleMaterialKind.Wood;

        [Header("Physical Characteristics")]
        [Tooltip("Conceptual mass in kilograms used for damage math. Heavier materials resist breaking more.")]
        public float virtualMassKg = 25f;

        [Tooltip("Assign a PhysicsMaterial (Unity 6) for bounciness & friction. NOTE: In older docs this was 'PhysicMaterial'.")]
        public PhysicsMaterial physicsMaterial; // Unity 6 class name

        [Header("Break/Health Tuning")]
        [Tooltip("Hit points before the block breaks.")]
        public float hitPoints = 20f;

        [Tooltip("Minimum impact speed to start counting damage (m/s).")]
        public float minImpactSpeed = 2.0f;

        [Tooltip("Damage multiplier applied to impact energy. Higher = breaks easier.")]
        public float damageScale = 0.02f;

        [Tooltip("How much projectile energy gets drained on impact.")]
        public float projectileDrainScale = 1.0f;

        [Tooltip("If true, any impact above minImpactSpeed breaks this instantly.")]
        public bool breakOnAnyHit = false;

        [Tooltip("If true, removes our collider before this frame ends so the projectile passes through on break (e.g., glass).")]
        public bool passThroughOnBreak = false;
    }

    [CreateAssetMenu(menuName="MD/Castle Material Set", fileName="CastleMaterialSet")]
    public class CastleMaterialSet : ScriptableObject
    {
        public MaterialSpec[] entries = new MaterialSpec[]
        {
            new MaterialSpec { kind = CastleMaterialKind.Glass, virtualMassKg = 5f,  hitPoints = 6f,  minImpactSpeed = 1.0f, damageScale = 0.06f, projectileDrainScale = 0.25f, breakOnAnyHit = false, passThroughOnBreak = true,  physicsMaterial = null },
            new MaterialSpec { kind = CastleMaterialKind.Wood,  virtualMassKg = 20f, hitPoints = 18f, minImpactSpeed = 2.0f, damageScale = 0.03f, projectileDrainScale = 0.6f,  breakOnAnyHit = false, passThroughOnBreak = false, physicsMaterial = null },
            new MaterialSpec { kind = CastleMaterialKind.Metal, virtualMassKg = 80f, hitPoints = 60f, minImpactSpeed = 3.0f, damageScale = 0.01f, projectileDrainScale = 1.25f, breakOnAnyHit = false, passThroughOnBreak = false, physicsMaterial = null },
            new MaterialSpec { kind = CastleMaterialKind.Stone, virtualMassKg = 50f, hitPoints = 40f, minImpactSpeed = 2.5f, damageScale = 0.015f, projectileDrainScale = 1.0f,  breakOnAnyHit = false, passThroughOnBreak = false, physicsMaterial = null },
        };

        public MaterialSpec Get(CastleMaterialKind kind)
        {
            foreach (var e in entries)
                if (e.kind == kind) return e;

            // Default if not found
            return new MaterialSpec { kind = kind };
        }
    }
}
