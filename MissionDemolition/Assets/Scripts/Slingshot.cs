using UnityEngine;
using System.Collections.Generic;

public class Slingshot : MonoBehaviour
{
    [Header("Inscribed")]
    public GameObject projectilePrefab;      // Assign in Inspector
    public GameObject projLinePrefab;        // ProjectileLine prefab
    public float velocityMult = 15f;         // Launch speed multiplier

    [Header("Dynamic")]
    private GameObject launchPoint;          // The glowing point (with light)
    private GameObject projectile;           // Current projectile instance
    private Rigidbody projRB;                // Projectile Rigidbody
    private bool aimingMode;                 // True while dragging

    // --- Rubber bands ---
    private LineRenderer leftBand, rightBand;
    private Transform leftArm, rightArm;

    void Awake() {
        // Find slingshot parts
        Transform launchPointTrans = transform.Find("LaunchPoint");
        launchPoint = launchPointTrans.gameObject;
        launchPoint.SetActive(false);

        leftArm  = transform.Find("LeftArm");
        rightArm = transform.Find("RightArm");

        // Find LineRenderers on the child band objects
        leftBand  = transform.Find("LeftBand").GetComponent<LineRenderer>();
        rightBand = transform.Find("RightBand").GetComponent<LineRenderer>();

        leftBand.enabled = false;
        rightBand.enabled = false;
    }

    void OnMouseEnter() {
        launchPoint.SetActive(true);
    }

    void OnMouseExit() {
        if (!aimingMode)
            launchPoint.SetActive(false);
    }

    void OnMouseDown() {
        MissionDemolition md = FindObjectOfType<MissionDemolition>();

        // 🔒 Prevent firing if not allowed
        if (md == null) return;
        if (!md || !CanShoot(md)) return;

        // Start aiming
        aimingMode = true;

        // Instantiate projectile at LaunchPoint
        projectile = Instantiate(projectilePrefab);
        projectile.transform.position = launchPoint.transform.position;

        projRB = projectile.GetComponent<Rigidbody>();
        projRB.isKinematic = true;   // So it won't move while dragging

        // Show rubber bands
        leftBand.enabled = true;
        rightBand.enabled = true;
    }

    void Update() {
        if (!aimingMode) return;

        // Convert mouse position to 3D world space
        Vector3 mousePos2D = Input.mousePosition;
        mousePos2D.z = -Camera.main.transform.position.z;
        Vector3 mousePos3D = Camera.main.ScreenToWorldPoint(mousePos2D);

        // Calculate drag vector
        Vector3 mouseDelta = mousePos3D - launchPoint.transform.position;

        // Limit stretch distance (within collider radius)
        float maxMag = GetComponent<SphereCollider>().radius;
        if (mouseDelta.magnitude > maxMag) {
            mouseDelta.Normalize();
            mouseDelta *= maxMag;
        }

        // Move projectile with mouse drag
        Vector3 projPos = launchPoint.transform.position + mouseDelta;
        projectile.transform.position = projPos;

        // Update both rubber band lines
        leftBand.SetPosition(0, leftArm.position);
        leftBand.SetPosition(1, projectile.transform.position);

        rightBand.SetPosition(0, rightArm.position);
        rightBand.SetPosition(1, projectile.transform.position);

        // Fire on release
        if (Input.GetMouseButtonUp(0)) {
            aimingMode = false;
            projRB.isKinematic = false;
            projRB.useGravity = true;

            // Correct physics property
            projRB.linearVelocity = -mouseDelta * velocityMult;

            // Ensure camera mode is set before follow
            FollowCam.SWITCH_VIEW(FollowCam.eView.slingshot);

            // Set camera to follow this projectile
            FollowCam.POI = projectile;

            // Add a ProjectileLine trail
            Instantiate<GameObject>(projLinePrefab, projectile.transform);

            // Notify MissionDemolition
            MissionDemolition.SHOT_FIRED();
            MissionDemolition.SET_CURRENT_PROJECTILE(projectile.GetComponent<Projectile>());

            // Hide glow and rubber bands
            launchPoint.SetActive(false);
            leftBand.enabled = false;
            rightBand.enabled = false;

            // Clear reference so new shots can spawn
            projectile = null;
        }
    }

    // --- Helper ---
    bool CanShoot(MissionDemolition md) {
        // Player can only shoot if:
        //  - Game is playing
        //  - Fewer than maxShots fired
        //  - allowNextShot == true
        if (md.mode != GameMode.playing) return false;
        if (md.shotsTaken >= md.maxShots) return false;
        if (!md.allowNextShot) return false;
        return true;
    }
}
