using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class UI_DragTrail : MonoBehaviour
{
    [Header("Cấu hình vệt sáng phẳng UI")]
    public Sprite trailSprite;
    public int maxTrailPoints = 6;     // Số lượng bóng ma bám đuôi (6 là vừa đẹp)
    public float spawnInterval = 0.04f;// Khoảng thời gian vẩy đốm
    public float fadeSpeed = 6f;       // Tốc độ tan biến mờ dần

    private List<Image> trailImages = new List<Image>();
    private List<Vector3> lastPositions = new List<Vector3>();
    private float spawnTimer = 0f;
    private bool isActive = false;

    public void SetActiveTrail(bool active)
    {
        isActive = active;
        if (!active)
        {
            // Buông chuột phát là ẩn sạch bách đống đuôi ngay lập tức
            foreach (var img in trailImages) if (img != null) img.gameObject.SetActive(false);
            lastPositions.Clear();
        }
    }

    void Update()
    {
        if (!isActive) return;

        // BẮT BUỘC KHÓA LUỒNG DI CHUYỂN: Ghi nhớ vị trí Pixel màn hình thực tế của lá bài
        spawnTimer += Time.deltaTime;
        if (spawnTimer >= spawnInterval)
        {
            spawnTimer = 0f;

            // Lưu lại vị trí màn hình hiện tại của lá bài vào bộ nhớ đệm ma trận
            lastPositions.Insert(0, transform.position);
            if (lastPositions.Count > maxTrailPoints)
            {
                lastPositions.RemoveAt(lastPositions.Count - 1);
            }

            UpdateTrailPoints();
        }

        // Tạo hiệu ứng mờ dần và co nhỏ cho các bóng ma bám đuôi
        foreach (var img in trailImages)
        {
            if (img != null && img.gameObject.activeSelf)
            {
                Color c = img.color;
                c.a = Mathf.MoveTowards(c.a, 0f, Time.deltaTime * fadeSpeed);
                img.color = c;

                img.transform.localScale = Vector3.MoveTowards(img.transform.localScale, Vector3.zero, Time.deltaTime * fadeSpeed * 0.5f);

                if (c.a <= 0.01f) img.gameObject.SetActive(false);
            }
        }
    }

    void UpdateTrailPoints()
    {
        // Khởi tạo kho đốm sáng nằm ngoan ngoãn trong Object DragTrail của Trung
        while (trailImages.Count < lastPositions.Count)
        {
            GameObject go = new GameObject("TrailPoint", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            // Ép làm con trực tiếp của DragTrail để bảo toàn không gian phẳng UI, không bị văng ra ngoài vũ trụ 3D!
            go.transform.SetParent(this.transform, false);

            Image img = go.GetComponent<Image>();
            img.sprite = trailSprite != null ? trailSprite : transform.parent.GetComponent<Image>().sprite;
            // Nhuộm màu xanh dương/neon mờ ảo cho đuôi phép thuật nịnh mắt của ông
            img.color = new Color(0.2f, 0.6f, 1f, 0.4f);
            img.gameObject.SetActive(false);
            trailImages.Add(img);
        }

        // Quét ma trận vị trí cũ để ép đống bóng ma xếp hàng đuôi sau lưng lá bài
        for (int i = 0; i < lastPositions.Count; i++)
        {
            if (i >= trailImages.Count) break;

            Image img = trailImages[i];
            if (img == null) continue;

            // Ép vị trí của bóng ma găm chặt vào tọa độ Pixel cũ mà lá bài vừa đi qua
            img.transform.position = lastPositions[i];
            img.transform.rotation = transform.rotation;
            img.transform.localScale = Vector3.one * (1f - ((float)i / maxTrailPoints) * 0.4f);

            Color c = img.color;
            c.a = 0.4f * (1f - ((float)i / maxTrailPoints)); // Càng về cuối đuôi càng mờ dần
            img.color = c;

            img.gameObject.SetActive(true);
        }
    }
}
