using UnityEngine;

public class CameraController : MonoBehaviour
{
    [Header("Cấu Hình Tốc Độ Kéo")]
    public float dragSpeed = 15f;

    [Header("Giới Hạn Vùng Di Chuyển (Chống văng khỏi map)")]
    public float minX = -10f;
    public float maxX = 10f;
    public float minZ = -10f;
    public float maxZ = 10f;

    private Vector3 dragOrigin;
    private bool isDragging = false;

    void Update()
    {
        HandleCameraDrag();
    }

    void HandleCameraDrag()
    {
        // 1. KHI VỪA NHẤN GIỮ CHUỘT PHẢI
        if (Input.GetMouseButtonDown(1))
        {
            // Lấy tọa độ chuột hiện tại trên màn hình làm điểm gốc
            dragOrigin = Input.mousePosition;
            isDragging = true;
            return;
        }

        // 2. BUÔNG CHUỘT PHẢI THÌ DỪNG KÉO
        if (!Input.GetMouseButton(1))
        {
            isDragging = false;
        }

        // 3. TRONG LÚC ĐANG NHẤN GIỮ VÀ RÊ CHUỘT PHẢI VÒNG VÒNG
        if (isDragging)
        {
            // Tính toán khoảng cách lệch của chuột so với điểm gốc ban đầu
            Vector3 diff = Input.mousePosition - dragOrigin;

            // Chuyển đổi độ lệch màn hình sang hướng dịch chuyển 3D trên mặt phẳng XZ
            // Dùng dấu trừ (-) để tạo cảm giác kéo nền đất (Drag Ground) cực kỳ tự nhiên
            Vector3 move = new Vector3(-diff.x * dragSpeed * 0.001f, 0f, -diff.y * dragSpeed * 0.001f);

            // Cập nhật vị trí mới cho Camera
            Vector3 newPosition = transform.position + move;

            // BỌC GIÁP KHÓA TỌA ĐỘ: Ép camera chỉ được di chuyển trong vùng an toàn, không sợ bị bay mất bậy
            newPosition.x = Mathf.Clamp(newPosition.x, minX, maxX);
            newPosition.z = Mathf.Clamp(newPosition.z, minZ, maxZ);

            transform.position = newPosition;

            // Cập nhật lại điểm gốc liên tục để luồng kéo rê mượt như nhung từng khung hình
            dragOrigin = Input.mousePosition;
        }
    }
}
