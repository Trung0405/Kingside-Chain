using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class ManaManager : MonoBehaviour
{
    public static ManaManager Instance;

    [Header("Cấu Hình Năng Lượng (Slay the Spire Style)")]
    public int maxMana = 10;
    private int currentPlayerMana;

    [Header("Thành Phần Hiển Thị UI")]
    public TextMeshProUGUI manaTextDisplay;

    [Header("Hiệu Ứng Năng Lượng")]
    private RectTransform wheelRt;

    [Header("Cấu Hình Nút End Turn Dynamic")]
    public Button endTurnButton;
    public Image endTurnButtonImage;

    [Header("Cổng Kiểm Thử Động")]
    public int testCurrentMana = 10;

    [Header("Cấu Hình Điểm Di Chuyển Vua (Movement Points)")]
    public int maxMovePoints = 3;          // Mỗi lượt Vua được đi tối đa 3 bước
    private int currentMovePoints;
    public TextMeshProUGUI movePointsText; // Kéo ô chữ hiển thị bước đi vào đây

    public int CurrentMovePoints
    {
        get => currentMovePoints;
        set
        {
            currentMovePoints = Mathf.Clamp(value, 0, maxMovePoints);
            UpdateMovePointsUI();
        }
    }

    // Hàm cập nhật hiển thị số bước đi còn lại lên màn hình
    void UpdateMovePointsUI()
    {
        if (movePointsText != null)
        {
            movePointsText.text = $"Bước đi: {currentMovePoints}/{maxMovePoints}";
            movePointsText.color = Color.white;
        }
    }

    // Hàm Backend: Tiêu hao 1 điểm khi Vua di chuyển sang ô khác
    public bool UseMovePoint(int amount = 1)
    {
        if (currentMovePoints >= amount)
        {
            CurrentMovePoints -= amount;
            return true;
        }
        Debug.LogWarning("[Di Chuyển] Vua đã hết điểm di chuyển trong lượt này!");
        return false;
    }


    public int CurrentPlayerMana
    {
        get => currentPlayerMana;
        set
        {
            currentPlayerMana = Mathf.Clamp(value, 0, maxMana);
            testCurrentMana = currentPlayerMana;
            CardDisplay.CurrentPlayerMana = currentPlayerMana;
            UpdateManaUI();

            if (wheelRt != null)
            {
                wheelRt.localScale = new Vector3(1.25f, 1.25f, 1f);
                Image wheelImage = wheelRt.GetComponent<Image>();
                if (wheelImage != null)
                {
                    var deck = FindAnyObjectByType<DeckManager>();
                    if (deck != null && deck.GetTotalHandCost() > 0 && deck.GetTotalHandCost() <= currentPlayerMana)
                    {
                        wheelImage.color = new Color(1f, 0.35f, 0f, 1f); // Đủ combo: Hóa Đỏ Cam rực lửa bùng cháy
                    }
                    else if (currentPlayerMana == maxMana)
                    {
                        wheelImage.color = new Color(0f, 1f, 1f, 1f); // Đầy mana: Xanh neon phát sáng
                    }
                    else
                    {
                        wheelImage.color = new Color(0.2f, 0.5f, 0.8f, 1f); // Đã xài: Xanh dương trầm mặc
                    }
                }
            }
        }
    }

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        if (manaTextDisplay != null)
        {
            wheelRt = manaTextDisplay.transform.parent.GetComponent<RectTransform>();
        }
    }

    void Start()
    {
        ResetManaForNewTurn();
    }

    public void ResetManaForNewTurn()
    {
        testCurrentMana = maxMana;
        CurrentPlayerMana = maxMana;

        // >>> HỒI ĐẦY ĐIỂM DI CHUYỂN CHO VUA MỖI LƯỢT MỚI <<<
        CurrentMovePoints = maxMovePoints;
    }

    void UpdateManaUI()
    {
        if (manaTextDisplay != null)
        {
            manaTextDisplay.text = $"{CurrentPlayerMana}/{maxMana}";
            var deck = FindAnyObjectByType<DeckManager>();
            if (deck != null)
            {
                int totalCost = deck.GetTotalHandCost();
                manaTextDisplay.color = (totalCost > 0 && totalCost <= CurrentPlayerMana) ? new Color(0.2f, 1f, 0.2f, 1f) : Color.white;
            }
        }

        if (endTurnButtonImage != null)
        {
            endTurnButtonImage.color = (CurrentPlayerMana == 0) ? new Color(1f, 0.5f, 0f, 1f) : new Color(0.2f, 0.6f, 0.4f, 1f);
        }
    }

    void Update()
    {
        if (CurrentPlayerMana != testCurrentMana)
        {
            CurrentPlayerMana = testCurrentMana;
        }

        if (wheelRt != null)
        {
            wheelRt.localScale = Vector3.Lerp(wheelRt.localScale, Vector3.one, Time.deltaTime * 12f);
        }

        if (endTurnButtonImage != null)
        {
            if (CurrentPlayerMana == 0)
            {
                float pulse = 1f + Mathf.Sin(Time.time * 6f) * 0.04f;
                endTurnButtonImage.transform.localScale = Vector3.Lerp(endTurnButtonImage.transform.localScale, new Vector3(pulse, pulse, 1f), Time.deltaTime * 15f);
            }
            else
            {
                endTurnButtonImage.transform.localScale = Vector3.Lerp(endTurnButtonImage.transform.localScale, Vector3.one, Time.deltaTime * 15f);
            }
        }
    }
}
