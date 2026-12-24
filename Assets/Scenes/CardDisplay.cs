using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class CardDisplay : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("Liên kết File Dữ liệu Backend")]
    public CardData cardData;

    [Header("Các thành phần hiển thị UI")]
    public TextMeshProUGUI nameText;
    public Image cardIconImage;

    [Header("Hiệu ứng Hover")]
    public Transform visualParent;
    public float hoverScale = 1.15f;
    public float hoverPosY = 40f;
    public float animationSpeed = 15f;

    [Header("Cấu hình lắc lư khi Drag")]
    public float tiltAmount = 0.5f;       // Độ nghiêng mạnh hay nhẹ khi vẩy chuột
    public float tiltSmoothSpeed = 10f;   // Tốc độ mượt mà khi trả về góc cũ

    [Header("Mana Real-time System")]
    public Image cardBgImage; // Kéo ảnh nền (Visual_Body) vào đây để nhuộm tối khi hết Mana
    public static int CurrentPlayerMana; // Giả lập người chơi đang có 2 Mana để test

    private Vector3 targetScale = Vector3.one;
    private Vector3 targetPosition = Vector3.zero;
    private Vector3 originalPosition = Vector3.zero;

    private Canvas cardCanvas;
    private CanvasGroup canvasGroup;
    private Transform originalParent;
    private bool isDragging = false;
    private Vector2 dragOffset;
    private GameObject endTurnButton;
    public static bool AnyCardIsDragging = false;

    void Start()
    {
        if (visualParent == null)
            visualParent = transform;

        originalPosition = visualParent.localPosition;
        targetPosition = originalPosition;

        cardCanvas = GetComponent<Canvas>();
        if (cardCanvas == null)
        {
            cardCanvas = gameObject.AddComponent<Canvas>();
            gameObject.AddComponent<GraphicRaycaster>();
        }

        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();

        endTurnButton = GameObject.Find("Btn_EndTurn");

  
    }

    void Update()
    {
        if (visualParent == null || visualParent == transform) return;   // ← thêm dòng này

        // THUẬT TOÁN QUÉT MANA REAL-TIME
        bool hasEnoughMana = (cardData != null) && (CurrentPlayerMana >= cardData.energyCost);

        // >>> THUẬT TOÁN TỪ TRƯỜNG DẠT BÀI SANG HAI BÊN 
        Vector3 dynamicOffset = Vector3.zero;

        // Nếu bản thân lá bài này KHÔNG BỊ DRAG, nhưng hệ thống đang có 1 lá bài khác bị Drag chạy vòng vòng
        if (!isDragging && AnyCardIsDragging)
        {
            // Chủ động quét tìm xem khứa nào đang là lá bài bị kéo Drag ngoài Scene
            CardDisplay[] allCards = FindObjectsByType<CardDisplay>(FindObjectsSortMode.None);
            CardDisplay draggingCard = null;

            foreach (var card in allCards)
            {
                if (card != null && card.isDragging)
                {
                    draggingCard = card;
                    break;
                }
            }

            // Nếu tìm thấy lá bài đang drag và nó đang lướt xuống gần khay bài
            if (draggingCard != null)
            {
                // Tính khoảng cách pixel hàng ngang (Trục X) giữa lá bài này và lá bài đang drag
                float distanceX = transform.position.x - draggingCard.transform.position.x;
                float distanceY = Mathf.Abs(transform.position.y - draggingCard.transform.position.y);

                // Chỉ kích nổ từ trường khi lá bài đang kéo lướt xuống gần khay bài (khoảng cách Y < 150px và X < 120px)
                if (distanceY < 150f && Mathf.Abs(distanceX) < 120f)
                {
                    // Lực đẩy dạt: Càng gần đẩy càng mạnh, tối đa dạt sang bên 45px
                    float pushForce = Mathf.Sign(distanceX) * (120f - Mathf.Abs(distanceX)) * 0.35f;
                    pushForce = Mathf.Clamp(pushForce, -45f, 45f);

                    dynamicOffset = new Vector3(pushForce, -10f, 0f); // Dạt sang bên và hơi chìm xuống nhẹ
                }
            }
        }

            if (!hasEnoughMana)
        {
            // HẾT MANA: Nhuộm tối lá bài và ép đưa target về trạng thái tĩnh dưới khay bài
            if (cardBgImage != null) cardBgImage.color = new Color(0.35f, 0.35f, 0.35f, 1f);
            targetScale = Vector3.one;
            targetPosition = originalPosition;
        }
        else
        {
            // ĐỦ MANA: Trả lại màu trắng sáng sủa mặc định sẵn sàng chiến đấu
            if (cardBgImage != null && !isDragging) cardBgImage.color = Color.white;
        }

        if (isDragging)
        {
            visualParent.localScale = Vector3.Lerp(visualParent.localScale, Vector3.one, Time.deltaTime * animationSpeed);
            visualParent.localPosition = Vector3.Lerp(visualParent.localPosition, Vector3.zero, Time.deltaTime * animationSpeed);
            visualParent.localRotation = Quaternion.Lerp(visualParent.localRotation, Quaternion.identity, Time.deltaTime * tiltSmoothSpeed);
        }
        else
        {
            visualParent.localScale = Vector3.Lerp(visualParent.localScale, targetScale, Time.deltaTime * animationSpeed);

            Vector3 finalTargetPos = targetPosition + dynamicOffset;
            visualParent.localPosition = Vector3.Lerp(visualParent.localPosition, finalTargetPos, Time.deltaTime * animationSpeed);

            // >>> ĐOẠN HIỆU ỨNG NGHIÊNG QUÁN TÍNH KHI HOVER TẠI ĐÂY NHA TRUNG <<<
            // Khi lá bài đang được phóng to (tức là chuột đang Hover vào)
            if (targetScale.x > 1f)
            {
                // Lấy hướng di chuyển delta của chuột ngoài hệ thống EventSystem
                float mouseMoveX = Input.GetAxis("Mouse X");
                // Bẻ góc nghiêng nhẹ mục tiêu dựa theo tốc độ vẩy chuột lướt qua (tối đa 8 độ)
                float targetHoverTiltZ = Mathf.Clamp(mouseMoveX * -6f, -8f, 8f);

                Quaternion targetRot = Quaternion.Euler(0f, 0f, targetHoverTiltZ);
                visualParent.localRotation = Quaternion.Lerp(visualParent.localRotation, targetRot, Time.deltaTime * animationSpeed);
            }
            else
            {
                // Khi chuột rời đi, trượt mượt mà trả visual con về góc xoay thẳng đứng mặc định
                visualParent.localRotation = Quaternion.Lerp(visualParent.localRotation, Quaternion.identity, Time.deltaTime * animationSpeed);
            }
        }
    }

    //public void OnPointerEnter(PointerEventData eventData)
    //{
    //    if (isDragging) return;

    //    // Lấy lại originalPosition mới nhất (sau khi layout quạt)
    //    originalPosition = visualParent.localPosition;
    //    targetScale = new Vector3(hoverScale, hoverScale, 1f);
    //    targetPosition = originalPosition + new Vector3(0f, hoverPosY, 0f);

    //    if (cardCanvas != null)
    //    {
    //        cardCanvas.overrideSorting = true;
    //        cardCanvas.sortingOrder = 20;
    //    }

    //    if (CardPreviewManager.Instance != null)
    //        CardPreviewManager.Instance.ShowPreview(cardData);
    //}

    //public void OnPointerExit(PointerEventData eventData)
    //{
    //    if (isDragging) return;

    //    targetScale = Vector3.one;
    //    targetPosition = originalPosition;

    //    if (cardCanvas != null)
    //        cardCanvas.overrideSorting = false;

    //    if (CardPreviewManager.Instance != null)
    //        CardPreviewManager.Instance.HidePreview();
    //}

    public void OnPointerEnter(PointerEventData eventData)
    {
        bool hasEnoughMana = (cardData != null) && (CurrentPlayerMana >= cardData.energyCost);

        if (isDragging || AnyCardIsDragging || !hasEnoughMana) return;

        originalPosition = visualParent.localPosition;
        targetScale = new Vector3(hoverScale, hoverScale, 1f);
        targetPosition = originalPosition + new Vector3(0f, hoverPosY, 0f);

        // >>> ĐOẠN HIỆU ỨNG NHÚN NHẢY ĐÀN HỒI TẠI ĐÂY NHA TRUNG <<<
        // Vừa chạm chuột phát, ép phần đồ họa con giật nẩy dẹp lép theo trục dọc lập tức!
        // Vòng lặp Lerp trong hàm Update() của ông sẽ tự động kéo nó bung vọt trở lại kích thước hoverScale cực kỳ dẻo!
        if (visualParent != null)
        {
            visualParent.localScale = new Vector3(hoverScale * 1.15f, hoverScale * 0.85f, 1f);
        }

        if (cardCanvas != null)
        {
            cardCanvas.overrideSorting = true;
            cardCanvas.sortingOrder = 20;
        }

        if (CardPreviewManager.Instance != null)
            CardPreviewManager.Instance.ShowPreview(cardData);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (isDragging) return;

        targetScale = Vector3.one;
        targetPosition = originalPosition;

        // >>> DÒNG CẬP NHẬT MỚI TẠI ĐÂY <<<
        // Khi chuột rời đi, trả màu sắc của ảnh Icon về chuẩn tĩnh mặc định (Trắng thuần 100%)
        if (cardIconImage != null)
        {
            cardIconImage.color = Color.white;
        }

        if (cardCanvas != null)
            cardCanvas.overrideSorting = false;

        if (CardPreviewManager.Instance != null)
            CardPreviewManager.Instance.HidePreview();
    }


    public void OnBeginDrag(PointerEventData eventData)
    {
        // 1. Chặn nếu không phải lượt phe Ta
        if (!DeckManager.IsPlayerTurn) return;
        if (eventData.button != PointerEventData.InputButton.Left) return;

        // 2. Kiểm tra đủ Mana mới cho nhấc bài
        if (cardData != null && CurrentPlayerMana < cardData.energyCost)
        {
            Debug.LogWarning("[Mana] Không đủ năng lượng để dùng lá bài này!");
            return;
        }

        isDragging = true;
        AnyCardIsDragging = true;
        Cursor.visible = false;

        // Tắt chặn tia chuột để Raycast xuyên qua lá bài chạm được ô cờ và DiscardTestZone
        if (canvasGroup != null) canvasGroup.blocksRaycasts = false;

        // Đưa lá bài lên trên cùng để không bị khay bài che khuất
        originalParent = transform.parent;
        Canvas rootCanvas = GetComponentInParent<Canvas>();
        if (rootCanvas != null) transform.SetParent(rootCanvas.transform);

        if (visualParent != null)
        {
            visualParent.localScale = new Vector3(1.15f, 1.15f, 1f);
        }

        // Bật vùng sáng tầm đánh chuẩn cờ vua của hệ bài này
        if (GridManager.Instance != null && cardData != null)
        {
            GridManager.Instance.HighlightCardAttackRange(true, cardData);
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isDragging) return;

        // Chỉ di chuyển khi chuột có delta (tránh giật khi hold đứng yên)
        if (eventData.delta.sqrMagnitude < 0.01f) return;

        Vector3 mousePos = eventData.position;
        transform.position = mousePos + (Vector3)dragOffset;

        // >>> ĐOẠN CORE: PHÓNG TIA RAYCAST 3D XUYÊN KHÔNG GIAN XUỐNG BÀN CỜ TẠI ĐÂY NHA TRUNG <<<
        if (Camera.main != null)
        {
            // Tạo tia ray đâm xuyên từ camera qua vị trí con trỏ chuột thực tế trên màn hình
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;

            // Bắn tia laser quét xem có va chạm với BoxCollider động của ô cờ nào dưới đất không
            if (Physics.Raycast(ray, out hit, 100f))
            {
                TileData hitTile = hit.collider.GetComponent<TileData>();
                if (hitTile != null)
                {
                    // In log chằn chặn tọa độ ma trận ra màn hình Console để test runtime
                    Debug.Log($"<color=yellow>[Raycast Board] Đang chỉ vào ô tọa độ ma trận: ({hitTile.gridX}, {hitTile.gridY})</color>");

                    // Gọi hàm ra lệnh cho ô cờ đó tự rực sáng viền xanh dương nhận diện
                    hitTile.TriggerRaycastHover();
                }
            }
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!isDragging) return;
        isDragging = false;
        AnyCardIsDragging = false;
        Cursor.visible = true;

        // >>> QUAN TRỌNG: BẬT LẠI NHẬN CHUỘT NGAY LẬP TỨC ĐỂ KHÔNG BAO GIỜ BỊ ĐƠ BÀI <<<
        if (canvasGroup != null) canvasGroup.blocksRaycasts = true;

        // Tắt vùng sáng tầm đánh trên bàn cờ
        if (GridManager.Instance != null)
        {
            GridManager.Instance.HighlightCardAttackRange(false, cardData);
        }

        var deck = FindAnyObjectByType<DeckManager>();
        var mana = FindAnyObjectByType<ManaManager>();

        // 1. KIỂM TRA THẢ VÀO Ô HỦY BÀI (DiscardTestZone)
        List<RaycastResult> uiResults = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, uiResults);
        foreach (var result in uiResults)
        {
            if (result.gameObject != null && result.gameObject.name == "DiscardTestZone")
            {
                if (deck != null && cardData != null)
                {
                    if (mana != null) mana.CurrentPlayerMana -= cardData.energyCost;
                    deck.TriggerDiscardCardFromHand(this.gameObject, cardData);
                    return;
                }
            }
        }

        // 2. KIỂM TRA BẮN TIA RAYCAST 3D: THỰC THI CHIÊU THỨC THEO TẦM ĐÁNH
        if (Camera.main != null && cardData != null)
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;

            if (Physics.Raycast(ray, out hit, 100f))
            {
                // Dùng GetComponentInParent để thả trúng ô cờ hay thả trúng đầu quân Vua đều nhận!
                TileData targetTile = hit.collider.GetComponentInParent<TileData>();
                if (targetTile != null && GridManager.Instance != null)
                {
                    bool inRange = GridManager.Instance.IsTileInCardRange(cardData, targetTile);

                    // Ngoại lệ:
                    // - Lá tạo Giáp (PawnGuard): thả vào phe Ta (Player)
                    // - Hệ Mã (Knight): thả vào ô trống hoặc địch
                    // - Các lá còn lại: thả vào địch (Enemy)
                    bool isValidTarget = (cardData.skillPattern == SkillPattern.PawnGuard)
                        ? (targetTile.currentFaction == PieceFaction.Player)
                        : (cardData.cardSuit == CardSuit.Knight)
                            ? (targetTile.currentFaction != PieceFaction.Player)
                            : (targetTile.currentFaction == PieceFaction.Enemy);

                    if (inRange && isValidTarget && GridManager.Instance.ExecuteCardSkill(cardData, targetTile))
                    {
                        if (mana != null) mana.CurrentPlayerMana -= cardData.energyCost;
                        if (deck != null) deck.TriggerDiscardCardFromHand(this.gameObject, cardData);
                        return;
                    }
                }
            }
        }


        // 3. NẾU THẢ Ô TRỐNG HOẶC NGOÀI TẦM ĐÁNH: TRẢ LÁ BÀI VỀ KHAY AN TOÀN
        if (visualParent != null)
        {
            visualParent.localPosition = Vector3.zero;
            visualParent.localScale = Vector3.one;
            visualParent.localRotation = Quaternion.identity;
        }

        if (originalParent != null) transform.SetParent(originalParent);
        if (cardCanvas != null) cardCanvas.overrideSorting = false;
        if (deck != null) deck.RefreshHandLayout();
    }


    // Hàm để DeckManager gọi khi cần reset mạnh
    public void ForceResetVisual()
    {
        if (visualParent != null)
        {
            visualParent.localPosition = Vector3.zero;
            visualParent.localRotation = Quaternion.identity;
            visualParent.localScale = Vector3.one;
        }
        originalPosition = Vector3.zero;
        targetPosition = Vector3.zero;
        targetScale = Vector3.one;
    }

    public void LoadCardData()
    {
        if (cardData == null) return;

        if (nameText != null) nameText.text = cardData.GetFinalCardName();

        if (cardIconImage != null && cardData.cardIcon != null)
            cardIconImage.sprite = cardData.cardIcon;
    }
}