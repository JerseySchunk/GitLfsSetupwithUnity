using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Projectile : MonoBehaviour
{
    const int LOOKBACK_COUNT = 10;
    static readonly List<Projectile> PROJECTILES = new();

    [Header("Debug")]
    public bool debug = false;

    [Header("Projectile Settings")]
    [Tooltip("Total energy available for breaking through materials.")]
    public float penetrationPower = 100f;

    [Tooltip("Minimum speed before the projectile is considered stopped.")]
    public float minBounceVelocity = 0.2f;

    [Header("Runtime State (read-only)")]
    [SerializeField] private bool _awake = true;
    public bool awake { get => _awake; private set => _awake = value; }

    public Vector3 PreCollisionVelocity { get; private set; }

    private Vector3 prevPos;
    private readonly List<float> deltas = new();
    private Rigidbody rigid;
    public Rigidbody Rigid => rigid;

    private float lifetime = 0f;
    private const float MAX_LIFETIME = 8f;

    private float postImpactSleepCooldown = 0f;
    private const float SLEEP_COOLDOWN_TIME = 0.15f;

    private const float RECOVERY_SPEED = 3f;
    private const float RECOVERY_THRESHOLD = 0.25f;

    // Energy baseline so drain affects velocity proportionally
    private float startingPenetrationPower;

    void Awake()
    {
        rigid = GetComponent<Rigidbody>();

        // Enforce correct RB settings
        rigid.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        // Prevent freezing X axis (for horizontal motion)
        var wanted = RigidbodyConstraints.FreezePositionZ
                   | RigidbodyConstraints.FreezeRotationX
                   | RigidbodyConstraints.FreezeRotationY;

        if ((rigid.constraints & RigidbodyConstraints.FreezePositionX) != 0)
        {
            Debug.LogWarning("[Projectile] FreezePositionX was set; clearing it to keep horizontal motion.");
            rigid.constraints &= ~RigidbodyConstraints.FreezePositionX;
        }

        rigid.constraints |= wanted;

        if (minBounceVelocity > 0.2f) minBounceVelocity = 0.2f;

        // Low-friction, no-bounce material on projectile (Unity 6 PhysicsMaterial)
        var mat = new PhysicsMaterial
        {
            bounciness = 0f,
            dynamicFriction = 0.01f,
            staticFriction  = 0.01f,
            frictionCombine = PhysicsMaterialCombine.Minimum,
            bounceCombine   = PhysicsMaterialCombine.Minimum
        };
        foreach (var c in GetComponentsInChildren<Collider>(true)) c.material = mat;
    }

    void Start()
    {
        awake = true;
        prevPos = transform.position;
        deltas.Add(1000);
        PROJECTILES.Add(this);
        PreCollisionVelocity = rigid.linearVelocity;

        startingPenetrationPower = penetrationPower;

        if (debug) Debug.Log($"[Projectile:{name}] start power={penetrationPower:F2}");
    }

    void FixedUpdate()
    {
        if (rigid == null) return;

        // Pre-collision snapshot (used by CastlePart + our own recovery)
        PreCollisionVelocity = rigid.linearVelocity;
        if (debug) Debug.Log($"[Projectile:{name}] preV={PreCollisionVelocity.magnitude:F3}");

        if (postImpactSleepCooldown > 0f)
            postImpactSleepCooldown -= Time.fixedDeltaTime;

        if (rigid.isKinematic || !awake) return;

        // Motion tracking
        Vector3 deltaV3 = transform.position - prevPos;
        deltas.Add(deltaV3.magnitude);
        prevPos = transform.position;
        while (deltas.Count > LOOKBACK_COUNT) deltas.RemoveAt(0);

        float maxDelta = 0f;
        foreach (float f in deltas) if (f > maxDelta) maxDelta = f;

        bool slowNow = rigid.linearVelocity.magnitude < (minBounceVelocity * 0.25f);
        bool trulyStopped = (postImpactSleepCooldown <= 0f) && slowNow && (maxDelta <= Physics.sleepThreshold * 0.5f);

        if (trulyStopped)
        {
            awake = false;
            rigid.Sleep();
            if (debug) Debug.Log($"[Projectile:{name}] slept.");
            if (FollowCam.POI == gameObject) FollowCam.POI = null;
        }

        // Lifetime cleanup
        lifetime += Time.deltaTime;
        if (lifetime >= MAX_LIFETIME)
        {
            if (FollowCam.POI == gameObject) FollowCam.POI = null;
            Destroy(gameObject, 1f);
        }
    }

    void OnCollisionEnter(Collision _)
    {
        postImpactSleepCooldown = SLEEP_COOLDOWN_TIME;
        if (debug) Debug.Log($"[Projectile:{name}] OnCollisionEnter cooldown reset");
    }

    void OnCollisionStay(Collision _)
    {
        if (!awake || rigid == null) return;

        // If solver has zeroed velocity against a kinematic collider, nudge along pre-impact direction
        if (rigid.linearVelocity.magnitude < RECOVERY_THRESHOLD)
        {
            Vector3 dir = PreCollisionVelocity.sqrMagnitude > 1e-6f
                          ? PreCollisionVelocity.normalized
                          : transform.right; // fallback axis
            if (debug) Debug.Log($"[Projectile:{name}] Recovery kick preMag={rigid.linearVelocity.magnitude:F3} -> {RECOVERY_SPEED:F3}");
            rigid.linearVelocity = dir * RECOVERY_SPEED;
        }
    }

    void OnDestroy() => PROJECTILES.Remove(this);

    public static void DESTROY_PROJECTILES()
    {
        foreach (var p in PROJECTILES) if (p != null) Destroy(p.gameObject);
        PROJECTILES.Clear();
    }

    // Energy loss now affects velocity + logs
    public void DrainEnergy(float amount)
    {
        float prevPower = penetrationPower;
        Vector3 vBefore = rigid ? rigid.linearVelocity : Vector3.zero;

        penetrationPower = Mathf.Max(0, penetrationPower - amount);

        if (debug)
        {
            Debug.Log($"[Projectile:{name}] DrainEnergy amt={amount:F3} power {prevPower:F2}->{penetrationPower:F2} vBefore={vBefore.magnitude:F3}");
        }

        if (startingPenetrationPower > 0 && rigid != null)
        {
            float powerRatio = Mathf.Clamp01(penetrationPower / startingPenetrationPower);
            float slowdown = Mathf.Lerp(1f, 0.3f, 1f - powerRatio); // more drain => lower ratio => more slow
            rigid.linearVelocity *= slowdown;

            if (penetrationPower <= 0.01f)
                rigid.linearVelocity = Vector3.zero;

            if (debug)
            {
                Debug.Log($"[Projectile:{name}] slowdown={slowdown:F3} vAfter={rigid.linearVelocity.magnitude:F3}");
            }
        }
    }
}
