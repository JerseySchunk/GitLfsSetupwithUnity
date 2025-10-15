using UnityEngine;

public class CloudCover : MonoBehaviour
{
    [Header("Inscribed")]
    public Sprite[] cloudSprites;
    public int numClouds = 40;
    public Vector3 minPos = new Vector3(-20, -5, -5);
    public Vector3 maxPos = new Vector3(300, 40, 5);
    [Tooltip("x = min scale, y = max scale")]
    public Vector2 scaleRange = new Vector2(1, 4);

    void Start() {
        Transform parentTrans = this.transform;
        for (int i = 0; i < numClouds; i++) {
            GameObject cloudGO = new GameObject();
            Transform cloudTrans = cloudGO.transform;

            SpriteRenderer sRend = cloudGO.AddComponent<SpriteRenderer>();
            int spriteNum = Random.Range(0, cloudSprites.Length);
            sRend.sprite = cloudSprites[spriteNum];

            // Random position and scale
            cloudTrans.position = RandomPos();
            cloudTrans.SetParent(parentTrans, true);

            float scaleMult = Random.Range(scaleRange.x, scaleRange.y);
            cloudTrans.localScale = Vector3.one * scaleMult;
        }
    }

    Vector3 RandomPos() {
        Vector3 pos = new Vector3();
        pos.x = Random.Range(minPos.x, maxPos.x);
        pos.y = Random.Range(minPos.y, maxPos.y);
        pos.z = Random.Range(minPos.z, maxPos.z);
        return pos;
    }
}
