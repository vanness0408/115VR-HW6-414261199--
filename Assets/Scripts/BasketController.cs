using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// 籃子控制器：點擊/觸控移到該格中央，接到物品時通知導演
public class BasketController : MonoBehaviour
{
    public GameDirector director;

    void Update()
    {
        if (director.IsGameOver) return;
        if (!TryGetPointer(out Vector2 screenPos)) return;

        Ray ray = Camera.main.ScreenPointToRay(screenPos);
        Plane ground = new Plane(Vector3.up, Vector3.zero);
        if (ground.Raycast(ray, out float distance))
        {
            Vector3 hit = ray.GetPoint(distance);
            // 取最近的格子中央，並限制在 3x3 舞台內
            float x = Mathf.Clamp(Mathf.Round(hit.x), -1f, 1f);
            float z = Mathf.Clamp(Mathf.Round(hit.z), -1f, 1f);
            transform.position = new Vector3(x, 0f, z);
        }
    }

    bool TryGetPointer(out Vector2 pos)
    {
        pos = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
        Pointer pointer = Pointer.current; // 滑鼠與觸控皆適用
        if (pointer == null || !pointer.press.isPressed) return false;
        pos = pointer.position.ReadValue();
        return true;
#else
        if (!Input.GetMouseButton(0)) return false; // 觸控會模擬滑鼠
        pos = Input.mousePosition;
        return true;
#endif
    }

    void OnTriggerEnter(Collider other)
    {
        if (director.IsGameOver) return;

        if (other.CompareTag("Apple")) director.CatchApple();
        else if (other.CompareTag("Bomb")) director.CatchBomb();
        else return;

        other.enabled = false; // 避免重複計分
        Destroy(other.gameObject);
    }
}
