using UnityEngine;
using UnityEngine.InputSystem;   // ← thêm dòng này

public class InputManager : MonoBehaviour
{
    private Camera mainCamera;
    private SpriteRenderer lastHoveredRenderer;
    private Color originalColor;

    void Start()
    {
        mainCamera = Camera.main;
        if (mainCamera == null)
        {
            Debug.LogError("InputManager: Khong tim thay Main Camera tren ban co!");
        }
    }

    void Update()
    {
        if (mainCamera == null) return;

        HandleMouseHover();
    }

    void HandleMouseHover()
    {
        // Kiểm tra chuột có tồn tại không
        if (Mouse.current == null) return;

        // Lấy vị trí chuột bằng Input System mới
        Vector2 mousePos = Mouse.current.position.ReadValue();

        Ray ray = mainCamera.ScreenPointToRay(mousePos);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit))
        {
            if (hit.collider != null)
            {
                SpriteRenderer currentRenderer = hit.collider.GetComponent<SpriteRenderer>();

                if (currentRenderer != null)
                {
                    if (currentRenderer != lastHoveredRenderer)
                    {
                        ResetLastHoveredTile();

                        lastHoveredRenderer = currentRenderer;
                        originalColor = currentRenderer.color;

                        // Làm sáng ô cờ đang hover
                        currentRenderer.color = new Color(0.9f, 0.8f, 0.2f, 1f);

                        Debug.Log($"Chuột đang đứng tại ô 2.5D: {hit.collider.gameObject.name}");
                    }
                }
                else
                {
                    ResetLastHoveredTile();
                }
            }
        }
        else
        {
            ResetLastHoveredTile();
        }
    }

    void ResetLastHoveredTile()
    {
        if (lastHoveredRenderer != null)
        {
            lastHoveredRenderer.color = originalColor;
            lastHoveredRenderer = null;
        }
    }
}