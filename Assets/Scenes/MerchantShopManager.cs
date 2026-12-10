using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MerchantShopManager : MonoBehaviour
{
    public static MerchantShopManager Instance;

    [Header("Giao Diện Cửa Hàng Thương Nhân")]
    public GameObject shopPanel;
    public TextMeshProUGUI shopStatusText;

    [Header("4 Ô Hàng Hóa Trong Shop (Giá 70 - 80 Vàng)")]
    public Button packBtn;                  // Ô 1: Gói Bài 1 Chọn 3
    public TextMeshProUGUI packBtnText;

    public Button removeChargeBtn;          // Ô 2: +1 Vé Xóa Bài
    public TextMeshProUGUI removeBtnText;

    public Button upgradeChargeBtn;         // Ô 3: +1 Vé Nâng Cấp
    public TextMeshProUGUI upgradeBtnText;

    public Button royalHealBtn;             // Ô 4: Chúc Phúc Hoàng Gia (+10 HP Vua)
    public TextMeshProUGUI healBtnText;

    [Header("Nút Chức Năng Dưới Đáy Shop")]
    public Button rerollShopBtn;            // Nút Reset Cửa Hàng (Tăng giá dần)
    public TextMeshProUGUI rerollBtnText;
    public Button showDeckBtn;              // Nút mở Deck Viewer để xài vé ngay
    public Button leaveShopBtn;             // Nút Rời Shop -> Sang Round mới

    [HideInInspector]
    public bool isOpeningPackFromShop = false; // Cờ đánh dấu đang mở Gói Bài mua từ Shop

    // Giá hiện tại của 4 món (Dao động quanh 70 - 80 Vàng mỗi lần mở/reset)
    private int pricePack = 70;
    private int priceRemove = 75;
    private int priceUpgrade = 80;
    private int priceHeal = 70;

    // Chi phí Reset cửa hàng: Bắt đầu 15 Vàng, mỗi lần bấm tăng thêm +15 Vàng
    private int baseRerollCost = 15;
    private int rerollStep = 15;
    private int currentRerollCount = 0;

    void Awake()
    {
        Instance = this;
        if (shopPanel != null) shopPanel.SetActive(false);

        if (packBtn != null) packBtn.onClick.AddListener(OnBuyCardPack);
        if (removeChargeBtn != null) removeChargeBtn.onClick.AddListener(OnBuyRemoveCharge);
        if (upgradeChargeBtn != null) upgradeChargeBtn.onClick.AddListener(OnBuyUpgradeCharge);
        if (royalHealBtn != null) royalHealBtn.onClick.AddListener(OnBuyRoyalHeal);
        if (rerollShopBtn != null) rerollShopBtn.onClick.AddListener(OnRerollShop);
        if (leaveShopBtn != null) leaveShopBtn.onClick.AddListener(CloseShopAndProceed);

        if (showDeckBtn != null)
        {
            showDeckBtn.onClick.AddListener(() =>
            {
                var deck = FindAnyObjectByType<DeckManager>();
                if (deck != null) deck.OpenDeckViewer();
            });
        }
    }

    // MỞ CỬA HÀNG MỚI (Mỗi 5 Round) -> Reset số lần Reroll về 0
    public void OpenMerchantShop()
    {
        currentRerollCount = 0;
        isOpeningPackFromShop = false;
        RestockShopItems();

        if (shopPanel != null)
        {
            shopPanel.transform.SetAsLastSibling();
            shopPanel.SetActive(true);
        }

        KeepPopupsOnTop();
        SetStatus("Thương Nhân Hoàng Gia đã tới! Hãy chọn vật phẩm cường hóa.");
    }

    // QUAY LẠI CỬA HÀNG SAU KHI MỞ XONG GÓI BÀI MUA TRONG SHOP
    public void ReturnToShopAfterPack()
    {
        isOpeningPackFromShop = false;
        if (shopPanel != null)
        {
            shopPanel.transform.SetAsLastSibling();
            shopPanel.SetActive(true);
        }
        KeepPopupsOnTop();
        SetStatus("<color=#00FFFF>Đã thêm bài mới từ Gói Pack! Ngài muốn mua gì nữa không?</color>");
    }

    void KeepPopupsOnTop()
    {
        var deck = FindAnyObjectByType<DeckManager>();
        if (deck != null && deck.deckViewerPanel != null)
            deck.deckViewerPanel.transform.SetAsLastSibling();
        if (CardPreviewManager.Instance != null)
            CardPreviewManager.Instance.transform.SetAsLastSibling();
    }

    // LÀM MỚI 4 MÓN HÀNG & RANDOM GIÁ XUNG QUANH 70 - 80 VÀNG
    void RestockShopItems()
    {
        pricePack = Random.Range(14, 17) * 5;     // 70, 75 hoặc 80 Vàng
        priceRemove = Random.Range(14, 17) * 5;   // 70, 75 hoặc 80 Vàng
        priceUpgrade = Random.Range(15, 17) * 5;  // 75 hoặc 80 Vàng
        priceHeal = Random.Range(14, 16) * 5;     // 70 hoặc 75 Vàng

        if (packBtn != null) packBtn.interactable = true;
        if (removeChargeBtn != null) removeChargeBtn.interactable = true;
        if (upgradeChargeBtn != null) upgradeChargeBtn.interactable = true;
        if (royalHealBtn != null) royalHealBtn.interactable = true;

        UpdateShopUI();
    }

    void UpdateShopUI()
    {
        if (packBtnText != null)
            packBtnText.text = (packBtn != null && packBtn.interactable)
                ? $"Gói Bài (1 Chọn 3)\n<color=#FFD700>{pricePack} Vàng</color>"
                : "<color=#888888>ĐÃ MUA</color>";

        if (removeBtnText != null)
            removeBtnText.text = (removeChargeBtn != null && removeChargeBtn.interactable)
                ? $"+1 Vé Xóa Bài\n<color=#FFD700>{priceRemove} Vàng</color>"
                : "<color=#888888>ĐÃ MUA</color>";

        if (upgradeBtnText != null)
            upgradeBtnText.text = (upgradeChargeBtn != null && upgradeChargeBtn.interactable)
                ? $"+1 Vé Nâng Cấp\n<color=#FFD700>{priceUpgrade} Vàng</color>"
                : "<color=#888888>ĐÃ MUA</color>";

        if (healBtnText != null)
            healBtnText.text = (royalHealBtn != null && royalHealBtn.interactable)
                ? $"Chúc Phúc (+10 HP)\n<color=#FFD700>{priceHeal} Vàng</color>"
                : "<color=#888888>ĐÃ MUA</color>";

        int currentRerollPrice = baseRerollCost + (currentRerollCount * rerollStep);
        if (rerollBtnText != null)
            rerollBtnText.text = $"Reset Cửa Hàng (<color=#FFD700>{currentRerollPrice} Vàng</color>)";
    }

    // 1. MUA GÓI BÀI 1 CHỌN 3
    void OnBuyCardPack()
    {
        if (GoldManager.Instance == null || !GoldManager.Instance.SpendGold(pricePack))
        {
            SetStatus($"<color=red>Không đủ {pricePack} Vàng để mua Gói Bài!</color>");
            return;
        }

        if (packBtn != null) packBtn.interactable = false;
        UpdateShopUI();

        isOpeningPackFromShop = true;
        if (shopPanel != null) shopPanel.SetActive(false);

        if (CardRewardManager.Instance != null)
        {
            CardRewardManager.Instance.ShowPostBattleCardDraft();
        }
    }

    // 2. MUA +1 VÉ XÓA BÀI
    void OnBuyRemoveCharge()
    {
        if (GoldManager.Instance == null || !GoldManager.Instance.SpendGold(priceRemove))
        {
            SetStatus($"<color=red>Không đủ {priceRemove} Vàng để mua Vé Xóa Bài!</color>");
            return;
        }

        var deck = FindAnyObjectByType<DeckManager>();
        if (deck != null) deck.removeCharges++;

        if (removeChargeBtn != null) removeChargeBtn.interactable = false;
        UpdateShopUI();
        SetStatus("<color=#FF6B6B>Đã mua +1 Vé Xóa Bài! Bấm 'Show the deck' để sử dụng.</color>");
    }

    // 3. MUA +1 VÉ NÂNG CẤP
    void OnBuyUpgradeCharge()
    {
        if (GoldManager.Instance == null || !GoldManager.Instance.SpendGold(priceUpgrade))
        {
            SetStatus($"<color=red>Không đủ {priceUpgrade} Vàng để mua Vé Nâng Cấp!</color>");
            return;
        }

        var deck = FindAnyObjectByType<DeckManager>();
        if (deck != null) deck.upgradeCharges++;

        if (upgradeChargeBtn != null) upgradeChargeBtn.interactable = false;
        UpdateShopUI();
        SetStatus("<color=#FFD700>Đã mua +1 Vé Nâng Cấp! Bấm 'Show the deck' để sử dụng.</color>");
    }

    // 4. MUA CHÚC PHÚC HOÀNG GIA (+10 HP CHO VUA TA)
    void OnBuyRoyalHeal()
    {
        if (GoldManager.Instance == null || !GoldManager.Instance.SpendGold(priceHeal))
        {
            SetStatus($"<color=red>Không đủ {priceHeal} Vàng để nhận Chúc Phúc!</color>");
            return;
        }

        if (GridManager.Instance != null)
        {
            GridManager.Instance.savedPlayerKingHP = Mathf.Min(
                GridManager.Instance.maxPlayerKingHP,
                GridManager.Instance.savedPlayerKingHP + 10
            );
        }

        TileData[] allTiles = FindObjectsByType<TileData>(FindObjectsSortMode.None);
        foreach (TileData tile in allTiles)
        {
            if (tile.currentFaction == PieceFaction.Player && tile.currentPiece == PieceType.King)
            {
                tile.currentPieceHP = GridManager.Instance.savedPlayerKingHP;
                tile.UpdateHealthVisual();
                break;
            }
        }

        if (royalHealBtn != null) royalHealBtn.interactable = false;
        UpdateShopUI();
        SetStatus("<color=lime>Chúc Phúc Hoàng Gia: Vua Ta đã hồi +10 HP!</color>");
    }

    // NÚT RESET CỬA HÀNG (TĂNG GIÁ DẦN MỖI LẦN BẤM)
    void OnRerollShop()
    {
        int rerollCost = baseRerollCost + (currentRerollCount * rerollStep);
        if (GoldManager.Instance == null || !GoldManager.Instance.SpendGold(rerollCost))
        {
            SetStatus($"<color=red>Không đủ {rerollCost} Vàng để Reset Cửa Hàng!</color>");
            return;
        }

        currentRerollCount++;
        RestockShopItems();
        SetStatus($"<color=#00FFFF>Đã làm mới quầy hàng! (Lần Reset tiếp theo: {baseRerollCost + currentRerollCount * rerollStep} Vàng)</color>");
    }

    void SetStatus(string msg)
    {
        if (shopStatusText != null) shopStatusText.text = msg;
    }

    // RỜI CỬA HÀNG -> BƯỚC SANG ROUND MỚI
    public void CloseShopAndProceed()
    {
        if (shopPanel != null) shopPanel.SetActive(false);
        if (GridManager.Instance != null)
        {
            GridManager.Instance.ProceedToNextRound();
        }
    }
}
