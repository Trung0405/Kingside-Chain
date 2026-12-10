using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CardRewardManager : MonoBehaviour
{
    public static CardRewardManager Instance;

    [Header("Kho Bài Mẫu Có Thể Rơi Ra Sau Trận")]
    public List<CardData> allAvailableCards; // Kéo tất cả các file CardData (Tốt, Mã, Tượng, Xe...) vào đây

    [Header("Giao Diện Bảng Chọn 1 Trong 3 Lá Bài")]
    public GameObject rewardPanel;
    public Button[] cardOptionButtons;          // 3 nút chọn 3 lá bài
    public TextMeshProUGUI[] cardTitles;        // 3 ô chữ Tên lá bài
    public TextMeshProUGUI[] cardDescriptions;  // 3 ô chữ Mô tả chiêu thức
    public Image[] cardIcons;                   // 3 ảnh minh họa lá bài (nếu có)
    public Button skipButton;                   // Nút "Bỏ Qua" (Chuẩn game Deckbuilder!)

    private List<CardData> offeredCards = new List<CardData>();

    void Awake()
    {
        Instance = this;
        if (rewardPanel != null) rewardPanel.SetActive(false);

        if (skipButton != null)
        {
            skipButton.onClick.RemoveAllListeners();
            skipButton.onClick.AddListener(OnSkipReward);
        }
    }

    // Gọi hàm này ngay sau khi tiêu diệt Vua Địch
    public void ShowPostBattleCardDraft()
    {
        // Tắt ngay bảng xem trước bài cũ (nếu đang dính từ đòn đánh kết liễu cuối cùng)
        if (CardPreviewManager.Instance != null)
        {
            CardPreviewManager.Instance.HidePreview();
        }

        if (allAvailableCards == null || allAvailableCards.Count == 0)
        {
            ProceedNext();
            return;
        }

        offeredCards.Clear();
        List<CardData> tempPool = new List<CardData>(allAvailableCards);

        int count = Mathf.Min(3, tempPool.Count, cardOptionButtons.Length);
        for (int i = 0; i < cardOptionButtons.Length; i++)
        {
            if (i < count)
            {
                // Quay Gacha 1 lá bài theo tỷ lệ độ hiếm và loại khỏi pool tạm để 3 ô không bị trùng nhau
                CardData card = RollGachaCard(tempPool);
                tempPool.Remove(card);
                offeredCards.Add(card);

                cardOptionButtons[i].gameObject.SetActive(true);
                int idx = i;
                cardOptionButtons[i].onClick.RemoveAllListeners();
                cardOptionButtons[i].onClick.AddListener(() => OnPickCard(idx));

                // Đổi màu tiêu đề Common sang Xám Than đậm (#333333) để nổi bần bật trên nền lá bài trắng!
                string rarityColor = "#333333";
                if (card.rarity == CardRarity.Rare) rarityColor = "#0077CC"; // Xanh Dương đậm cho dễ đọc trên nền trắng
                else if (card.rarity == CardRarity.Epic) rarityColor = "#D48806"; // Vàng Cam đậm sắc nét

                if (cardTitles != null && i < cardTitles.Length && cardTitles[i] != null)
                    cardTitles[i].text = $"<color={rarityColor}>{card.cardName}</color>\n<size=70%><color=#00FFFF>(Mana: {card.energyCost} | Công: {card.attackPower})</color></size>";

                if (cardDescriptions != null && i < cardDescriptions.Length && cardDescriptions[i] != null)
                    cardDescriptions[i].text = card.description;

                if (cardIcons != null && i < cardIcons.Length && cardIcons[i] != null && card.cardIcon != null)
                    cardIcons[i].sprite = card.cardIcon;
            }
            else
            {
                cardOptionButtons[i].gameObject.SetActive(false);
            }
        }

        if (rewardPanel != null) rewardPanel.SetActive(true);
    }

    // Hàm phụ trợ: Gacha 1 lá bài ngẫu nhiên theo tỷ lệ độ hiếm
    CardData RollGachaCard(List<CardData> availablePool)
    {
        int roll = Random.Range(0, 100);
        CardRarity targetRarity = CardRarity.Common;

        if (roll < 10) targetRarity = CardRarity.Epic;        // 10% ra Cực Phẩm
        else if (roll < 35) targetRarity = CardRarity.Rare;   // 25% ra Hiếm

        List<CardData> matchingCards = availablePool.FindAll(c => c != null && c.rarity == targetRarity);
        if (matchingCards.Count == 0) matchingCards = availablePool;

        return matchingCards[Random.Range(0, matchingCards.Count)];
    }


    // Khi người chơi chọn 1 lá bài -> Tạo bản sao độc lập (Instantiate) và thêm vào bộ bài!
    void OnPickCard(int index)
    {
        if (index < 0 || index >= offeredCards.Count) return;

        var deck = FindAnyObjectByType<DeckManager>();
        if (deck != null && deck.masterDeck != null)
        {
            // Dùng Instantiate(ScriptableObject) để mỗi lá bài trong bộ bài có thể nâng cấp +1..+5 độc lập ở Cái Đe sau này!
            CardData newCardCopy = Instantiate(offeredCards[index]);
            newCardCopy.name = offeredCards[index].cardName;
            deck.masterDeck.Add(newCardCopy);

            Debug.Log($"<color=lime>[Deckbuilding] Đã thêm lá bài '{newCardCopy.cardName}' vào bộ bài! Tổng bài: {deck.masterDeck.Count}</color>");
        }

        ProceedNext();
    }

    // Khi người chơi bấm Bỏ Qua (Không nhận thêm bài để giữ bộ bài tinh gọn)
    void OnSkipReward()
    {
        Debug.Log("<color=yellow>[Deckbuilding] Đã bỏ qua phần thưởng chọn bài.</color>");
        ProceedNext();
    }

    void ProceedNext()
    {
        if (rewardPanel != null) rewardPanel.SetActive(false);

        // Nếu đang mở Gói Pack mua ở trong Cửa Hàng -> Quay lại Cửa Hàng để mua tiếp!
        if (MerchantShopManager.Instance != null && MerchantShopManager.Instance.isOpeningPackFromShop)
        {
            MerchantShopManager.Instance.ReturnToShopAfterPack();
            return;
        }

        // Cứ mỗi 5 Round (Round 5, 10, 15...) thì mở Cửa Hàng Thương Nhân!
        if (GridManager.Instance != null && GridManager.Instance.currentRound % 5 == 0 && MerchantShopManager.Instance != null)
        {
            MerchantShopManager.Instance.OpenMerchantShop();
        }
        else if (GridManager.Instance != null)
        {
            GridManager.Instance.ProceedToNextRound();
        }
    }
}
