using UnityEngine;
using UnityEngine.EventSystems;

public class CameraZoomController : MonoBehaviour
{
    [Header("Cấu Hình Tốc Độ & Giới Hạn Zoom")]
    public float zoomSpeed = 8f;       // Tốc độ nhạy của con lăn chuột
    public float smoothSpeed = 12f;    // Độ mượt khi lướt Camera
    public float minZoom = 5f;         // Mức phóng to gần nhất (Zoom In)
    public float maxZoom = 22f;        // Mức thu nhỏ xa nhất (Zoom Out - bao quát map 16x12)

    private Camera cam;
    private float targetZoom;

    void Start()
    {
        cam = GetComponent<Camera>();
        if (cam == null) cam = Camera.main;

        if (cam != null)
        {
            // Lấy mốc khoảng cách hiện tại của Camera làm điểm xuất phát
            targetZoom = cam.orthographic ? cam.orthographicSize : transform.position.y;
            targetZoom = Mathf.Clamp(targetZoom, minZoom, maxZoom);
        }
    }

    void Update()
    {
        if (cam == null) return;

        // Chặn lăn chuột khi con trỏ đang đè lên UI (ví dụ đang lướt trên khay bài)
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            return;
        }

        // Đọc tín hiệu lăn con lăn chuột (ScrollWheel)
        float scrollInput = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(scrollInput) > 0.01f)
        {
            targetZoom -= scrollInput * zoomSpeed;
            targetZoom = Mathf.Clamp(targetZoom, minZoom, maxZoom);
        }

        // Di chuyển hoặc co giãn góc nhìn mượt mà (Lerp)
        if (cam.orthographic)
        {
            cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, targetZoom, Time.deltaTime * smoothSpeed);
        }
        else
        {
            // Đối với Camera góc nghiêng 3D (Perspective): Tịnh tiến dọc theo trục nhìn tới/lui của Camera
            Vector3 currentPos = transform.position;
            float heightDiff = targetZoom - currentPos.y;

            // Trượt dọc theo hướng nhìn (transform.forward) sao cho độ cao Y tiến về đúng targetZoom
            if (Mathf.Abs(transform.forward.y) > 0.01f)
            {
                Vector3 desiredPos = currentPos + transform.forward * (heightDiff / transform.forward.y);
                transform.position = Vector3.Lerp(currentPos, desiredPos, Time.deltaTime * smoothSpeed);
            }
        }
    }
}
