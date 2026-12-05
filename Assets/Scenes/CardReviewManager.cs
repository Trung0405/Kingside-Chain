using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class CardPreviewManager : MonoBehaviour
{
    // Singleton de bat ky la bai nao cung co the goi nhanh khong loang ngoang
    public static CardPreviewManager Instance;

    [Header("Giao Dien Soi Bai Goc Phai")]
    public GameObject previewPanelObject; // Keo CardReviewPanel vao day de an/hien
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI costText;
    public Image iconImage;
    public TextMeshProUGUI descriptionText;

    // >>> 2 BIẾN MỚI NẠP THÊM VÀO TẠI ĐÂY NHA TRUNG <<<
    [Header("Chỉ số chiến thuật mới thêm")]
    public TextMeshProUGUI attackText;     // Kéo ô chữ hiện Attack vào đây
    public TextMeshProUGUI healthText;     // Kéo ô chữ hiện Health vào đây

    private CanvasGroup panelCanvasGroup;
    private RectTransform panelRt;
    private bool isShowing = false;
    public float animSpeed = 15f; // Tốc độ xuất hiện mượt mà

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        // Tự động kiểm tra và thêm component để xử lý mờ/hiện
        if (previewPanelObject != null)
        {
            panelRt = previewPanelObject.GetComponent<RectTransform>();
            panelCanvasGroup = previewPanelObject.GetComponent<CanvasGroup>();
            if (panelCanvasGroup == null)
                panelCanvasGroup = previewPanelObject.AddComponent<CanvasGroup>();
        }
    }

    void Start()
    {
        if (previewPanelObject != null) previewPanelObject.SetActive(false);
    }

    // LUỒNG UPDATE: Liên tục Lerp kích thước và độ mờ để tạo hiệu ứng Fade In
    void Update()
    {
        if (!isShowing || previewPanelObject == null) return;

        // Ép độ mờ alpha trượt mượt về 1 (Hiện rõ)
        if (panelCanvasGroup != null)
            panelCanvasGroup.alpha = Mathf.Lerp(panelCanvasGroup.alpha, 1f, Time.deltaTime * animSpeed);

        // Ép kích thước scale trượt mượt từ 0.95 lên 1.0 chuẩn chỉ
        if (panelRt != null)
            panelRt.localScale = Vector3.Lerp(panelRt.localScale, Vector3.one, Time.deltaTime * animSpeed);
    }

    public void ShowPreview(CardData data)
    {
        if (data == null) return;

        if (previewPanelObject != null)
        {
            previewPanelObject.SetActive(true);
            if (!isShowing)
            {
                if (panelCanvasGroup != null) panelCanvasGroup.alpha = 0f;
                if (panelRt != null) panelRt.localScale = new Vector3(0.95f, 0.95f, 1f);
            }
        }

        isShowing = true;

        if (nameText != null) nameText.text = data.GetFinalCardName();
        if (costText != null) costText.text = data.energyCost.ToString();
        if (iconImage != null && data.cardIcon != null) iconImage.sprite = data.cardIcon;
        if (attackText != null) attackText.text = data.GetFinalAttack().ToString();

        // Ẩn luôn cụm chỉ số Máu cũ vì thẻ bài giờ là vũ khí/kỹ năng
        if (healthText != null) healthText.gameObject.SetActive(false);

        // >>> TỰ ĐỘNG GẮN NHÃN HỆ VŨ KHÍ (TỐT / MÃ / TƯỢNG / XE) VÀO MÔ TẢ <<<
        if (descriptionText != null)
        {
            string suitTag = GetSuitTag(data.cardSuit);
            descriptionText.text = $"{suitTag}\n{data.GetFinalDescription()}";
        }
    }

    // Hàm phụ trợ: Trả về tên hệ vũ khí kèm màu sắc đặc trưng
    private string GetSuitTag(CardSuit suit)
    {
        switch (suit)
        {
            case CardSuit.Pawn: return "<color=#CCCCCC>[Hệ Tốt - Kiếm Cận Chiến]</color>";
            case CardSuit.Knight: return "<color=#55FF55>[Hệ Mã - Đột Kích Nhảy L]</color>";
            case CardSuit.Bishop: return "<color=#00FFFF>[Hệ Tượng - Gậy Phép Chéo]</color>";
            case CardSuit.Rook: return "<color=#FFAA00>[Hệ Xe - Pháo Đài Thẳng]</color>";
            default: return "";
        }
    }


    public void HidePreview()
    {
        isShowing = false;
        if (previewPanelObject != null) previewPanelObject.SetActive(false);
    }
}


//void Awake()
//    {
//        if (Instance == null) Instance = this;
//        else Destroy(gameObject);
//    }

//    void Start()
//    {
//        // Vao tran tam thoi an khung soi bai di cho gon mat
//        if (previewPanelObject != null) previewPanelObject.SetActive(false);
//    }

//    // Ham nhan lenh tu la bai de ep chu/anh len panel goc phai
//    public void ShowPreview(CardData data)
//    {
//        if (data == null) return;

//        if (previewPanelObject != null) previewPanelObject.SetActive(true);
//        if (nameText != null) nameText.text = data.cardName;

//        // Giữ nguyên con số Mana Cost đơn lẻ ở góc chuẩn chỉnh
//        if (costText != null) costText.text = data.energyCost.ToString();

//        if (iconImage != null && data.cardIcon != null)
//        {
//            iconImage.sprite = data.cardIcon;
//        }

//        if (descriptionText != null)
//        {
//            descriptionText.text = data.cardDescription;
//        }

//        // >>> ĐỔ SỐ CÔNG VÀ MÁU LÊN BẢNG SOI TẠI ĐÂY <<<
//        if (attackText != null) attackText.text = data.attackPower.ToString();
//        if (healthText != null) healthText.text = data.maxHealth.ToString();

//        // Chỉ số Tốc độ moveSpeed được giữ lại làm chỉ số ẩn chạy ngầm Backend, không in lên UI!
//    }

//    // Ham an khung khi chuot roi khoi la bai
//    public void HidePreview()
//    {
//        if (previewPanelObject != null) previewPanelObject.SetActive(false);
//    }
//}
