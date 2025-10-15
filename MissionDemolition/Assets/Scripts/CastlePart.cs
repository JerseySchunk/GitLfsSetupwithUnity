// Attach to each castle block (Glass / Wood / Metal / Stone).
// Blocks do not move (rigidbody is optional & frozen). They break ("disappear") when struck hard enough.
using UnityEngine;
using MD.Castle;

[DisallowMultipleComponent]
[RequireComponent(typeof(Collider))]
public class CastlePart : MonoBehaviour
{
    [Header("Debug")]
    public bool debug = false;

    [Header("Material & Config")]
    public CastleMaterialKind kind = CastleMaterialKind.Wood;
    public CastleMaterialSet materialSet;

    [Header("Optional Per-Block Overrides (negative = use material defaults)")]
    public float overrideHitPoints = -1f;
    public float overrideMinImpactSpeed = -1f;
    public float overrideDamageScale = -1f;
    public float overrideProjectileDrainScale = -1f;
    public float overrideVirtualMassKg = -1f;
    public bool  useOverrideBreakOnAnyHit = false;
    public bool  overrideBreakOnAnyHit = false;
    public bool  useOverridePassThroughOnBreak = false;
    public bool  overridePassThroughOnBreak = false;
    public PhysicsMaterial overridePhysicsMaterial; // Unity 6 type

    [Header("Scoring")]
    [Tooltip("Points awarded when this block is destroyed. If < 0, defaults by material kind.")]
    public int overridePoints = -1;

    [Header("Runtime (read-only)")]
    [SerializeField] private float _hp;
    [SerializeField] private bool  _broken;

    // Cached spec
    private float minImpactSpeed;
    private float damageScale;
    private float projectileDrainScale;
    private float virtualMassKg;
    private bool  breakOnAnyHit;
    private bool  passThroughOnBreak;

    private Collider _col;
    private Renderer[] _renders;

    // Momentum capture for break-through / bounce
    private Vector3 _lastIncomingDir = Vector3.right;
    private float   _lastIncomingSpeed = 0f;
    private Vector3 _lastContactNormal = Vector3.up;

    // Physics material params we’ll use when bouncing
    private float _blockBounciness = 0f;

    void Awake()
    {
        _col = GetComponent<Collider>();
        _renders = GetComponentsInChildren<Renderer>(true);

        EnsureImmovable();
        LoadSpecs();
        ApplyPhysicsMaterial();
    }

    private void EnsureImmovable()
    {
        // Keep the object from moving like brick-breaker bricks, but allow collision callbacks.
        var rb = GetComponent<Rigidbody>();
        if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        rb.constraints = RigidbodyConstraints.FreezeAll;
    }

    private void LoadSpecs()
    {
        var spec = materialSet ? materialSet.Get(kind) : new MaterialSpec { kind = kind };

        float hp = (overrideHitPoints >= 0f) ? overrideHitPoints : (spec.hitPoints > 0f ? spec.hitPoints : 20f);
        _hp = hp;

        minImpactSpeed       = (overrideMinImpactSpeed >= 0f) ? overrideMinImpactSpeed : (spec.minImpactSpeed  > 0f ? spec.minImpactSpeed  : 2.0f);
        damageScale          = (overrideDamageScale    >= 0f) ? overrideDamageScale    : (spec.damageScale     > 0f ? spec.damageScale     : 0.02f);
        projectileDrainScale = (overrideProjectileDrainScale >= 0f) ? overrideProjectileDrainScale : (spec.projectileDrainScale > 0f ? spec.projectileDrainScale : 1.0f);
        virtualMassKg        = (overrideVirtualMassKg  >= 0f) ? overrideVirtualMassKg  : (spec.virtualMassKg   > 0f ? spec.virtualMassKg   : 25f);
        breakOnAnyHit        = useOverrideBreakOnAnyHit ? overrideBreakOnAnyHit : spec.breakOnAnyHit;
        passThroughOnBreak   = useOverridePassThroughOnBreak ? overridePassThroughOnBreak : spec.passThroughOnBreak;
    }

    private void ApplyPhysicsMaterial()
    {
        var phys = overridePhysicsMaterial ? overridePhysicsMaterial
                                           : (materialSet ? materialSet.Get(kind).physicsMaterial : null);
        _blockBounciness = phys != null ? phys.bounciness : 0f;

        if (phys == null) return;
        foreach (var c in GetComponentsInChildren<Collider>(true)) c.material = phys;
    }

    void OnCollisionEnter(Collision collision)
    {
        if (_broken) return;

        var proj = collision.collider.GetComponentInParent<Projectile>();

        // Capture incoming direction/speed BEFORE any early returns
        if (proj != null && proj.PreCollisionVelocity.sqrMagnitude > 1e-6f)
        {
            _lastIncomingDir = proj.PreCollisionVelocity.normalized;
            _lastIncomingSpeed = proj.PreCollisionVelocity.magnitude;
        }
        else
        {
            Vector3 rel = collision.relativeVelocity;
            _lastIncomingDir = (rel.sqrMagnitude > 1e-6f) ? (-rel.normalized) : (proj ? proj.transform.right : transform.right);
            _lastIncomingSpeed = rel.magnitude;
        }

        // Capture contact normal for bounce logic if we don't pass through
        if (collision.contactCount > 0)
            _lastContactNormal = collision.GetContact(0).normal;
        else
            _lastContactNormal = -_lastIncomingDir; // fallback

        float v = collision.relativeVelocity.magnitude;
        if (debug)
        {
            Debug.Log($"[CastlePart:{name}] Hit by {(proj?proj.name:collision.collider.name)} kind={kind} v={v:F3} minV={minImpactSpeed:F3} hp={_hp:F2}");
        }

        if (v < Mathf.Max(0.01f, minImpactSpeed)) return;

        // Impact energy from the projectile
        float mProj = 1f;
        if (proj != null && proj.TryGetComponent<Rigidbody>(out var prb)) mProj = Mathf.Max(0.01f, prb.mass);
        float impactEnergy = 0.5f * mProj * v * v; // J-ish units

        // Heavier materials resist breakage: scale damage down by (1 + virtualMassKg * k)
        const float MASS_EFFECT_K = 0.02f; // tuned feel: 50kg -> ~50% damage
        float massResistance = 1f + Mathf.Max(0f, virtualMassKg) * MASS_EFFECT_K;

        float damageToBlock = (impactEnergy * Mathf.Max(0f, damageScale)) / massResistance;

        // Drain projectile energy
        float drain = damageToBlock * Mathf.Max(0f, projectileDrainScale);
        if (proj != null) proj.DrainEnergy(drain);

        if (debug)
        {
            Debug.Log($"[CastlePart:{name}] dmg={damageToBlock:F2} drain={drain:F2} scale={damageScale} virtKg={virtualMassKg} hpBefore={_hp:F2} breakOnAnyHit={breakOnAnyHit}");
        }

        bool shouldBreak = breakOnAnyHit || (damageToBlock >= _hp);
        if (shouldBreak)
        {
            Break(proj);
            return;
        }

        _hp -= damageToBlock;
        if (debug) Debug.Log($"[CastlePart:{name}] Survived. hpAfter={_hp:F2}");
        if (_hp <= 0f) Break(proj);
    }

    private void Break(Projectile proj)
    {
        if (_broken) return;
        _broken = true;

        if (debug) Debug.Log($"[CastlePart:{name}] BREAK! kind={kind} passThrough={passThroughOnBreak}");

        // --- SCORING: award points once on break ---
        MissionDemolition.ADD_SCORE(ResolvePoints());

        // If glass-like pass-through, ALWAYS push the projectile forward along its incoming direction
        if (passThroughOnBreak && proj != null && proj.Rigid != null)
        {
            var prb = proj.Rigid;

            // Keep near-original momentum; guarantee a minimum kick to overcome solver damping
            float minKick = 6f; // tune 6–10 to taste
            float targetSpeed = Mathf.Max(prb.linearVelocity.magnitude, _lastIncomingSpeed * 0.95f, minKick);

            prb.linearVelocity = _lastIncomingDir * targetSpeed;

            if (debug) Debug.Log($"[CastlePart:{name}] Break-nudge applied. dir={_lastIncomingDir}, targetV={targetSpeed:F2}");
        }
        else if (!passThroughOnBreak && proj != null && proj.Rigid != null)
        {
            // BOUNCE path: reflect velocity off the contact normal; use physics bounciness to set speed
            var prb = proj.Rigid;
            prb.position += _lastContactNormal * 0.02f; // push out of penetration

            float elastic = Mathf.Max(0.25f, _blockBounciness); // at least some bounce
            float minBounce = 3f;
            float targetSpeed = Mathf.Max(minBounce, _lastIncomingSpeed * Mathf.Lerp(0.35f, 1.0f, elastic));
            Vector3 reflected = Vector3.Reflect(_lastIncomingDir, _lastContactNormal).normalized;
            prb.linearVelocity = reflected * targetSpeed;

            if (debug) Debug.Log($"[CastlePart:{name}] Break-bounce. normal={_lastContactNormal}, elastic={elastic:F2}, targetV={targetSpeed:F2}");
        }

        // Toggle collider only for pass-through; keep it for bounce so we actually rebound
        if (passThroughOnBreak && _col != null) _col.enabled = false;

        // Hide visuals immediately
        if (_renders != null)
            foreach (var r in _renders) if (r != null) r.enabled = false;

        // Finally destroy the block (tiny delay helps physics & trails settle)
        Destroy(gameObject, 0.03f);
    }

    private int ResolvePoints()
    {
        if (overridePoints >= 0) return overridePoints;

        // Reasonable defaults by material kind
        switch (kind)
        {
            case CastleMaterialKind.Glass: return 25;
            case CastleMaterialKind.Wood:  return 50;
            case CastleMaterialKind.Stone: return 75;
            case CastleMaterialKind.Metal: return 100;
            default:                       return 50;
        }
    }
}
