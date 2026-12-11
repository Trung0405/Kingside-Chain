using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MerchantShopManager : MonoBehaviour
{
    public static MerchantShopManager Instance;

    [Header("Giao Diện Cửa Hàng Thương Nhân")]
    public GameObject shopPanel;
    public TextMeshProUGUI shopStatusText;

    [Header("Cột Trái Trên: 3 Gói Pack (70 - 80 Vàng)")]
    public Button[] packButtons;            // Kéo 3 nút Pack vào đây (Size = 3)
    public TextMeshProUGUI[] packBtnTexts;  // Kéo 3 ô chữ của 3 nút Pack vào đây (Size = 3)

    [Header("Cột Trái Dưới: Dịch Vụ & Hồi Phục")]
    public Button removeChargeBtn;          // +1 Vé Xóa Bài
    public TextMeshProUGUI removeBtnText;

    public Button upgradeChargeBtn;         // +1 Vé Nâng Cấp
    public TextMeshProUGUI upgradeBtnText;

    public Button royalHealBtn;             // Chúc Phúc Hoàng Gia (+10 HP)
    public TextMeshProUGUI healBtnText;

    public Button rerollShopBtn;            // Nút Reset Cửa Hàng (Tăng giá dần)
    public TextMeshProUGUI rerollBtnText;

    [Header("Góc Dưới Bên Phải: Điều Hướng")]
    public Button showDeckBtn;              // Nút "Xem Deck"
    public Button leaveShopBtn;             // Nút "Cút" (Rời Shop -> Round mới)

    [HideInInspector]
    public bool isOpeningPackFromShop = false;

    private int[] packPrices = new int[3] { 70, 75, 80 };
    private int priceRemove = 75;
    private int priceUpgrade = 80;
    private int priceHeal = 70;

    private int baseRerollCost = 15;
    private int rerollStep = 15;
    private int currentRerollCount = 0;

    void Awake()
    {
        Instance = this;
        if (shopPanel != null) shopPanel.SetActive(false);

        // Gắn sự kiện cho 3 gói Pack ở Cột Trái Trên
        if (packButtons != null)
        {
            for (int i = 0; i < packButtons.Length; i++)
            {
                if (packButtons[i] == null) continue;
                int index = i;
                packButtons[i].onClick.RemoveAllListeners();
                packButtons[i].onClick.AddListener(() => OnBuyCardPack(index));
            }
        }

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
        SetStatus("Thương Nhân Hoàng Gia đã tới! Mời Đức Vua chọn đồ.");
    }

    public void ReturnToShopAfterPack()
    {
        isOpeningPackFromShop = false;
        if (shopPanel != null)
        {
            shopPanel.transform.SetAsLastSibling();
            shopPanel.SetActive(true);
        }
        KeepPopupsOnTop();
        SetStatus("<color=#00FFFF>Đã mở xong Gói Pack! Ngài muốn mua thêm gì nữa không?</color>");
    }

    void KeepPopupsOnTop()
    {
        var deck = FindAnyObjectByType<DeckManager>();
        if (deck != null && deck.deckViewerPanel != null)
            deck.deckViewerPanel.transform.SetAsLastSibling();
        if (CardPreviewManager.Instance != null)
            CardPreviewManager.Instance.transform.SetAsLastSibling();
    }

    void RestockShopItems()
    {
        // Random giá 70, 75 hoặc 80 Vàng cho từng gói trong 3 gói Pack
        if (packButtons != null)
        {
            for (int i = 0; i < packButtons.Length; i++)
            {
                if (i < packPrices.Length)
                    packPrices[i] = Random.Range(14, 17) * 5;
                if (packButtons[i] != null)
                    packButtons[i].interactable = true;
            }
        }

        priceRemove = Random.Range(14, 17) * 5;
        priceUpgrade = Random.Range(15, 17) * 5;
        priceHeal = Random.Range(14, 16) * 5;

        if (removeChargeBtn != null) removeChargeBtn.interactable = true;
        if (upgradeChargeBtn != null) upgradeChargeBtn.interactable = true;
        if (royalHealBtn != null) royalHealBtn.interactable = true;

        UpdateShopUI();
    }

    void UpdateShopUI()
    {
        if (packButtons != null && packBtnTexts != null)
        {
            for (int i = 0; i < packButtons.Length; i++)
            {
                if (i >= packBtnTexts.Length || packBtnTexts[i] == null) continue;
                bool isAvailable = (packButtons[i] != null && packButtons[i].interactable);
                int price = (i < packPrices.Length) ? packPrices[i] : 75;

                packBtnTexts[i].text = isAvailable
                    ? $"Gói Bài #{i + 1}\n<size=80%>(1 Chọn 3)</size>\n<color=#FFD700>{price} Vàng</color>"
                    : "<color=#888888>ĐÃ MUA</color>";
            }
        }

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
                ? $"Hồi +10 HP Vua\n<color=#FFD700>{priceHeal} Vàng</color>"
                : "<color=#888888>ĐÃ MUA</color>";

        int currentRerollPrice = baseRerollCost + (currentRerollCount * rerollStep);
        if (rerollBtnText != null)
            rerollBtnText.text = $"Reset Shop (<color=#FFD700>{currentRerollPrice} Vàng</color>)";
    }

    void OnBuyCardPack(int index)
    {
        int price = (index < packPrices.Length) ? packPrices[index] : 75;
        if (GoldManager.Instance == null || !GoldManager.Instance.SpendGold(price))
        {
            SetStatus($"<color=red>Không đủ {price} Vàng để mua Gói Bài #{index + 1}!</color>");
            return;
        }

        if (packButtons != null && index < packButtons.Length && packButtons[index] != null)
            packButtons[index].interactable = false;

        UpdateShopUI();
        isOpeningPackFromShop = true;
        if (shopPanel != null) shopPanel.SetActive(false);

        if (CardRewardManager.Instance != null)
        {
            CardRewardManager.Instance.ShowPostBattleCardDraft();
        }
    }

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
        SetStatus("<color=#FF6B6B>Đã mua +1 Vé Xóa Bài! Bấm 'Xem Deck' để sử dụng.</color>");
    }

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
        SetStatus("<color=#FFD700>Đã mua +1 Vé Nâng Cấp! Bấm 'Xem Deck' để sử dụng.</color>");
    }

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
        SetStatus($"<color=#00FFFF>Đã làm mới quầy hàng! (Lần Reset tiếp: {baseRerollCost + currentRerollCount * rerollStep} Vàng)</color>");
    }

    void SetStatus(string msg)
    {
        if (shopStatusText != null) shopStatusText.text = msg;
    }

    public void CloseShopAndProceed()
    {
        if (shopPanel != null) shopPanel.SetActive(false);
        if (GridManager.Instance != null)
        {
            GridManager.Instance.ProceedToNextRound();
        }
    }
}

