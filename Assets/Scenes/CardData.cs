using UnityEngine;

// 1. ĐỊNH NGHĨA 4 CHẤT BÀI VŨ KHÍ CỦA VUA
public enum CardSuit
{
    Pawn,   // Hệ Tốt: Kiếm cận chiến, chém quét, đẩy lùi
    Knight, // Hệ Mã: Cưỡi ngựa nhảy chữ L, giẫm đạp
    Bishop, // Hệ Tượng: Gậy phép bắn chéo, laser, đóng băng
    Rook    // Hệ Xe: Pháo đài càn lướt thẳng, tạo giáp, đại bác
}

public enum CardRarity
{
    Common,     // Thường (Trắng) - Tỷ lệ rơi cao (65%)
    Rare,       // Hiếm (Xanh Dương) - Tỷ lệ rơi vừa (25%)
    Epic        // Cực Phẩm (Vàng / Tím) - Gacha nhân phẩm (10%)
}

public enum SkillPattern
{
    Standard,       // Đánh chuẩn mặc định
    PawnThrust,     // Hệ Tốt: Đâm xuyên thêm 1 ô phía sau mục tiêu
    PawnSweep,      // Hệ Tốt: Chém quét lan sang 2 ô trái/phải mục tiêu
    PawnVampiric,   // Hệ Tốt: Chém hút máu (Hồi +3 HP cho Vua Ta khi trúng đòn)
    PawnGuard,      // Tạo +8 Giáp Khiên cho Vua Ta
    KnightLeap,     // Hệ Mã: Nhảy chấn động nổ lan 4 ô xung quanh
    BishopNova,     // Hệ Tượng: Bắn nổ phép lan 4 ô xung quanh
    RookPiercing    // Hệ Xe: Pháo bắn xuyên thủng thêm 1 ô phía sau
}

// Hiệu ứng độc lập — Bất kỳ lá bài nào cũng có thể gắn được!
public enum CardStatusEffect
{
    None,
    Bleed,              // Chảy máu (Tốt chủ đạo)
    Vulnerable,         // Suy yếu +50% sát thương (Tốt chủ đạo)
    Stunned,            // Choáng mất lượt (Mã chủ đạo)
    Slowed,             // Làm chậm tầm di chuyển (Mã chủ đạo)
    Burn,               // Thiêu đốt + cháy lan (Tượng chủ đạo)
    Fear,               // Hoảng sợ bỏ chạy (Tượng chủ đạo)
    Paralyzed           // Tê liệt khóa chiêu đặc biệt (Xe chủ đạo)
}


[CreateAssetMenu(fileName = "NewChessSkillCard", menuName = "Kingside Chain/Chess Skill Card")]
public class CardData : ScriptableObject
{
    [Header("Thông Tin Cơ Bản (Giữ nguyên liên kết UI cũ)")]
    public string cardName;
    public int energyCost;
    public int attackPower;
    public int healthPower; // Có thể tận dụng làm chỉ số Giáp (Shield) hoặc Tầm đánh (Range) sau này
    public Sprite cardIcon;
    [TextArea(3, 5)]
    public string description;

    [Header("Hệ Vũ Khí & Buff Hậu Thường (Trần tối đa +5)")]
    public CardSuit cardSuit = CardSuit.Pawn;
    [Range(0, 5)]
    public int queenBuffLevel = 0;        // Giới hạn tối đa +5 cấp
    public int maxNormalBuffLevel = 5;    // Mức trần (Ceil) = 5
    public int attackBonusPerLevel = 2;   // Mỗi cấp cộng +2 sát thương

    [Header("Dữ Liệu Buff Hậu Đặc Biệt (Evolution)")]
    public bool isEvolved = false;
    public string evolvedCardName;        // Tên mới sau khi tiến hóa (VD: "Kiếm Thánh Excalibur")
    public int evolvedBaseAttack;         // Sát thương gốc của dạng tiến hóa
    [TextArea(2, 4)]
    public string evolvedDescription;     // Hiệu ứng chiêu thức mới sau khi tiến hóa

    // Hàm tăng cấp Buff Hậu Thường có khóa trần +5

    [Header("Độ Hiếm Gacha")]
    public CardRarity rarity = CardRarity.Common;
    public SkillPattern skillPattern = SkillPattern.Standard;

    [Header("Hiệu Ứng Bất Lợi Kèm Theo (Tùy Chọn)")]
    public CardStatusEffect statusEffect = CardStatusEffect.None;
    public int statusValue = 0; // Số điểm cộng dồn (Bleed/Burn) hoặc số lượt (Stun/Slow/Fear/Paralyze)

    public bool AddNormalQueenBuff()
    {
        if (queenBuffLevel < maxNormalBuffLevel)
        {
            queenBuffLevel++;
            return true; // Tăng cấp thành công
        }
        return false; // Đã chạm trần +5
    }

    // Tính sát thương cuối cùng: Tự động chọn gốc Thường hoặc gốc Tiến Hóa + bảo toàn toàn bộ cấp độ (+1..+5)
    public int GetFinalAttack()
    {
        int baseAtk = isEvolved ? evolvedBaseAttack : attackPower;
        return baseAtk + (queenBuffLevel * attackBonusPerLevel);
    }

    // Trả về tên cuối cùng theo đúng 3 bậc màu: Thường (Trắng) -> Có Cộng (Vàng) -> Tiến Hóa Đặc Biệt (Đỏ Cam)
    public string GetFinalCardName()
    {
        string currentName = (isEvolved && !string.IsNullOrEmpty(evolvedCardName)) ? evolvedCardName : cardName;

        // Ưu tiên màu Đỏ Cam nếu đã Tiến Hóa; nếu không thì check có cộng (+) là màu Vàng; còn lại màu Đen
        string nameColor = "#87CEEB";
        if (isEvolved) nameColor = "#FF4500";
        else if (queenBuffLevel > 0) nameColor = "#FFD700";

        if (queenBuffLevel > 0)
        {
            return $"<color={nameColor}>{currentName} +{queenBuffLevel}</color>";
        }
        return $"<color={nameColor}>{currentName}</color>";
    }


    // Trả về mô tả cuối cùng
    public string GetFinalDescription()
    {
        if (isEvolved)
        {
            string evoDesc = !string.IsNullOrEmpty(evolvedDescription) ? evolvedDescription : description;
            return $"<color=#FF4500>[Tiến Hóa Hậu Đỏ]</color>\n{evoDesc}";
        }
        if (queenBuffLevel > 0)
        {
            return $"<color=#FFD700>[Buff Hậu Thường +{queenBuffLevel}/{maxNormalBuffLevel}]</color>\n{description}";
        }
        return description;
    }
}