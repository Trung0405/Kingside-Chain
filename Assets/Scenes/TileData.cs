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

    [Header("Hệ Thống Buffs & Debuffs Toàn Diện")]
    public int currentShield = 0;       // Buff: Giáp Khiên (Hấp thụ sát thương trước HP)
    public int bonusStrength = 0;       // Buff: Cường Hóa (+Sát thương trực tiếp)

    // Hệ Tốt (Pawn)
    public int bleedStacks = 0;         // Chảy máu (Mất HP đầu lượt bằng số stack, xuyên giáp)
    public int vulnerableTurns = 0;     // Suy yếu (Nhận +50% sát thương)

    // Hệ Mã (Knight)
    public int stunnedTurns = 0;        // Choáng (Mất lượt hoàn toàn)
    public int slowedTurns = 0;         // Làm chậm (Bị giới hạn di chuyển tối đa 1 ô)

    // Hệ Tượng (Bishop)
    public int burnStacks = 0;          // Thiêu đốt (Mất HP cuối lượt + cháy lan)
    public int fearTurns = 0;           // Hoảng sợ (Tự chạy lùi ra xa Vua Ta, không tấn công)

    // Hệ Xe (Rook)
    public int paralyzedTurns = 0;      // Tê liệt (Khóa hoàn toàn chiêu thức đặc biệt)

    public void ClearAllStatuses()
    {
        currentShield = 0;
        bonusStrength = 0;
        bleedStacks = 0;
        vulnerableTurns = 0;
        stunnedTurns = 0;
        slowedTurns = 0;
        burnStacks = 0;
        fearTurns = 0;
        paralyzedTurns = 0;
    }

    // Các hàm gắn hiệu ứng nhanh gọn để gọi từ lá bài
    public void AddShield(int val)
    {
        currentShield += val; UpdateHealthVisual();
    }

    public void AddStrength(int val)
    {
        bonusStrength += val; UpdateHealthVisual();
    }

    public void AddBleed(int stacks)
    {
        bleedStacks += stacks; UpdateHealthVisual();
    }

    public void ApplyVulnerable(int turns)
    {
        vulnerableTurns = Mathf.Max(vulnerableTurns, turns); UpdateHealthVisual();
    }

    public void ApplyStun(int turns)
    {
        stunnedTurns = Mathf.Max(stunnedTurns, turns); UpdateHealthVisual();
    }

    public void ApplySlow(int turns)
    {
        slowedTurns = Mathf.Max(slowedTurns, turns); UpdateHealthVisual();
    }

    public void AddBurn(int stacks)
    {
        burnStacks += stacks; UpdateHealthVisual();
    }

    public void ApplyFear(int turns)
    {
        fearTurns = Mathf.Max(fearTurns, turns); UpdateHealthVisual();
    }

    public void ApplyParalyze(int turns)
    {
        paralyzedTurns = Mathf.Max(paralyzedTurns, turns); UpdateHealthVisual();
    }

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

    public void SetPiece(PieceType type, PieceFaction faction)
    {
        currentPiece = type;
        currentFaction = faction;
        ClearAllStatuses();

        if (pieceVisualObject != null)
        {
            Destroy(pieceVisualObject);
            pieceVisualObject = null;
        }

        if (type == PieceType.None || faction == PieceFaction.Neutral)
        {
            SetupPieceHealth(type, faction);
            if (tileRenderer == null) tileRenderer = GetComponent<SpriteRenderer>();
            if (tileRenderer != null) tileRenderer.color = originalColor;
            gameObject.name = $"Empty_{gridX}_{gridY}";
            return;
        }

        // 1. Tạo object gốc giữ nguyên tỉ lệ chuẩn (1, 1, 1)
        GameObject pieceRoot = new GameObject($"{faction}_{type}_Visual");
        pieceRoot.transform.SetParent(this.transform);
        pieceRoot.transform.position = this.transform.position;
        pieceRoot.transform.rotation = Quaternion.identity;
        pieceRoot.transform.localScale = Vector3.one;

        // 2. Dựng hình ảnh quân cờ 2.5D đứng thẳng hướng mặt về phía Camera
        Sprite pieceSprite = (GridManager.Instance != null) ? GridManager.Instance.GetPieceSprite(type, faction) : null;

        if (pieceSprite != null)
        {
            GameObject spriteObj = new GameObject("PieceSprite25D", typeof(SpriteRenderer));
            spriteObj.transform.SetParent(pieceRoot.transform);
            spriteObj.transform.localPosition = new Vector3(0f, 0.38f, 0f);
            spriteObj.transform.rotation = Quaternion.Euler(55f, 0f, 0f);

            SpriteRenderer sr = spriteObj.GetComponent<SpriteRenderer>();
            sr.sprite = pieceSprite;
            // Quân đứng hàng dưới (gridY nhỏ) luôn vẽ đè lên quân đứng hàng trên (gridY lớn)!
            sr.sortingOrder = 50 - gridY;

            // Ám nhẹ sắc xanh cho Phe Ta và đỏ nhạt cho Phe Địch để phân biệt rõ ràng
            sr.color = (faction == PieceFaction.Player)
                ? new Color(0.85f, 0.95f, 1f, 1f)
                : new Color(1f, 0.85f, 0.85f, 1f);

            float maxBound = Mathf.Max(pieceSprite.bounds.size.x, pieceSprite.bounds.size.y);
            if (maxBound > 0)
            {
                float targetScale = 0.85f / maxBound;
                spriteObj.transform.localScale = new Vector3(targetScale, targetScale, 1f);
            }
        }

        pieceVisualObject = pieceRoot;

        // 3. Sinh chữ máu nổi trên đỉnh đầu quân cờ
        SetupPieceHealth(type, faction);

        if (tileRenderer == null) tileRenderer = GetComponent<SpriteRenderer>();
        if (tileRenderer != null) tileRenderer.color = originalColor;

        gameObject.name = $"{faction}_{type}_{gridX}_{gridY}";
    }


    public void SetupPieceHealth(PieceType type, PieceFaction faction)
    {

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

        int roundBonus = (GridManager.Instance != null) ? ((GridManager.Instance.currentRound - 1) / 3) * 2 : 0;

        if (type == PieceType.King && faction == PieceFaction.Player && GridManager.Instance != null)
            currentPieceHP = GridManager.Instance.savedPlayerKingHP;
        else if (type == PieceType.King)
            currentPieceHP = 30 + (roundBonus * 2);
        else if (type == PieceType.Rook)
            currentPieceHP = 50 + (roundBonus * 2);
        else if (type == PieceType.Knight)
            currentPieceHP = 25 + roundBonus;
        else if (type == PieceType.Bishop)
            currentPieceHP = 20 + roundBonus;
        else
            currentPieceHP = 10 + roundBonus;

        GameObject hpGo = new GameObject("PieceHPText", typeof(TextMeshPro));
        hpGo.transform.position = this.transform.position + new Vector3(0f, 1.15f, 0.5f);
        hpGo.transform.rotation = Quaternion.Euler(55f, 0f, 0f);
        hpGo.transform.SetParent(this.transform, true);

        pieceHpText = hpGo.GetComponent<TextMeshPro>();
        pieceHpText.alignment = TextAlignmentOptions.Center;
        pieceHpText.fontSize = 6f;
        pieceHpText.fontStyle = FontStyles.Bold;
        pieceHpText.color = Color.white;

        MeshRenderer textRenderer = hpGo.GetComponent<MeshRenderer>();
        UpdateHealthVisual();
    }


    // Hàm tiện ích để cập nhật ngay chữ máu trên đầu (dùng khi hồi máu ở Cửa Hàng Thương Nhân)
    public void UpdateHealthVisual()
    {
        if (pieceHpText == null) return;

        string shieldStr = (currentShield > 0) ? $" <color=#00FFFF>[+{currentShield} Giáp]</color>" : "";

        string statusStr = "";
        if (bonusStrength > 0) statusStr += $" <color=#FFA500>[+{bonusStrength} Công]</color>";
        if (bleedStacks > 0) statusStr += $" <color=#EF4444>[Máu -{bleedStacks}]</color>";
        if (vulnerableTurns > 0) statusStr += $" <color=#F43F5E>[Yếu {vulnerableTurns}]</color>";
        if (stunnedTurns > 0) statusStr += $" <color=#FACC15>[Choáng {stunnedTurns}]</color>";
        if (slowedTurns > 0) statusStr += $" <color=#38BDF8>[Chậm {slowedTurns}]</color>";
        if (burnStacks > 0) statusStr += $" <color=#FB923C>[Cháy -{burnStacks}]</color>";
        if (fearTurns > 0) statusStr += $" <color=#C084FC>[Sợ {fearTurns}]</color>";
        if (paralyzedTurns > 0) statusStr += $" <color=#A3E635>[Tê Liệt {paralyzedTurns}]</color>";

        string statusLine = string.IsNullOrEmpty(statusStr) ? "" : $"\n<size=52%>{statusStr.Trim()}</size>";

        pieceHpText.text = $"♥ {currentPieceHP}{shieldStr}{GetPieceTagText()}{statusLine}";
    }

    public void TakeDamage(int damageAmount)
    {
        if (currentPiece == PieceType.None || currentFaction == PieceFaction.Neutral) return;

        // 1. Nếu đang dính Debuff Suy Yếu (Vulnerable) -> Nhận thêm +50% sát thương!
        int finalDamage = damageAmount;
        if (vulnerableTurns > 0 && finalDamage > 0)
        {
            finalDamage = Mathf.CeilToInt(finalDamage * 1.5f);
        }

        // 2. Hấp thụ sát thương vào Giáp Khiên (Shield) trước khi trừ vào HP!
        if (currentShield > 0 && finalDamage > 0)
        {
            if (currentShield >= finalDamage)
            {
                currentShield -= finalDamage;
                finalDamage = 0;
            }
            else
            {
                finalDamage -= currentShield;
                currentShield = 0;
            }
        }

        // 3. Trừ máu ĐÚNG 1 LẦN duy nhất
        currentPieceHP -= finalDamage;
        // Rung màn hình tạo cảm giác va chạm (đòn mạnh >= 8 sát thương rung mạnh hơn!)
        if (CameraShake.Instance != null && finalDamage > 0)
        {
            float power = (finalDamage >= 8) ? 0.22f : 0.10f;
            CameraShake.Instance.Shake(0.15f, power);
        }

        // Đồng bộ ngay máu Vua Ta vào GridManager
        if (currentPiece == PieceType.King && currentFaction == PieceFaction.Player && GridManager.Instance != null)
        {
            GridManager.Instance.savedPlayerKingHP = Mathf.Max(0, currentPieceHP);
        }

        Debug.Log($"<color=orange>[Giao Tranh] {currentFaction}_{currentPiece} tại ({gridX},{gridY}) nhận {finalDamage} sát thương! HP còn lại: {Mathf.Max(0, currentPieceHP)}</color>");

        if (currentPieceHP <= 0)
        {
            PieceType deadPiece = currentPiece;
            PieceFaction deadFaction = currentFaction;

            SetPiece(PieceType.None, PieceFaction.Neutral);

            if (deadPiece == PieceType.King)
            {
                if (deadFaction == PieceFaction.Enemy)
                {
                    Debug.Log("<color=lime>[CHIẾN THẮNG] Đã tiêu diệt Vua Địch! Chuyển sang Round tiếp theo...</color>");
                    if (GridManager.Instance != null)
                    {
                        GridManager.Instance.OnBattleVictory();
                    }
                }
                else if (deadFaction == PieceFaction.Player)
                {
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


    public void SetDangerWarning(bool active, Color? customColor = null)
    {
        isTelegraphedDanger = active;
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            if (active)
                sr.color = customColor ?? new Color(0.95f, 0.35f, 0.15f, 1f); // Đỏ cam mặc định, hoặc màu tùy chỉnh
            else
                sr.color = originalColor;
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

    // Gây sát thương chuẩn (xuyên Giáp & không kích hoạt lại Vulnerable — dùng cho Bleed & Burn)
    public void TakeTrueDamage(int dmg)
    {
        if (currentPiece == PieceType.None || dmg <= 0) return;
        currentPieceHP -= dmg;
        if (currentPiece == PieceType.King && currentFaction == PieceFaction.Player && GridManager.Instance != null)
            GridManager.Instance.savedPlayerKingHP = Mathf.Max(0, currentPieceHP);

        if (currentPieceHP <= 0)
            TakeDamage(999); // Kích hoạt luồng chết & thưởng Vàng chuẩn sẵn có
        else
            UpdateHealthVisual();
    }

    // Chép toàn bộ Buffs/Debuffs từ ô cũ sang ô mới khi quân cờ di chuyển
    public void CopyStatusesFrom(TileData source)
    {
        if (source == null) return;
        currentShield = source.currentShield;
        bonusStrength = source.bonusStrength;
        bleedStacks = source.bleedStacks;
        vulnerableTurns = source.vulnerableTurns;
        stunnedTurns = source.stunnedTurns;
        slowedTurns = source.slowedTurns;
        burnStacks = source.burnStacks;
        fearTurns = source.fearTurns;
        paralyzedTurns = source.paralyzedTurns;
        UpdateHealthVisual();
    }
}
