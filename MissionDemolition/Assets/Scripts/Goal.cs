using UnityEngine;

[RequireComponent(typeof(Renderer))]
public class Goal : MonoBehaviour {
    // A static field accessible by code anywhere
    static public bool goalMet = false;

    void OnTriggerEnter(Collider other) {
        // Check if the thing hitting it is a Projectile
        Projectile proj = other.GetComponent<Projectile>();
        if (proj != null) {
            // If so, mark goal as met
            Goal.goalMet = true;

            // Make the goal more opaque to show success
            Material mat = GetComponent<Renderer>().material;
            Color c = mat.color;
            c.a = 0.75f;
            mat.color = c;
        }
    }
}
