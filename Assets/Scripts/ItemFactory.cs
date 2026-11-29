using UnityEngine;

// 產生器：每隔 interval 秒，在隨機格子上方產生蘋果或炸彈
public class ItemFactory : MonoBehaviour
{
    public GameObject applePrefab;
    public GameObject bombPrefab;
    public float spawnHeight = 5f;

    [Header("可調參數")]
    public float interval = 1f;                  // 產生間隔（秒）
    public float speed = 2f;                     // 掉落速度
    [Range(0f, 1f)] public float bombRate = 0.2f; // 炸彈機率

    float timer;

    public void SetParameters(float newInterval, float newSpeed, float newBombRate)
    {
        interval = newInterval;
        speed = newSpeed;
        bombRate = newBombRate;
    }

    void Update()
    {
        timer += Time.deltaTime;
        if (timer < interval) return;
        timer = 0f;

        GameObject prefab = Random.value < bombRate ? bombPrefab : applePrefab;
        Vector3 pos = new Vector3(Random.Range(-1, 2), spawnHeight, Random.Range(-1, 2));
        GameObject item = Instantiate(prefab, pos, Quaternion.identity);
        item.GetComponent<FallingItem>().speed = speed;
    }
}
