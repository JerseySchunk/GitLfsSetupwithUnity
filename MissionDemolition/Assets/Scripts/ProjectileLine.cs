using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class ProjectileLine : MonoBehaviour
{
    private static List<ProjectileLine> PROJ_LINES = new List<ProjectileLine>();
    private const float DIM_MULT = 0.75f;

    private LineRenderer _line;
    private bool _drawing = true;
    private Projectile _projectile;

    void Start() {
        _line = GetComponent<LineRenderer>();
        _line.positionCount = 1;
        _line.SetPosition(0, transform.position);

        _projectile = GetComponentInParent<Projectile>();
        ADD_LINE(this);
    }

    void FixedUpdate() {
        if (!_drawing) return;

        _line.positionCount++;
        _line.SetPosition(_line.positionCount - 1, transform.position);

        // Stop drawing if projectile is asleep
        if (_projectile != null && !_projectile.awake) {
            _drawing = false;
            _projectile = null;
        }
    }

    void OnDestroy() {
        PROJ_LINES.Remove(this);
    }

    private static void ADD_LINE(ProjectileLine newLine) {
        Color col;
        foreach (ProjectileLine pl in PROJ_LINES) {
            col = pl._line.startColor;
            col *= DIM_MULT;
            pl._line.startColor = pl._line.endColor = col;
        }
        PROJ_LINES.Add(newLine);
    }
}
