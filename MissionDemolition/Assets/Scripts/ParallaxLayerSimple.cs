using UnityEngine;

[DefaultExecutionOrder(-50)]
public class ParallaxLayerSimple : MonoBehaviour
{
    [Header("Hookup")]
    public Transform cameraTarget;          // Drag your Main Camera (or FollowCam camera) here

    [Header("Parallax")]
    [Range(0f, 1f)]
    public float factor = 0.3f;             // 0 = locked to world (far); 1 = follows camera (near)
    public bool followX = true;
    public bool followY = false;            // usually off for backgrounds

    [Header("Optional drift")]
    public float autoScrollX = 0f;          // small constant drift (e.g., clouds: -0.03)
    public float autoScrollY = 0f;

    [Header("Start offsets")]
    public Vector2 offset = Vector2.zero;   // nudge if you need to line something up

    Vector3 _startCam, _startPos;

    void Awake() {
        if (cameraTarget == null && Camera.main != null) cameraTarget = Camera.main.transform;
    }

    void Start() {
        _startPos = transform.position;
        _startCam = cameraTarget ? cameraTarget.position : Vector3.zero;
    }

    void LateUpdate() {
        if (cameraTarget == null) return;

        Vector3 camDelta = cameraTarget.position - _startCam;
        float dx = followX ? camDelta.x * (1f - factor) : 0f;
        float dy = followY ? camDelta.y * (1f - factor) : 0f;

        float ax = autoScrollX * Time.unscaledDeltaTime;
        float ay = autoScrollY * Time.unscaledDeltaTime;

        transform.position = new Vector3(
            _startPos.x + offset.x + dx + ax,
            _startPos.y + offset.y + dy + ay,
            transform.position.z
        );
    }
}
