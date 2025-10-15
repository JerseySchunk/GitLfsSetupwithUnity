using UnityEngine;

public class FollowCam : MonoBehaviour {
    static private FollowCam S;
    static public GameObject POI;

    public enum eView { none, slingshot, castle, both };

    [Header("Inscribed")]
    public float easing = 0.05f;
    public Vector2 minXY = Vector2.zero;
    public GameObject viewBothGO;

    [Header("Dynamic")]
    public float camZ;
    public eView nextView = eView.slingshot;

    private Vector3 startCamPos;
    private float startCamSize;

    // --- New fields to remember the last position of destroyed POI ---
    private Vector3 lastPOIPos;
    private float timeSincePOILost = 0f;
    private const float lingerTime = 2f;  // seconds to keep camera at last POI position

    void Awake() {
        S = this;
        camZ = transform.position.z;
        startCamPos = transform.position;
        startCamSize = Camera.main.orthographicSize;
    }

    void FixedUpdate() {
        Vector3 destination;

        // --- Case 1: We have a projectile (POI) ---
        if (POI != null) {
            destination = POI.transform.position;
            lastPOIPos = destination;  // continually update last known position
            timeSincePOILost = 0f;
        }
        // --- Case 2: Projectile destroyed, but linger for 2 seconds ---
        else if (timeSincePOILost < lingerTime) {
            timeSincePOILost += Time.fixedDeltaTime;
            destination = lastPOIPos; // keep camera here temporarily
        }
        // --- Case 3: Done lingering, go home ---
        else {
            destination = startCamPos;
        }

        // Clamp and smooth camera motion
        destination.x = Mathf.Max(minXY.x, destination.x);
        destination.y = Mathf.Max(minXY.y, destination.y);
        destination.z = camZ;

        transform.position = Vector3.Lerp(transform.position, destination, easing);
        Camera.main.orthographicSize = Mathf.Lerp(Camera.main.orthographicSize, destination.y + 10, easing);
    }

    // --- Manual camera view switching ---
    public void SwitchView(eView newView) {
        if (newView == eView.none) newView = nextView;

        switch (newView) {
            case eView.slingshot:
                POI = null;
                nextView = eView.castle;
                break;

            case eView.castle:
                POI = MissionDemolition.GET_CASTLE();
                nextView = eView.both;
                break;

            case eView.both:
                POI = viewBothGO;
                nextView = eView.slingshot;
                break;
        }
    }

    public void SwitchView() => SwitchView(eView.none);
    static public void SWITCH_VIEW(eView newView) => S.SwitchView(newView);
}
