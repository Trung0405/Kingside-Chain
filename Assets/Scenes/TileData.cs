using TMPro;
using UnityEngine;

public class TileData : MonoBehaviour
{
    [Header("Tọa độ ma trận Backend")]
    public int gridX;
    public int gridY;

    [Header("Trạng thái thực thể hiện tại")]
    public PieceType currentPiece = PieceType.None;
    public PieceFaction currentFaction = PieceFaction.Neutral;

    private SpriteRenderer tileRenderer;
    public Color originalColor;
    private TextMeshPro tileCoordText;

    private float raycastHoverTimer = 0f;
    private bool isRaycastHovered = false;

    [HideInInspector] 
    public bool isTelegraphedDanger = false;

    [HideInInspector]
    public bool isExploded = false; // Dùng để xử lý thuật toán khử lặp khi nổ chuỗi sau này

    // CHÈN THÊM BIẾN NÀY VÀO TRONG CLASS TileData
    private GameObject pieceVisualObject; // Lưu hình hài 3D tạm của quân cờ đứng trên ô này

    // CHÈN THÊM BIẾN VÀO TRONG CLASS TileData.cs CỦA TRUNG
    [Header("Chỉ Số Sinh Tồn Quân Cờ")]
    public int currentPieceHP = 30;
    private TextMeshPro pieceHpText; // Chữ 3D hiển thị máu bay trên đỉnh đầu quân cờ


    void Awake()
    {
        tileRenderer = GetComponent<SpriteRenderer>();
    }

    void Start()
    {
        if (tileRenderer != null)
        {
            // Lưu lại chính xác màu sắc nguyên bản (Sáng/Tối hoặc màu Vua Xanh/Đỏ) của Trung
            originalColor = tileRenderer.color;
        }
    }

    void Update()
    {
        if (!isRaycastHovered) return;

        raycastHoverTimer -= Time.deltaTime;
        if (raycastHoverTimer <= 0f)
        {
            isRaycastHovered = false;

            // >>> CHỈ TRẢ VỀ MÀU GỐC KHI KHÔNG ĐANG KÉO BÀI (ĐỂ KHÔNG XÓA MẤT MÀU VÀNG TẦM ĐÁNH) <<<
            if (!CardDisplay.AnyCardIsDragging && tileRenderer != null)
            {
                tileRenderer.color = originalColor;
            }

            if (tileCoordText != null)
            {
                tileCoordText.color = new Color(1f, 1f, 1f, 0.25f);
                tileCoordText.transform.localScale = Vector3.one;
            }
        }
    }

    // CHÈN VÀO TRONG TileData.cs NẾU CHƯA CÓ HÀM SetHighlight
    public void SetHighlight(bool isHighlighted, Color highlightColor)
    {
        if (tileRenderer == null) tileRenderer = GetComponent<SpriteRenderer>();
        if (tileRenderer == null) return;

        if (isHighlighted)
        {
            tileRenderer.color = highlightColor;
        }
        else
        {
            tileRenderer.color = originalColor;
        }
    }

    //// Tự động kích nổ khi con trỏ chuột rê bài lướt qua ô cờ này
    //void OnMouseEnter()
    //{
    //    // BIẾN CHECK TĨNH: Chỉ chạy đổi màu khi người chơi thực sự ĐANG NHẤN GIỮ KÉO BÀI TRÊN TAY
    //    if (!CardDisplay.AnyCardIsDragging || tileRenderer == null) return;

    //    // Mặc định ranh giới an toàn là 4 hàng đầu nếu chưa tìm thấy GridManager
    //    int validBoundaryY = 4;

    //    // Đọc trực tiếp chiều cao (height) động thực tế hiện tại của bàn cờ từ GridManager nguyên bản của ông
    //    if (GridManager.Instance != null)
    //    {
    //        // Trục ngang chính giữa chia đôi chiến trường 50/50
    //        validBoundaryY = GridManager.Instance.height / 2;
    //    }

    //    // >>> PHÂN CHIA CHIẾN TUYẾN ĐỘNG THEO TỶ LỆ CHIA ĐÔI BÀN CỜ <<<
    //    if (gridY < validBoundaryY)
    //    {
    //        // Chuột nằm ở MỘT NỬA SÂN DƯỚI (Sân nhà phe ta) -> Nhuộm màu Xanh Lá báo hợp lệ
    //        tileRenderer.color = new Color(0.2f, 0.8f, 0.2f, 1f);
    //    }
    //    else
    //    {
    //        // Chuột nằm ở MỘT NỬA SÂN TRÊN (Sân đối phương) -> Nhuộm màu Đỏ cảnh báo cấm thả lính!
    //        tileRenderer.color = new Color(0.8f, 0.2f, 0.2f, 1f);
    //    }
    //}

    //// Tự động kích nổ khi con trỏ chuột rời khỏi ô cờ này
    //void OnMouseExit()
    //{
    //    if (tileRenderer == null) return;

    //    // Hoàn trả vị trí màu sắc về chuẩn gốc tĩnh ban đầu của Trung chằn chặn, không loang lổ map
    //    tileRenderer.color = originalColor;
    //}

    public void TriggerRaycastHover()
    {
        // Chỉ sáng đèn ô cờ khi đang kéo bài VÀ ô này có quân Địch (hoặc ô trống hợp lệ)
        if (!CardDisplay.AnyCardIsDragging) return;
        if (currentFaction != PieceFaction.Enemy && currentFaction != PieceFaction.Neutral) return;

        isRaycastHovered = true;
        raycastHoverTimer = 0.05f;

        if (tileRenderer != null)
        {
            // Sáng cam nổi bật duy nhất 1 ô ngay dưới con trỏ chuột khi chỉ trúng quân Địch
            if (currentFaction == PieceFaction.Enemy)
                tileRenderer.color = new Color(1f, 0.35f, 0f, 1f);
        }
    }

    public void InitTileCoordinates(int x, int y)
    {
        gridX = x;
        gridY = y;

        // TỰ ĐỘNG SINH CHỮ TỌA ĐỘ PHẲNG TRÊN MẶT Ô CỜ
        if (tileCoordText == null)
        {
            GameObject textGo = new GameObject("CoordText", typeof(TextMeshPro));
            textGo.transform.SetParent(this.transform, false);

            // Ép chữ nằm áp sát mặt ô cờ 3D nằm ngang (Nhô lên 0.02f để chống lỗi chìm hình ảnh)
            textGo.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            textGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            tileCoordText = textGo.GetComponent<TextMeshPro>();
            tileCoordText.alignment = TextAlignmentOptions.Center;
            tileCoordText.fontSize = 2.5f;

            // Mặc định ban đầu: Nhuộm màu xám mờ mịn ẩn hiện tinh tế để không làm rối mắt
            tileCoordText.color = new Color(0.5f, 0.5f, 0.5f, 0.25f);
            tileCoordText.text = $"({gridX},{gridY})";
        }
    }

    // CHÈN VÀO TRONG CLASS TileData.cs CỦA TRUNG
    void OnMouseDown()
    {
        // Chặn click xuyên qua giao diện UI (như khay bài hoặc nút End Turn)
        if (UnityEngine.EventSystems.EventSystem.current != null &&
            UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
        {
            return;
        }

        if (GridManager.Instance != null)
        {
            GridManager.Instance.OnTileClicked(this);
        }
    }

    // 1. ĐẢM BẢO HÀM SetPiece GỌI SetupPieceHealth Ở CUỐI HÀM
    public void SetPiece(PieceType type, PieceFaction faction)
    {
        currentPiece = type;
        currentFaction = faction;

        if (pieceVisualObject != null)
        {
            Destroy(pieceVisualObject);
            pieceVisualObject = null;
        }

        if (type == PieceType.None || faction == PieceFaction.Neutral)
        {
            SetupPieceHealth(type, faction); // Dọn sạch chữ HP khi ô trống
            if (tileRenderer == null) tileRenderer = GetComponent<SpriteRenderer>();
            if (tileRenderer != null) tileRenderer.color = originalColor;
            return;
        }

        // Tạo khối trụ quân cờ tạm
        pieceVisualObject = GameObject.CreatePrimitive(PrimitiveType.Capsule);

        // Chỉnh kích thước khối trụ: Vua cao uy nghi (0.55f), Lính thường thấp gọn hơn (0.32f)
        float pieceHeight = (type == PieceType.King) ? 0.55f : 0.32f;
        float posY = (type == PieceType.King) ? 0.55f : 0.32f;

        pieceVisualObject.transform.position = this.transform.position + new Vector3(0f, posY, 0f);
        pieceVisualObject.transform.rotation = Quaternion.identity;
        pieceVisualObject.transform.localScale = new Vector3(0.5f, pieceHeight, 0.5f);

        pieceVisualObject.name = $"{faction}_{type}_Visual";
        pieceVisualObject.transform.SetParent(this.transform);
        pieceVisualObject.transform.position = this.transform.position + new Vector3(0f, 0.45f, 0f);
        pieceVisualObject.transform.rotation = Quaternion.identity;
        pieceVisualObject.transform.localScale = new Vector3(0.5f, 0.45f, 0.5f);

        Destroy(pieceVisualObject.GetComponent<Collider>());

        Renderer pieceRenderer = pieceVisualObject.GetComponent<Renderer>();
        if (pieceRenderer != null)
        {
            Color targetColor = (faction == PieceFaction.Player)
                ? new Color(0.1f, 0.7f, 1f, 1f)
                : new Color(0.9f, 0.15f, 0.15f, 1f);

            Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlitShader == null) unlitShader = Shader.Find("Unlit/Color");
            if (unlitShader != null) pieceRenderer.material.shader = unlitShader;

            if (pieceRenderer.material.HasProperty("_BaseColor"))
                pieceRenderer.material.SetColor("_BaseColor", targetColor);
            pieceRenderer.material.color = targetColor;
        }

        // >>> GỌI HÀM SINH CHỮ MÁU NỔI TRÊN ĐỈNH ĐẦU QUÂN CỜ <<<
        SetupPieceHealth(type, faction);

        if (tileRenderer == null) tileRenderer = GetComponent<SpriteRenderer>();
        if (tileRenderer != null) tileRenderer.color = originalColor;

        gameObject.name = $"{faction}_{type}_{gridX}_{gridY}";
    }

    // 2. HÀM SINH CHỮ MÁU NỔI TO RÕ NGAY TRÊN ĐỈNH KHỐI TRỤ (KHÔNG BỊ THU NHỎ THEO KHỐI TRỤ)
    public void SetupPieceHealth(PieceType type, PieceFaction faction)
    {
        int roundBonus = (GridManager.Instance != null) ? ((GridManager.Instance.currentRound - 1) / 3) * 2 : 0;

        if (type == PieceType.King && faction == PieceFaction.Player && GridManager.Instance != null)
        {
            currentPieceHP = GridManager.Instance.savedPlayerKingHP;
        }
        else if (type == PieceType.King)
        {
            currentPieceHP = 30 + (roundBonus * 2); // Vua Địch trâu dần theo Round
        }
        else if (type == PieceType.Rook)
        {
            currentPieceHP = 18 + roundBonus;       // Xe Địch: Tanker hạng nặng
        }
        else
        {
            currentPieceHP = 10 + roundBonus;       // Tốt, Mã, Tượng Địch
        }


        if (pieceHpText != null)
        {
            Destroy(pieceHpText.gameObject);
            pieceHpText = null;
        }

        if (type == PieceType.None || faction == PieceFaction.Neutral)
        {
            currentPieceHP = 0;
            return;
        }

        // Nếu là Vua Ta (Player King) thì lấy máu đã lưu từ GridManager, còn lại giữ nguyên 30 / 10
        if (type == PieceType.King && faction == PieceFaction.Player && GridManager.Instance != null)
        {
            currentPieceHP = GridManager.Instance.savedPlayerKingHP;
        }
        else
        {
            currentPieceHP = (type == PieceType.King) ? 30 : 10;
        }

        GameObject hpGo = new GameObject("PieceHPText", typeof(TextMeshPro));
        hpGo.transform.position = this.transform.position + new Vector3(0f, 1.15f, 0f);
        hpGo.transform.rotation = Quaternion.Euler(55f, 0f, 0f);
        hpGo.transform.SetParent(this.transform, true);

        pieceHpText = hpGo.GetComponent<TextMeshPro>();
        pieceHpText.alignment = TextAlignmentOptions.Center;
        pieceHpText.fontSize = 6f;
        pieceHpText.fontStyle = FontStyles.Bold;
        pieceHpText.color = Color.white;
        UpdateHealthVisual();
    }

    // Hàm tiện ích để cập nhật ngay chữ máu trên đầu (dùng khi hồi máu ở Cửa Hàng Thương Nhân)
    public void UpdateHealthVisual()
    {
        if (pieceHpText != null)
        {
            pieceHpText.text = $"♥ {currentPieceHP}{GetPieceTagText()}";
        }
    }

    public void TakeDamage(int damageAmount)
    {
        // >>> ĐỒNG BỘ NGAY LẬP TỨC MÁU VUA TA VÀO GRIDMANAGER MỖI KHI MẤT MÁU <<<
        if (currentPiece == PieceType.King && currentFaction == PieceFaction.Player && GridManager.Instance != null)
        {
            GridManager.Instance.savedPlayerKingHP = Mathf.Max(0, currentPieceHP);
        }

        if (currentPiece == PieceType.None || currentFaction == PieceFaction.Neutral) return;

        currentPieceHP -= damageAmount;
        Debug.Log($"<color=orange>[Giao Tranh] {currentFaction}_{currentPiece} tại ({gridX},{gridY}) nhận {damageAmount} sát thương! HP còn lại: {Mathf.Max(0, currentPieceHP)}</color>");

        if (currentPieceHP <= 0)
        {
            // Lưu lại thông tin quân vừa chết trước khi xóa ô cờ
            PieceType deadPiece = currentPiece;
            PieceFaction deadFaction = currentFaction;

            SetPiece(PieceType.None, PieceFaction.Neutral);

            // >>> KIỂM TRA ĐIỀU KIỆN THẮNG / THUA TRẬN ĐẤU <<<
            if (deadPiece == PieceType.King)
            {
                if (deadFaction == PieceFaction.Enemy)
                {
                    // HẠ GỤC VUA ĐỊCH -> THẮNG TRẬN & TỰ ĐỘNG QUA ROUND CAMPAIGN MỚI!
                    Debug.Log("<color=lime>[CHIẾN THẮNG] Đã tiêu diệt Vua Địch! Chuyển sang Round tiếp theo...</color>");
                    if (GridManager.Instance != null)
                    {
                        GridManager.Instance.OnBattleVictory();
                    }
                }
                else if (deadFaction == PieceFaction.Player)
                {
                    // VUA TA HẾT MÁU -> THẤT BẠI!
                    Debug.Log("<color=red>[THẤT BẠI] Vua Ta đã tử trận! Trận đấu kết thúc.</color>");
                    if (GridManager.Instance != null)
                    {
                        GridManager.Instance.OnBattleDefeat();
                    }
                }
            }
        }
        else if (pieceHpText != null)
        {
            UpdateHealthVisual();

        }
    }

    // Bật cảnh báo nguy hiểm (Tô màu đỏ cam cảnh báo kẻ địch sắp lao tới)
    public void SetDangerWarning(bool active)
    {
        isTelegraphedDanger = active;
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            if (active)
                sr.color = new Color(0.95f, 0.35f, 0.15f, 1f); // Đỏ cam rực cảnh báo!
            else
                sr.color = originalColor; // Trả về màu ô cờ gốc
        }
    }

    string GetPieceTagText()
    {
        if (currentFaction == PieceFaction.Enemy && currentPiece != PieceType.King && currentPiece != PieceType.Pawn)
        {
            if (currentPiece == PieceType.Rook) return "\n<size=60%><color=#FFD700>[XE]</color></size>";
            if (currentPiece == PieceType.Knight) return "\n<size=60%><color=#00FFFF>[MÃ]</color></size>";
            if (currentPiece == PieceType.Bishop) return "\n<size=60%><color=#FF69B4>[TƯỢNG]</color></size>";
        }
        return "";
    }


}
