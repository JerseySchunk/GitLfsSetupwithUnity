using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

public enum GameMode { idle, playing, levelEnd }

public class MissionDemolition : MonoBehaviour {
    static private MissionDemolition S; // Singleton

    [Header("UI References")]
    public GameObject gameOverCanvas;

    [Header("Scoring")]
    public int maxShots = 3;
    public int pointsPerGoal = 500;
    private int score = 0;
    private int bestScore = 0;

    [Header("Inscribed")]
    public Text uitLevel;
    public Text uitShots;

    [Tooltip("X/Z spawn; Y is used only if autoGround = false")]
    public Vector3 castlePos;
    public GameObject[] castles;

    [Header("Grounding")]
    public bool autoGround = true;      // auto-place prefab on ground
    public float groundY = 0f;          // target ground height
    public float groundPadding = 0.0f;  // raise slightly above ground

    [Header("Intro Camera")]
    [Tooltip("Seconds to hold the castle view before panning back")]
    public float introCastleHold = 1.6f;
    [Tooltip("Small delay after switching to slingshot before enabling shots")]
    public float introAfterHold = 0.2f;

    [Header("Dynamic")]
    public int level;
    public int levelMax;
    public int shotsTaken;
    public GameObject castle;
    public GameMode mode = GameMode.idle;
    public string showing = "Show Slingshot";

    public bool allowNextShot { get; private set; } = true;

    // Projectile monitoring
    private Projectile currentProjectile;
    private float shotTimer;
    private bool waitingForLastShotToFail = false;

    void Start() {
        S = this;
        level = 0;
        shotsTaken = 0;
        levelMax = castles.Length;
        Time.timeScale = 1f;
        StartLevel();
    }

    void StartLevel() {
        // Destroy existing castle & projectiles
        if (castle != null) Destroy(castle);
        Projectile.DESTROY_PROJECTILES();

        // Spawn castle
        castle = Instantiate<GameObject>(castles[level]);
        castle.transform.position = castlePos;
        if (autoGround) SnapToGround(castle, groundY, groundPadding);

        // Reset tracking/state
        Goal.goalMet = false;
        currentProjectile = null;
        shotTimer = 0f;
        shotsTaken = 0;
        allowNextShot = false; // lock until intro pan completes
        waitingForLastShotToFail = false;
        score = 0;

        bestScore = PlayerPrefs.GetInt("BestScore_" + level, 0);
        UpdateGUI();
        mode = GameMode.playing;

        if (gameOverCanvas != null)
            gameOverCanvas.SetActive(false);

        // Kick off intro camera pan: castle -> slingshot
        StartCoroutine(IntroPan(introCastleHold, introAfterHold));
    }

    // Show castle briefly, then pan to slingshot and enable shooting
    private IEnumerator IntroPan(float castleHold, float afterHold) {
        // Focus castle
        try {
            FollowCam.SWITCH_VIEW(FollowCam.eView.castle);
        } catch {
            // Fallback: just set POI to the castle root
            FollowCam.POI = castle;
        }
        yield return new WaitForSeconds(castleHold);

        // Pan back to slingshot
        FollowCam.SWITCH_VIEW(FollowCam.eView.slingshot);
        yield return new WaitForSeconds(afterHold);

        // Now the player can shoot
        if (mode == GameMode.playing) allowNextShot = true;
    }

    // Auto-place prefab so its lowest bound sits at groundY + padding
    private static void SnapToGround(GameObject go, float groundY, float padding) {
        bool hasBounds = false;
        Bounds b = new Bounds(go.transform.position, Vector3.zero);

        foreach (var r in go.GetComponentsInChildren<Renderer>()) {
            if (!hasBounds) { b = r.bounds; hasBounds = true; }
            else b.Encapsulate(r.bounds);
        }
        foreach (var c in go.GetComponentsInChildren<Collider>()) {
            if (!hasBounds) { b = c.bounds; hasBounds = true; }
            else b.Encapsulate(c.bounds);
        }
        if (!hasBounds) return;

        float deltaY = (groundY + padding) - b.min.y;
        if (Mathf.Abs(deltaY) > 1e-4f) {
            go.transform.position += new Vector3(0f, deltaY, 0f);
        }
    }

    void UpdateGUI() {
        if (uitLevel != null) uitLevel.text = $"Level: {level + 1} / {levelMax}";
        if (uitShots != null) uitShots.text = $"Shots: {shotsTaken}/{maxShots}\nScore: {score}\nBest: {bestScore}";
    }

    void Update() {
        UpdateGUI();

        // --- Monitor projectile for inactivity ---
        if (currentProjectile != null) {
            shotTimer += Time.deltaTime;

            bool projectileStopped = !currentProjectile.awake || shotTimer > 8f;

            if (projectileStopped) {
                currentProjectile = null;
                shotTimer = 0f;

                // If last shot and goal not met → trigger GameOver instead of resetting camera
                if (shotsTaken >= maxShots && !Goal.goalMet) {
                    TriggerGameOver();
                    return;
                }

                // Wait 2s before resetting camera and allowing next shot
                StartCoroutine(WaitAndResetCamera(2f));
            }
        }

        // --- Check for level win ---
        if (mode == GameMode.playing && Goal.goalMet) {
            mode = GameMode.levelEnd;

            score += pointsPerGoal;
            if (score > bestScore) {
                bestScore = score;
                PlayerPrefs.SetInt("BestScore_" + level, bestScore);
            }

            Invoke(nameof(NextLevel), 2f);
            return;
        }

        // --- Count failed shots (no projectile and no goal) ---
        if (currentProjectile == null && mode == GameMode.playing && !Goal.goalMet && shotsTaken > 0) {
            shotTimer += Time.deltaTime;

            // If projectile existed and has been gone for 10s without a goal, treat as failed shot
            if (shotTimer >= 10f) {
                shotTimer = 0f;

                if (shotsTaken < maxShots) {
                    allowNextShot = true;
                }

                if (shotsTaken >= maxShots) {
                    TriggerGameOver();
                    return;
                }
            }
        }
    }

    private IEnumerator WaitAndResetCamera(float delay) {
        yield return new WaitForSeconds(delay);
        FollowCam.SWITCH_VIEW(FollowCam.eView.slingshot);
        if (mode == GameMode.playing && shotsTaken < maxShots)
            allowNextShot = true;
    }

    private void TriggerGameOver() {
        if (mode == GameMode.levelEnd) return;
        mode = GameMode.levelEnd;

        Debug.Log("Out of shots! GAME OVER!");

        FollowCam.POI = null;
        Time.timeScale = 0f;

        if (gameOverCanvas != null)
            gameOverCanvas.SetActive(true);
        else
            Debug.LogWarning("GameOverCanvas not assigned to MissionDemolition!");
    }

    void RestartLevel() {
        StartLevel();
    }

    public void RestartGame() {
        Time.timeScale = 1f;
        if (gameOverCanvas != null) gameOverCanvas.SetActive(false);
        RestartLevel();
    }

    void NextLevel() {
        level++;
        if (level >= levelMax) {
            level = 0;
            shotsTaken = 0;
        }
        StartLevel();
    }

    // --- Static access methods ---
    static public void SHOT_FIRED() {
        if (S.mode != GameMode.playing) return;
        if (!S.allowNextShot) return;
        if (S.shotsTaken >= S.maxShots) return;

        S.shotsTaken++;
        S.allowNextShot = false;

        if (S.shotsTaken >= S.maxShots) {
            S.allowNextShot = false;
        }
    }

    static public void SET_CURRENT_PROJECTILE(Projectile p) {
        S.currentProjectile = p;
        S.shotTimer = 0;
    }

    static public GameObject GET_CASTLE() {
        return S.castle;
    }

    // -------- NEW: scoring API used by CastlePart --------
    static public void ADD_SCORE(int delta) {
        if (S == null || delta <= 0) return;
        S.score += delta;
        // Do not persist bestScore here—keep that for end-of-level as you had it
        S.UpdateGUI();
        // Optional: Debug.Log($"+{delta} points (Score={S.score})");
    }
}
