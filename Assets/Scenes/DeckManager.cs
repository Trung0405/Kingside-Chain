using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DeckManager : MonoBehaviour
{
    [Header("Mẫu hiển thị (Prefab)")]
    public GameObject cardUiPrefab;
    public Transform cardHandParent;

    [Header("Kho dữ liệu bộ bài")]
    public List<CardData> masterDeck = new List<CardData>();

    private List<CardData> drawPile = new List<CardData>();
    private List<CardData> cardsOnHandData = new List<CardData>();
    private List<CardData> discardPile = new List<CardData>();

    [Header("Cấu hình số lượng rút")]
    public int startingHandSize = 5;
    public int normalTurnHandSize = 1;

    [Header("Giao Diện Số Lượng Bộ Bài")]
    public TextMeshProUGUI drawPileCountText;

    [Header("Giao Diện Số Lượng Bài Trên Tay")]
    public TextMeshProUGUI handCountText;

    [Header("Hiệu Ứng Chồng Bài Rút")]
    public RectTransform drawPileImageRt;

    private List<GameObject> spawnedCardObjects = new List<GameObject>();

    public enum TurnFaction { Player, Enemy }

    [Header("Hệ Thống Lượt Đấu (Baldur's Gate Style)")]
    public TurnFaction currentTurn = TurnFaction.Player;
    public TextMeshProUGUI turnNotificationText;

    [Header("Bộ Đếm Lượt Trận Đấu (Turn Counter)")]
    public TextMeshProUGUI turnCountText; // Kéo ô chữ hiển thị số lượt hành động vào đây
    public int currentTurnCount = 1;     // Khởi đầu trận đấu mặc định luôn là Turn 1

    [Header("Giao Diện Xem Toàn Bộ Bộ Bài (Deck Viewer)")]
    public GameObject deckViewerPanel;      // Khung nền đen che màn hình khi xem bài
    public Transform deckViewerContent;     // Khung lưới chứa các lá bài bên trong ScrollView
    public TextMeshProUGUI deckViewerTitle; // Tiêu đề (VD: "BỘ BÀI HIỆN TẠI (12 LÁ)")

    private List<GameObject> previewCardObjects = new List<GameObject>();

    public static bool IsPlayerTurn = true; // Biến tĩnh bọc giáp chuột toàn hệ thống

    [Header("Hệ Thống Vé Nâng Cấp & Xóa Bài (Dùng Trong Deck Viewer)")]
    public int upgradeCharges = 1;          // Đầu game tặng sẵn 1 lượt Nâng Cấp (+1)
    public int removeCharges = 1;           // Đầu game tặng sẵn 1 lượt Xóa Bài
    public Button viewerUpgradeButton;      // Kéo nút "Nâng Cấp" trong DeckViewerPanel vào đây
    public TextMeshProUGUI upgradeBtnText;  // Chữ trên nút Nâng Cấp
    public Button viewerRemoveButton;       // Kéo nút "Xóa Bài" trong DeckViewerPanel vào đây
    public TextMeshProUGUI removeBtnText;   // Chữ trên nút Xóa Bài
    public TextMeshProUGUI chargeCounterText; // Kéo ô chữ hiển thị số Vé vào đây

    private CardData currentlySelectedViewerCard; // Lưu lá bài đang được bấm chọn trong Viewer

    void Start()
    {
        if (deckViewerPanel != null) deckViewerPanel.SetActive(false);

        InitializeBattleDeck();
    }

    void Update()
    {
        if (drawPileImageRt != null)
        {
            drawPileImageRt.localScale = Vector3.Lerp(drawPileImageRt.localScale, Vector3.one, Time.deltaTime * 12f);
        }

        // Cập nhật liên tục số Vé Nâng Cấp & Xóa Bài mỗi khi DeckViewerPanel đang mở
        if (deckViewerPanel != null && deckViewerPanel.activeSelf && chargeCounterText != null)
        {
            chargeCounterText.text = $"Vé Nâng Cấp: <color=#FFD700>{upgradeCharges}</color>   |   Vé Xóa Bài: <color=#FF6B6B>{removeCharges}</color>";
        }
    }

    void InitializeBattleDeck()
    {
        if (masterDeck == null || masterDeck.Count == 0) return;

        drawPile = new List<CardData>(masterDeck);
        discardPile.Clear();
        cardsOnHandData.Clear();
        spawnedCardObjects.Clear();

        ShuffleDeck(drawPile);
        IsPlayerTurn = true;
        currentTurn = TurnFaction.Player;
        DrawCards(startingHandSize);
    }

    void ShuffleDeck(List<CardData> listToShuffle)
    {
        for (int i = listToShuffle.Count - 1; i > 0; i--)
        {
            int randomIndex = Random.Range(0, i + 1);
            CardData temp = listToShuffle[i];
            listToShuffle[i] = listToShuffle[randomIndex];
            listToShuffle[randomIndex] = temp;
        }
    }

    // Hàm Backend: Tính tổng số Mana tiêu hao của tất cả các lá bài trên tay
    public int GetTotalHandCost()
    {
        int totalCost = 0;
        foreach (CardData card in cardsOnHandData)
        {
            if (card != null) totalCost += card.energyCost;
        }
        return totalCost;
    }

    public void DrawCards(int amountToDraw)
    {
        if (!IsPlayerTurn) return;

        for (int i = 0; i < amountToDraw; i++)
        {
            // KHI CHỒNG BÀI RÚT CẠN VỀ 0 -> XẢ SẠCH TAY, XÁO MỘ BÀI VÀ BỐC NGAY 5 LÁ MỚI!
            if (drawPile.Count == 0)
            {
                foreach (CardData card in cardsOnHandData)
                {
                    if (card != null) discardPile.Add(card);
                }
                cardsOnHandData.Clear();

                for (int j = spawnedCardObjects.Count - 1; j >= 0; j--)
                {
                    if (spawnedCardObjects[j] != null) Destroy(spawnedCardObjects[j]);
                }
                spawnedCardObjects.Clear();

                if (discardPile.Count > 0)
                {
                    drawPile = new List<CardData>(discardPile);
                    discardPile.Clear();
                    ShuffleDeck(drawPile);
                }
                else
                {
                    break;
                }

                if (drawPileCountText != null) drawPileCountText.text = drawPile.Count.ToString();
                DrawCards(startingHandSize); // Bốc ngay 5 lá mới
                return;
            }

            // Rút từng lá bình thường khi chồng bài vẫn còn
            CardData drawnCard = drawPile[0];
            drawPile.RemoveAt(0);
            cardsOnHandData.Add(drawnCard);

            GameObject newCardObj = Instantiate(cardUiPrefab, cardHandParent);
            newCardObj.name = $"HandCard_{drawnCard.cardName}";
            spawnedCardObjects.Add(newCardObj);

            CardDisplay display = newCardObj.GetComponent<CardDisplay>();
            if (display != null)
            {
                display.cardData = drawnCard;
                display.LoadCardData();
            }
        }

        if (drawPileCountText != null) drawPileCountText.text = drawPile.Count.ToString();
        RefreshHandLayout();
    }


    public void RefreshHandLayout()
    {
        spawnedCardObjects.RemoveAll(obj => obj == null);
        List<RectTransform> handCards = new List<RectTransform>();
        foreach (var obj in spawnedCardObjects)
        {
            if (obj == null || obj.transform.parent != cardHandParent) continue;
            var rt = obj.GetComponent<RectTransform>();
            if (rt != null) handCards.Add(rt);
        }

        int cardCount = handCards.Count;
        if (cardCount == 0)
        {
            UpdateHandCountUI();
            return;
        }

        float maxSpreadWidth = 800f;
        float minSpacing = 68f;
        float idealSpacing = 92f;
        float arcHeight = 38f;
        float maxRotation = 24f; // Bo cong dốc chuẩn của Trung

        float spacing = idealSpacing;
        float totalWidth = (cardCount - 1) * spacing;

        if (totalWidth > maxSpreadWidth)
        {
            spacing = Mathf.Max(minSpacing, maxSpreadWidth / Mathf.Max(1, cardCount - 1));
            totalWidth = (cardCount - 1) * spacing;
        }

        float startX = -totalWidth / 2f;

        for (int i = 0; i < cardCount; i++)
        {
            RectTransform rt = handCards[i];
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.localScale = Vector3.one;

            float t = (cardCount == 1) ? 0f : (-1f + (i * 2f / (cardCount - 1)));
            float posX = startX + i * spacing;
            float posY = (1f - t * t) * arcHeight;
            float rotZ = -t * maxRotation;

            rt.anchoredPosition = new Vector2(posX, posY);
            rt.localRotation = Quaternion.Euler(0f, 0f, rotZ);

            var display = rt.GetComponent<CardDisplay>();
            if (display != null) display.ForceResetVisual();

            rt.SetSiblingIndex(i);
        }

        UpdateHandCountUI();
    }

    public void UpdateHandCountUI()
    {
        if (handCountText == null) return;
        int currentHandSize = spawnedCardObjects.Count;
        handCountText.text = $"Cards: {currentHandSize}/12";
        handCountText.color = (currentHandSize >= 11) ? new Color(1f, 0.2f, 0.2f, 1f) : new Color(0.85f, 0.85f, 0.85f, 1f);
    }

    // HÀM CHỐT HẠ: Luân chuyển Turn hành động giả lập Baldur's Gate
    public void EndTurn()
    {
        if (currentTurn == TurnFaction.Enemy) return;

        currentTurn = TurnFaction.Enemy;
        IsPlayerTurn = false;

        if (turnNotificationText != null) turnNotificationText.text = "<color=red>LƯỢT ĐỐI PHƯƠNG</color>";

        // Sau 1 giây: Cho toàn bộ quân Địch tiến công hoặc chém Vua Ta
        Invoke(nameof(TriggerEnemyAI), 1f);

        // Sau 2 giây: Trả lượt về cho phe Ta
        Invoke(nameof(StartPlayerTurn), 2f);
    }

    void TriggerEnemyAI()
    {
        if (GridManager.Instance != null)
        {
            GridManager.Instance.ExecuteEnemyTurnAI();
        }
    }
 

    void StartPlayerTurn()
    {
        currentTurn = TurnFaction.Player;
        IsPlayerTurn = true;

        if (ManaManager.Instance != null) ManaManager.Instance.ResetManaForNewTurn();
        if (turnNotificationText != null) turnNotificationText.text = "<color=green>LƯỢT PHE TA</color>";

        // Quay lại lượt ta mới thực hiện bốc bài!
        DrawCards(normalTurnHandSize);

        // >>> ĐOẠN ĐẾM LƯỢT CHIẾN TRƯỜNG DYNAMIC TẠI ĐÂY NHA TRUNG <<<
        currentTurnCount++; // Tự động tăng tiến số Turn khi lượt mới quay về phe ta
        if (turnCountText != null)
        {
            // Ép chuỗi kí tự phẳng lì gọn gàng: "Lượt: 2" màu xanh Cyan neon đồng bộ 100%!
            turnCountText.text = $"Lượt: <color=#00FFFF>{currentTurnCount}</color>";
        }
        Debug.Log($"<color=cyan>[Turn System] Trận đấu bước sang lượt hành động thứ: {currentTurnCount}</color>");
    }

    // Hàm dọn mảng khi ném bài vào ô hủy DiscardTestZone
    public void TriggerDiscardCardFromHand(GameObject cardObject, CardData cardData)
    {
        cardsOnHandData.Remove(cardData);
        spawnedCardObjects.Remove(cardObject);
        discardPile.Add(cardData);
        Destroy(cardObject);
        RefreshHandLayout();
    }

    // HÀM BACKEND: Kích hoạt Buff Hậu Thường (+1 cấp cộng dồn cho toàn bộ bài trên tay)
    public void TriggerQueenBuffOnHand()
    {
        if (cardsOnHandData == null || cardsOnHandData.Count == 0) return;

        foreach (CardData card in cardsOnHandData)
        {
            if (card != null)
            {
                card.queenBuffLevel++; // Cộng dồn cấp độ lên +1, +2, +3...
            }
        }

        foreach (GameObject cardObj in spawnedCardObjects)
        {
            if (cardObj != null)
            {
                CardDisplay display = cardObj.GetComponent<CardDisplay>();
                if (display != null) display.LoadCardData();
            }
        }

        Debug.Log("<color=yellow>[Buff Hậu Thường] Đã cộng thêm +1 cấp cường hóa cho các lá bài trên tay!</color>");
    }

    // HÀM BACKEND: Kích hoạt Buff Hậu Đặc Biệt (Evolution kiểu Vampire Survivors)
    public void TriggerSpecialQueenEvolution()
    {
        if (cardsOnHandData == null || cardsOnHandData.Count == 0) return;

        foreach (CardData card in cardsOnHandData)
        {
            if (card != null && !card.isEvolved)
            {
                card.isEvolved = true; // Tiến hóa lá bài, tự động bảo toàn toàn bộ cấp độ (+1..+5) cũ!
            }
        }

        // Cập nhật lại giao diện của các lá bài đang cầm trên tay
        foreach (GameObject cardObj in spawnedCardObjects)
        {
            if (cardObj != null)
            {
                CardDisplay display = cardObj.GetComponent<CardDisplay>();
                if (display != null) display.LoadCardData();
            }
        }

        Debug.Log("<color=#FF4500>[Buff Hậu Đặc Biệt] Toàn bộ thẻ bài trên tay đã TIẾN HÓA sang dạng tối thượng!</color>");
    }

    // HÀM TIỆN ÍCH: Đặt lại bộ đếm lượt trận đấu về 1 mỗi khi bước sang Round mới
    public void ResetTurnCounter()
    {
        currentTurnCount = 1;
        if (turnCountText != null)
        {
            turnCountText.text = $"Lượt: <color=#00FFFF>{currentTurnCount}</color>";
        }
        Debug.Log("<color=cyan>[Turn System] Đã đặt lại bộ đếm về Lượt: 1 cho Round mới!</color>");
    }

    // HÀM TIỆN ÍCH: Thu hồi bài về bộ gốc, xáo lại và bốc 5 lá mới cho Round tiếp theo (giữ nguyên Buff Hậu)
    public void StartNewRoundDeck()
    {
        foreach (GameObject obj in spawnedCardObjects)
        {
            if (obj != null) Destroy(obj);
        }
        spawnedCardObjects.Clear();
        cardsOnHandData.Clear();
        discardPile.Clear();

        drawPile = new List<CardData>(masterDeck);
        ShuffleDeck(drawPile);
        DrawCards(startingHandSize); // Bốc đủ 5 lá đầu trận
    }

    public void OpenDeckViewer()
    {
        if (deckViewerPanel == null || deckViewerContent == null || cardUiPrefab == null) return;

        foreach (GameObject obj in previewCardObjects)
        {
            if (obj != null) Destroy(obj);
        }
        previewCardObjects.Clear();

        if (CardPreviewManager.Instance != null)
            CardPreviewManager.Instance.HidePreview();

        if (deckViewerTitle != null)
        {
            deckViewerTitle.text = $"BỘ BÀI HIỆN TẠI (<color=#00FFFF>{masterDeck.Count}</color> LÁ) - <size=65%><i>(Bấm vào lá bài để soi chi tiết)</i></size>";
        }

        foreach (CardData card in masterDeck)
        {
            if (card == null) continue;

            GameObject previewObj = Instantiate(cardUiPrefab, deckViewerContent);
            previewObj.name = $"Preview_{card.cardName}";
            previewCardObjects.Add(previewObj);

            CardDisplay display = previewObj.GetComponent<CardDisplay>();
            if (display != null)
            {
                display.cardData = card;
                display.LoadCardData();
                display.enabled = false;
            }

            Image cardBg = previewObj.GetComponentInChildren<Image>();
            if (cardBg != null)
            {
                cardBg.color = Color.white;
                Outline outline = cardBg.gameObject.GetComponent<Outline>();
                if (outline == null) outline = cardBg.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(1f, 1f, 1f, 0.9f);
                outline.effectDistance = new Vector2(3f, -3f);
            }

            // Gắn sự kiện click vào lá bài trong lưới để bật bảng CardPreviewManager
            Button btn = previewObj.GetComponent<Button>();
            if (btn == null) btn = previewObj.AddComponent<Button>();

            CardData clickedCard = card;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => ShowCardDetailInViewer(clickedCard));
        }

        deckViewerPanel.SetActive(true);
    }

    void ShowCardDetailInViewer(CardData card)
    {
        if (card == null || CardPreviewManager.Instance == null) return;

        // Kéo bảng CardPreviewManager nổi lên trên cùng của Canvas (đè lên trên DeckViewerPanel)
        CardPreviewManager.Instance.transform.SetAsLastSibling();
        CardPreviewManager.Instance.ShowPreview(card);
    }

    public void CloseDeckViewer()
    {
        if (deckViewerPanel != null) deckViewerPanel.SetActive(false);

        if (CardPreviewManager.Instance != null)
            CardPreviewManager.Instance.HidePreview();
    }

    // 2. MỞ XEM MỘ BÀI ĐÃ ĐÁNH (Gắn vào chồng bài bỏ góc phải)
    public void OpenDiscardPileViewer()
    {
        ShowCardListInViewer(discardPile, "MỘ BÀI ĐÃ DÙNG");
    }

    // 3. HÀM DÙNG CHUNG HIỂN THỊ DANH SÁCH BÀI LÊN LƯỚI VIEWER
    void ShowCardListInViewer(List<CardData> targetList, string titleName)
    {
        if (deckViewerPanel == null || deckViewerContent == null || cardUiPrefab == null || targetList == null) return;

        foreach (GameObject obj in previewCardObjects)
        {
            if (obj != null) Destroy(obj);
        }
        previewCardObjects.Clear();

        if (CardPreviewManager.Instance != null)
            CardPreviewManager.Instance.HidePreview();

        if (deckViewerTitle != null)
        {
            if (targetList.Count == 0)
            {
                deckViewerTitle.text = $"{titleName} (<color=#FFD700>0 LÁ - ĐANG TRỐNG</color>)";
            }
            else
            {
                deckViewerTitle.text = $"{titleName} (<color=#00FFFF>{targetList.Count}</color> LÁ) - <size=65%><i>(Bấm vào lá bài để soi chi tiết)</i></size>";
            }
        }

        foreach (CardData card in targetList)
        {
            if (card == null) continue;

            GameObject previewObj = Instantiate(cardUiPrefab, deckViewerContent);
            previewObj.name = $"Preview_{card.cardName}";
            previewCardObjects.Add(previewObj);

            CardDisplay display = previewObj.GetComponent<CardDisplay>();
            if (display != null)
            {
                display.cardData = card;
                display.LoadCardData();
                display.enabled = false;
            }

            Image cardBg = previewObj.GetComponentInChildren<Image>();
            if (cardBg != null)
            {
                cardBg.color = Color.white;
                Outline outline = cardBg.gameObject.GetComponent<Outline>();
                if (outline == null) outline = cardBg.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(1f, 1f, 1f, 0.9f);
                outline.effectDistance = new Vector2(3f, -3f);
            }

            Button btn = previewObj.GetComponent<Button>();
            if (btn == null) btn = previewObj.AddComponent<Button>();

            CardData clickedCard = card;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => ShowCardDetailInViewer(clickedCard));
        }

        deckViewerPanel.SetActive(true);
    }

    // 3. HÀM DÙNG CHUNG HIỂN THỊ DANH SÁCH BÀI LÊN LƯỚI VIEWER
    void ShowCardListInViewer(List<CardData> targetList, string titleName, bool allowModify)
    {
        if (deckViewerPanel == null || deckViewerContent == null || cardUiPrefab == null || targetList == null) return;

        foreach (GameObject obj in previewCardObjects)
        {
            if (obj != null) Destroy(obj);
        }
        previewCardObjects.Clear();

        currentlySelectedViewerCard = null;
        if (CardPreviewManager.Instance != null)
            CardPreviewManager.Instance.HidePreview();

        // Cập nhật trạng thái 2 nút Nâng Cấp / Xóa Bài
        UpdateViewerActionButtons(allowModify);

        if (deckViewerTitle != null)
        {
            if (targetList.Count == 0)
                deckViewerTitle.text = $"{titleName} (<color=#FFD700>0 LÁ - ĐANG TRỐNG</color>)";
            else
                deckViewerTitle.text = $"{titleName} (<color=#00FFFF>{targetList.Count}</color> LÁ) - <size=65%><i>(Bấm vào lá bài để chọn)</i></size>";
        }

        foreach (CardData card in targetList)
        {
            if (card == null) continue;

            GameObject previewObj = Instantiate(cardUiPrefab, deckViewerContent);
            previewObj.name = $"Preview_{card.cardName}";
            previewCardObjects.Add(previewObj);

            CardDisplay display = previewObj.GetComponent<CardDisplay>();
            if (display != null)
            {
                display.cardData = card;
                display.LoadCardData();
                display.enabled = false;
            }

            Image cardBg = previewObj.GetComponentInChildren<Image>();
            if (cardBg != null)
            {
                cardBg.color = Color.white;
                Outline outline = cardBg.gameObject.GetComponent<Outline>();
                if (outline == null) outline = cardBg.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(1f, 1f, 1f, 0.9f);
                outline.effectDistance = new Vector2(3f, -3f);
            }

            Button btn = previewObj.GetComponent<Button>();
            if (btn == null) btn = previewObj.AddComponent<Button>();

            CardData clickedCard = card;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => SelectCardInViewer(clickedCard, allowModify));
        }

        deckViewerPanel.SetActive(true);
    }

    // CHỌN 1 LÁ BÀI TRONG LƯỚI ĐỂ SOI CHI TIẾT & KÍCH HOẠT NÚT NÂNG CẤP / XÓA
    void SelectCardInViewer(CardData card, bool allowModify)
    {
        if (card == null) return;
        currentlySelectedViewerCard = card;

        if (CardPreviewManager.Instance != null)
        {
            CardPreviewManager.Instance.ShowPreview(card);
        }

        UpdateViewerActionButtons(allowModify);
    }

    // CẬP NHẬT GIAO DIỆN & KHÓA/MỞ 2 NÚT NÂNG CẤP - XÓA BÀI
    void UpdateViewerActionButtons(bool allowModify)
    {
        if (chargeCounterText != null)
        {
            chargeCounterText.gameObject.SetActive(allowModify);
            chargeCounterText.text = $"Vé Nâng Cấp: <color=#FFD700>{upgradeCharges}</color>   |   Vé Xóa Bài: <color=#FF6B6B>{removeCharges}</color>";
        }

        if (viewerUpgradeButton != null)
        {
            viewerUpgradeButton.gameObject.SetActive(allowModify);
            bool canUpgrade = allowModify && (currentlySelectedViewerCard != null) && (upgradeCharges > 0) &&
                              (currentlySelectedViewerCard.queenBuffLevel < currentlySelectedViewerCard.maxNormalBuffLevel);
            viewerUpgradeButton.interactable = canUpgrade;
            if (upgradeBtnText != null) upgradeBtnText.text = "Upgrade (+1)";
        }

        if (viewerRemoveButton != null)
        {
            viewerRemoveButton.gameObject.SetActive(allowModify);
            bool canRemove = allowModify && (currentlySelectedViewerCard != null) && (removeCharges > 0) && (masterDeck.Count > 5);
            viewerRemoveButton.interactable = canRemove;
            if (removeBtnText != null) removeBtnText.text = "Remove";
        }
    }


    // HÀM GẮN VÀO NÚT "NÂNG CẤP" TRONG DECK VIEWER
    public void OnClickUpgradeSelectedCard()
    {
        if (currentlySelectedViewerCard == null || upgradeCharges <= 0) return;
        if (currentlySelectedViewerCard.queenBuffLevel >= currentlySelectedViewerCard.maxNormalBuffLevel) return;

        upgradeCharges--;
        currentlySelectedViewerCard.AddNormalQueenBuff();

        // Cập nhật lại thẻ xem trước bên phải & làm mới lưới Deck Viewer
        if (CardPreviewManager.Instance != null)
            CardPreviewManager.Instance.ShowPreview(currentlySelectedViewerCard);

        CardData keepSelected = currentlySelectedViewerCard;
        OpenDeckViewer();
        SelectCardInViewer(keepSelected, true);
    }

    // HÀM GẮN VÀO NÚT "XÓA BÀI" TRONG DECK VIEWER
    public void OnClickRemoveSelectedCard()
    {
        if (currentlySelectedViewerCard == null || removeCharges <= 0 || masterDeck.Count <= 5) return;

        removeCharges--;
        masterDeck.Remove(currentlySelectedViewerCard);
        drawPile.Remove(currentlySelectedViewerCard); // Xóa luôn khỏi chồng bài rút nếu đang nằm trong đó

        if (drawPileCountText != null)
            drawPileCountText.text = drawPile.Count.ToString();

        currentlySelectedViewerCard = null;
        if (CardPreviewManager.Instance != null)
            CardPreviewManager.Instance.HidePreview();

        OpenDeckViewer();
    }

}
