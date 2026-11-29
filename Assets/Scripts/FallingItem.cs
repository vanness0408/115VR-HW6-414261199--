using UnityEngine;

// 掉落物：從上方往下掉，掉出畫面自動 Destroy
[RequireComponent(typeof(Rigidbody))]
public class FallingItem : MonoBehaviour
{
    public float speed = 2f;
    public float destroyHeight = -1f;

    Rigidbody body;

    void Awake()
    {
        body = GetComponent<Rigidbody>();
    }

    void FixedUpdate()
    {
        body.MovePosition(body.position + Vector3.down * speed * Time.fixedDeltaTime);
        if (body.position.y < destroyHeight) Destroy(gameObject);
    }
}
