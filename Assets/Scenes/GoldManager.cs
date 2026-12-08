using TMPro;
using UnityEngine;

public class GoldManager : MonoBehaviour
{
    public static GoldManager Instance;

    [Header("Chỉ Số Tiền Vàng")]
    public int startingGold = 50; // Vàng khởi đầu mỗi lượt chơi (Run) mới
    public int currentGold = 50;

    [Header("Giao Diện Hiển Thị")]
    public TextMeshProUGUI goldDisplayText; // Kéo chữ hiển thị Vàng trên Canvas vào đây

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        ResetGoldForNewRun();
    }

    // Đặt lại số Vàng về mức khởi đầu khi bắt đầu Game mới hoặc thua về Round 1
    public void ResetGoldForNewRun()
    {
        currentGold = startingGold;
        UpdateGoldUI();
    }

    // Cộng Vàng thưởng (VD: Sau khi hạ gục Vua Địch)
    public void AddGold(int amount)
    {
        currentGold += amount;
        UpdateGoldUI();
        Debug.Log($"<color=#FFD700>[Kinh Tế] Nhận +{amount} Vàng! Tổng hiện có: {currentGold} Vàng</color>");
    }

    // Tiêu Vàng khi mua đồ trong Cửa Hàng Thương Nhân (Trả về true nếu đủ tiền)
    public bool SpendGold(int amount)
    {
        if (currentGold < amount)
        {
            Debug.Log("<color=red>[Kinh Tế] Không đủ Vàng để giao dịch!</color>");
            return false;
        }

        currentGold -= amount;
        UpdateGoldUI();
        return true;
    }

    public void UpdateGoldUI()
    {
        if (goldDisplayText != null)
        {
            goldDisplayText.text = $"Vàng: <color=#FFD700>{currentGold}</color>";
        }
    }
}
