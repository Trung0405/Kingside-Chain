using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class GridManager : MonoBehaviour
{
    [Header("Asset Hình Ảnh")]
    public Sprite tileSprite;
    public float cellSize = 1.0f;

    [Header("Giao Diện Tiến Trình Campaign")]
    public TextMeshProUGUI roundDisplayText;

    // CHỈNH LẠI RIÊNG ĐOẠN PROPERTY CURRENTROUND CỦA TRUNG:
    [SerializeField] 
    public int currentRound = 1;

    [Header("Chỉ Số Máu Xuyên Suốt Của Vua Ta")]
    public int maxPlayerKingHP = 30;
    public int savedPlayerKingHP = 30;

    // CHÈN THÊM BIẾN NÀY VÀO TRONG CLASS GridManager
    private TileData selectedKingTile = null; // Lưu ô cờ đang chứa Vua Ta được chọn

    public int CurrentRound
    {
        get => currentRound;
        set
        {
            if (currentRound != value)
            {
                currentRound = value;
                // IN LOG CHIẾN TRƯỜNG ĐỂ QUẢN LÝ TIẾN TRÌNH CAMPAIGN
                Debug.Log($"<color=yellow>[Tiến Trình Campaign] Đã bước sang Round bự: {currentRound}</color>");
            }
        }
    }

    [Header("Cấu Hình Bàn Cờ Hiện Tại")]
    private int width = 8;
    public int height = 8;
    private GameObject[,] gridMatrix;

    public static GridManager Instance;

    public class EnemyActionPlan
    {
        public TileData attackerTile;
        public PieceType pieceType;
        public TileData destinationTile;
        public List<TileData> dangerTiles = new List<TileData>();
    }

    private List<EnemyActionPlan> currentEnemyPlans = new List<EnemyActionPlan>();

    // GỌI HÀM NÀY Ở ĐẦU LƯỢT NGƯỜI CHƠI ĐỂ HIỆN CẢNH BÁO ĐƯỜNG ĐI CỦA ĐỊCH
    public void PlanEnemyTelegraphs()
    {
        // Xóa sạch cảnh báo cũ trên toàn bàn cờ
        currentEnemyPlans.Clear();
        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
                if (gridMatrix[x, y] != null)
                    gridMatrix[x, y].GetComponent<TileData>()?.SetDangerWarning(false);

        TileData kingTile = FindPlayerKingTile();
        if (kingTile == null) return;

        // Quét các quân đặc biệt (Xe, Mã, Tượng) của Địch để tính đường lao tới
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (gridMatrix[x, y] == null) continue;
                TileData tile = gridMatrix[x, y].GetComponent<TileData>();
                if (tile == null || tile.currentFaction != PieceFaction.Enemy) continue;

                if (tile.currentPiece == PieceType.Rook)
                    PlanRookCharge(tile, kingTile);
                else if (tile.currentPiece == PieceType.Knight)
                    PlanKnightAoEJump(tile, kingTile);
                else if (tile.currentPiece == PieceType.Bishop)
                    PlanBishopZigzag(tile, kingTile);
            }
        }
    }

    // 1. XE ĐỊCH: Nếu thẳng hàng/cột thì húc thẳng tới Vua; nếu lệch thì trượt tới đúng giao điểm khóa góc!
    void PlanRookCharge(TileData rook, TileData king)
    {
        EnemyActionPlan plan = new EnemyActionPlan { attackerTile = rook, pieceType = PieceType.Rook };

        int dx = 0;
        int dy = 0;
        int maxSteps = Mathf.Max(width, height);

        if (rook.gridX == king.gridX)
        {
            // Đã thẳng cột dọc -> Húc thẳng dọc theo trục Y tới Vua Ta!
            dy = (int)Mathf.Sign(king.gridY - rook.gridY);
        }
        else if (rook.gridY == king.gridY)
        {
            // Đã thẳng hàng ngang -> Húc thẳng ngang theo trục X tới Vua Ta!
            dx = (int)Mathf.Sign(king.gridX - rook.gridX);
        }
        else
        {
            // Người chơi vừa né chéo -> Xe trượt ngang (hoặc dọc) ĐÚNG BẰNG KHOẢNG CÁCH LỆCH để khóa thẳng mặt Vua ở lượt sau!
            int diffX = king.gridX - rook.gridX;
            int diffY = king.gridY - rook.gridY;

            // Ưu tiên trượt theo trục nào gần giao điểm hơn (và không bị vướng đồng đội)
            if (Mathf.Abs(diffX) <= Mathf.Abs(diffY))
            {
                dx = (int)Mathf.Sign(diffX);
                maxSteps = Mathf.Abs(diffX); // Dừng lại ngay khi thẳng cột dọc với Vua Ta!
            }
            else
            {
                dy = (int)Mathf.Sign(diffY);
                maxSteps = Mathf.Abs(diffY); // Dừng lại ngay khi thẳng hàng ngang với Vua Ta!
            }
        }

        int cx = rook.gridX + dx;
        int cy = rook.gridY + dy;
        int stepsTaken = 0;

        while (cx >= 0 && cx < width && cy >= 0 && cy < height && stepsTaken < maxSteps)
        {
            TileData step = gridMatrix[cx, cy].GetComponent<TileData>();
            if (step.currentFaction == PieceFaction.Enemy) break; // Gặp đồng đội thì dừng lại trước mặt

            plan.dangerTiles.Add(step);
            step.SetDangerWarning(true);
            plan.destinationTile = step;

            if (step.currentFaction == PieceFaction.Player) break; // Húc trúng Vua Ta thì dừng tại đó

            cx += dx;
            cy += dy;
            stepsTaken++;
        }

        if (plan.dangerTiles.Count > 0) currentEnemyPlans.Add(plan);
    }


    // 2. MÃ ĐỊCH: Nhảy chữ L tới gần Vua Ta + Cảnh báo vòng tròn 8 ô xung quanh điểm đáp!
    void PlanKnightAoEJump(TileData knight, TileData king)
    {
        int[] lx = { -2, -2, -1, -1, 1, 1, 2, 2 };
        int[] ly = { -1, 1, -2, 2, -2, 2, -1, 1 };

        TileData bestLanding = null;
        float minDist = 999f;

        for (int i = 0; i < 8; i++)
        {
            int nx = knight.gridX + lx[i];
            int ny = knight.gridY + ly[i];
            if (nx >= 0 && nx < width && ny >= 0 && ny < height)
            {
                TileData candidate = gridMatrix[nx, ny].GetComponent<TileData>();
                if (candidate.currentPiece == PieceType.None)
                {
                    float dist = Vector2.Distance(new Vector2(nx, ny), new Vector2(king.gridX, king.gridY));
                    if (dist < minDist) { minDist = dist; bestLanding = candidate; }
                }
            }
        }

        if (bestLanding != null)
        {
            EnemyActionPlan plan = new EnemyActionPlan { attackerTile = knight, pieceType = PieceType.Knight, destinationTile = bestLanding };
            // Đánh dấu cảnh báo: Ô tâm điểm Mã đáp màu VÀNG, 8 ô nổ lan xung quanh màu ĐỎ CAM!
            for (int ox = -1; ox <= 1; ox++)
            {
                for (int oy = -1; oy <= 1; oy++)
                {
                    int ax = bestLanding.gridX + ox;
                    int ay = bestLanding.gridY + oy;
                    if (ax >= 0 && ax < width && ay >= 0 && ay < height)
                    {
                        TileData aoeTile = gridMatrix[ax, ay].GetComponent<TileData>();
                        plan.dangerTiles.Add(aoeTile);

                        if (ox == 0 && oy == 0)
                            aoeTile.SetDangerWarning(true, new Color(1f, 0.85f, 0.1f, 1f)); // Màu Vàng nổi bật tại ô đáp!
                        else
                            aoeTile.SetDangerWarning(true); // Màu Đỏ Cam cho vùng nổ lan
                    }
                }
            }
            currentEnemyPlans.Add(plan);
        }
    }

    // 3. TƯỢNG ĐỊCH: Nhảy Zigzag 2 bước chéo (VD: Chéo trái rồi chéo phải)
    void PlanBishopZigzag(TileData bishop, TileData king)
    {
        int dirY = (king.gridY < bishop.gridY) ? -1 : 1;
        int firstDirX = (king.gridX < bishop.gridX) ? -1 : 1;

        int midX = bishop.gridX + firstDirX;
        int midY = bishop.gridY + dirY;
        int endX = midX - firstDirX; // Đổi hướng ngang tạo đường Zigzag!
        int endY = midY + dirY;

        EnemyActionPlan plan = new EnemyActionPlan { attackerTile = bishop, pieceType = PieceType.Bishop };
        if (midX >= 0 && midX < width && midY >= 0 && midY < height)
        {
            TileData midTile = gridMatrix[midX, midY].GetComponent<TileData>();
            if (midTile.currentPiece == PieceType.None)
            {
                plan.dangerTiles.Add(midTile);
                midTile.SetDangerWarning(true);
                plan.destinationTile = midTile;

                if (endX >= 0 && endX < width && endY >= 0 && endY < height)
                {
                    TileData endTile = gridMatrix[endX, endY].GetComponent<TileData>();
                    if (endTile.currentFaction != PieceFaction.Enemy)
                    {
                        plan.dangerTiles.Add(endTile);
                        endTile.SetDangerWarning(true);
                        plan.destinationTile = endTile;
                    }
                }
            }
        }
        if (plan.dangerTiles.Count > 0) currentEnemyPlans.Add(plan);
    }

    TileData FindPlayerKingTile()
    {
        if (gridMatrix == null) return null;
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (gridMatrix[x, y] == null) continue;
                TileData t = gridMatrix[x, y].GetComponent<TileData>();
                if (t != null && t.currentFaction == PieceFaction.Player && t.currentPiece == PieceType.King)
                {
                    return t;
                }
            }
        }
        return null;
    }

    void Awake()
    {
        if (Instance == null) Instance = this;
    }

    void Start()
    {
        // Trận đầu tiên vào game vẫn khởi tạo ma trận 8x8 như bình thường
        RebuildGridMidGame();
        UpdateRoundUI();
    }

    // HÀM CHỐT HẠ: Xóa map cũ, tính toán size mới và spawn lại map ngay giữa trận
    public void RebuildGridMidGame()
    {
        CalculateGridSize();
        ClearOldGrid();
        GenerateGrid();
    }

    // 1. BACKEND: Tự động phình to quy mô bàn cờ theo tiến trình Round chơi
    void CalculateGridSize()
    {
        if (currentRound >= 100)
        {
            width = 16;
            height = 12; // Ngưỡng tối đa ban đầu
        }
        else if (currentRound >= 40)
        {
            width = 12;
            height = 12;
        }
        else if (currentRound >= 20)
        {
            width = 12;
            height = 8;
        }
        else // Dưới Round 20: Bàn cờ vua 8x8 tiêu chuẩn
        {
            width = 8;
            height = 8;
        }

        Debug.Log($"<color=cyan>[Chiến Trường Mid-Game] Đã chuyển sang Round {currentRound} -> Cấu trúc lại ma trận: {width}x{height}</color>");
    }

    // 2. BACKEND: Dọn sạch các ô cờ cũ ngoài Scene và xóa bộ nhớ đệm ma trận
    void ClearOldGrid()
    {
        // Quét sạch các Object ô cờ cũ đang bám trên GridManager
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            // Sử dụng DestroyImmediate để dọn sạch hoàn toàn bộ nhớ ngay lập tức trong Runtime
            DestroyImmediate(transform.GetChild(i).gameObject);
        }
        gridMatrix = null;
    }

    // 3. FRONTEND: Sinh Sprite phẳng có viền sắc nét theo kích thước động mới
    void GenerateGrid()
    {
        gridMatrix = new GameObject[width, height];

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                GameObject newTile = new GameObject($"Tile_{x}_{y}");
                newTile.transform.parent = this.transform;
                TileData tileData = newTile.AddComponent<TileData>();

                tileData.InitTileCoordinates(x, y);

                float posX = (x - (width - 1) / 2f) * cellSize;
                float posZ = (y - (height - 1) / 2f) * cellSize;
                newTile.transform.position = new Vector3(posX, 0, posZ);
                newTile.transform.rotation = Quaternion.Euler(90, 0, 0);

                SpriteRenderer renderer = newTile.AddComponent<SpriteRenderer>();
                renderer.sprite = tileSprite;

                if (tileSprite != null)
                {
                    float spriteWidth = tileSprite.bounds.size.x;
                    float spriteHeight = tileSprite.bounds.size.y;
                    newTile.transform.localScale = new Vector3((cellSize / spriteWidth) * 0.96f, (cellSize / spriteHeight) * 0.96f, 1f);
                }

                if ((x + y) % 2 == 0)
                {
                    renderer.color = new Color(0.15f, 0.15f, 0.15f, 1f);
                }
                else
                {
                    renderer.color = new Color(0.35f, 0.35f, 0.35f, 1f);
                }

                tileData.originalColor = renderer.color;
                newTile.AddComponent<BoxCollider>();

                // 1. ĐẶT VUA ĐỊCH (ENEMY KING) - Hàng trên cùng
                if (x == width / 2 && y == height - 1)
                {
                    tileData.SetPiece(PieceType.King, PieceFaction.Enemy);
                    renderer.color = new Color(0.8f, 0.1f, 0.1f, 1f);
                    tileData.originalColor = renderer.color;
                }
                // 2. ĐẶT VUA TA (PLAYER KING) - Hàng dưới cùng
                else if (x == width / 2 && y == 0)
                {
                    tileData.SetPiece(PieceType.King, PieceFaction.Player);
                    renderer.color = new Color(0.1f, 0.5f, 0.8f, 1f);
                    tileData.originalColor = renderer.color;
                }

                gridMatrix[x, y] = newTile;
            }
        }

        // 3. SINH ĐỘI HÌNH LÍNH ĐỊCH THEO QUỸ ĐIỂM ẨN (5 điểm đầu, +2 mỗi 4 Round)
        SpawnEnemiesByBudget();

        // 4. BẬT CẢNH BÁO ĐƯỜNG ĐI CỦA CÁC QUÂN ĐẶC BIỆT (XE, MÃ, TƯỢNG)
        PlanEnemyTelegraphs();
    }

    // Kiểm tra xem quân cờ tại ô này có phải quân đặc biệt (Xe/Mã/Tượng) đã lên kế hoạch cảnh báo chưa
    public bool IsPieceInCurrentPlan(TileData tile)
    {
        foreach (var plan in currentEnemyPlans)
        {
            if (plan.attackerTile == tile) return true;
        }
        return false;
    }

    public void ExecutePlannedEnemyActions()
    {
        foreach (var plan in currentEnemyPlans)
        {
            TileData attacker = plan.attackerTile;
            if (attacker == null || attacker.currentFaction != PieceFaction.Enemy || attacker.currentPiece != plan.pieceType)
                continue;

            int atkDamage = (plan.pieceType == PieceType.Rook) ? 8 : 5;

            if (plan.pieceType == PieceType.Rook)
            {
                TileData king = FindPlayerKingTile();
                // Nếu ngay lúc Xe chuẩn bị lao đi, Vua Ta đang đứng thẳng hàng ngang hoặc thẳng cột dọc với Xe -> Xe quay đầu húc thẳng Vua ngay lập tức!
                if (king != null && (attacker.gridX == king.gridX || attacker.gridY == king.gridY))
                {
                    plan.dangerTiles.Clear();
                    int dx = (attacker.gridX == king.gridX) ? 0 : (int)Mathf.Sign(king.gridX - attacker.gridX);
                    int dy = (attacker.gridY == king.gridY) ? 0 : (int)Mathf.Sign(king.gridY - attacker.gridY);
                    TraceRookLine(attacker.gridX, attacker.gridY, dx, dy, Mathf.Max(width, height), plan);
                }

                TileData stopTile = null;
                foreach (TileData t in plan.dangerTiles)
                {
                    if (t.currentFaction == PieceFaction.Player)
                    {
                        t.TakeDamage(atkDamage);
                        break;
                    }
                    if (t.currentPiece == PieceType.None)
                    {
                        stopTile = t;
                    }
                }

                if (stopTile != null && stopTile != attacker)
                {
                    PieceType type = attacker.currentPiece;
                    int hp = attacker.currentPieceHP;
                    attacker.SetPiece(PieceType.None, PieceFaction.Neutral);
                    stopTile.SetPiece(type, PieceFaction.Enemy);
                    stopTile.currentPieceHP = hp;
                    stopTile.UpdateHealthVisual();
                }
            }
            else if (plan.pieceType == PieceType.Knight)
            {
                foreach (TileData t in plan.dangerTiles)
                {
                    if (t.currentFaction == PieceFaction.Player)
                    {
                        t.TakeDamage(atkDamage);
                    }
                }

                if (plan.destinationTile != null && plan.destinationTile.currentPiece == PieceType.None)
                {
                    int hp = attacker.currentPieceHP;
                    attacker.SetPiece(PieceType.None, PieceFaction.Neutral);
                    plan.destinationTile.SetPiece(PieceType.Knight, PieceFaction.Enemy);
                    plan.destinationTile.currentPieceHP = hp;
                    plan.destinationTile.UpdateHealthVisual();
                }
            }
            else if (plan.pieceType == PieceType.Bishop)
            {
                TileData finalDest = null;
                foreach (TileData t in plan.dangerTiles)
                {
                    if (t.currentFaction == PieceFaction.Player)
                    {
                        t.TakeDamage(atkDamage);
                        break;
                    }
                    if (t.currentPiece == PieceType.None)
                    {
                        finalDest = t;
                    }
                }

                if (finalDest != null && finalDest != attacker)
                {
                    int hp = attacker.currentPieceHP;
                    attacker.SetPiece(PieceType.None, PieceFaction.Neutral);
                    finalDest.SetPiece(PieceType.Bishop, PieceFaction.Enemy);
                    finalDest.currentPieceHP = hp;
                    finalDest.UpdateHealthVisual();
                }
            }
        }

        currentEnemyPlans.Clear();
        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
                if (gridMatrix[x, y] != null)
                    gridMatrix[x, y].GetComponent<TileData>()?.SetDangerWarning(false);
    }

    // Hàm phụ trợ vẽ từng đoạn đường húc của Xe (trả về true nếu đi hết số bước mà không bị chặn giữa đường)
    bool TraceRookLine(int startX, int startY, int dx, int dy, int maxSteps, EnemyActionPlan plan)
    {
        int cx = startX + dx;
        int cy = startY + dy;
        int steps = 0;

        while (cx >= 0 && cx < width && cy >= 0 && cy < height && steps < maxSteps)
        {
            TileData step = gridMatrix[cx, cy].GetComponent<TileData>();
            if (step.currentFaction == PieceFaction.Enemy) return false; // Bị đồng đội chặn giữa đường

            plan.dangerTiles.Add(step);
            step.SetDangerWarning(true); // Tô đỏ cam cảnh báo cả đường gập góc!
            plan.destinationTile = step;

            if (step.currentFaction == PieceFaction.Player) return false; // Đã húc trúng Vua Ta -> Dừng tại đây!

            cx += dx;
            cy += dy;
            steps++;
        }
        return true;
    }


    // HÀM FRONTEND: Hiển thị số Round Campaign và cột mốc tiến hóa bàn cờ tiếp theo
    public void UpdateRoundUI()
    {
        if (roundDisplayText == null) return;

        string nextMilestone = "";
        if (currentRound < 20) nextMilestone = "Mở rộng 12x8 tại Round 20";
        else if (currentRound < 40) nextMilestone = "Mở rộng 12x12 tại Round 40";
        else if (currentRound < 100) nextMilestone = "Mở rộng 16x12 tại Round 100";
        else nextMilestone = "Chiến trường Tối Đa (16x12)";

        // Ép chữ sắc nét: Dòng trên "Round: 1" màu vàng hoàng kim, dòng dưới chú thích nhỏ màu xám bạc
        roundDisplayText.text = $"Round: <color=#FFD700>{currentRound}</color>\n<size=14><color=#AAAAAA>({nextMilestone})</color></size>";
    }

    public void NextRound()
    {
        currentRound++; // Tăng tiến số vòng Campaign ngầm (Tránh xa hoàn toàn cái nút End Turn nhỏ)

        // Kích nổ luồng dọn sạch map cũ, tính toán size mới (8x8 -> 12x8 -> 16x12) và sinh ô cờ lưới tọa độ mới chằn chặn!
        RebuildGridMidGame();
        UpdateRoundUI();
        Debug.Log($"<color=lime>[Campaign Wave] Vượt ải thành công! Bàn cờ tự động tiến hóa quy mô lên Round: {currentRound}</color>");
    }

    // HÀM CORE: Xử lý khi người chơi click chuột trái vào bất kỳ ô cờ nào trên bàn
    public void OnTileClicked(TileData clickedTile)
    {
        if (clickedTile == null) return;

        // 1. Chặn thao tác nếu đang là lượt của Địch
        if (!DeckManager.IsPlayerTurn)
        {
            Debug.LogWarning("[Di Chuyển] Đang lượt đối phương, không thể di chuyển Vua!");
            return;
        }

        // 2. Trường hợp click trực tiếp vào ô đang có Vua Ta
        if (clickedTile.currentPiece == PieceType.King && clickedTile.currentFaction == PieceFaction.Player)
        {
            // Nếu đang chọn rồi thì bấm lại để hủy chọn
            if (selectedKingTile == clickedTile)
            {
                ClearMoveHighlights();
                return;
            }

            // Kiểm tra xem còn điểm di chuyển (Bước đi) không
            if (ManaManager.Instance != null && ManaManager.Instance.CurrentMovePoints <= 0)
            {
                Debug.LogWarning("[Di Chuyển] Đã hết điểm Bước đi trong lượt này!");
                return;
            }

            selectedKingTile = clickedTile;
            HighlightKingMoveZone(clickedTile);
            return;
        }

        // 3. Trường hợp đang chọn Vua Ta và click sang một ô trống hợp lệ xung quanh
        if (selectedKingTile != null)
        {
            if (IsValidKingMove(selectedKingTile, clickedTile))
            {
                // Tiêu hao 1 điểm Bước đi
                if (ManaManager.Instance != null && ManaManager.Instance.UseMovePoint(1))
                {
                    // 1. Lưu lại lượng máu thực tế của Vua ngay trên ô cũ
                    int currentKingHp = selectedKingTile.currentPieceHP;

                    // 2. Xóa Vua ở ô cũ và đặt Vua sang ô mới
                    selectedKingTile.SetPiece(PieceType.None, PieceFaction.Neutral);
                    clickedTile.SetPiece(PieceType.King, PieceFaction.Player);

                    // 3. Ép lại đúng lượng máu thực tế cho ô mới & đồng bộ savedPlayerKingHP
                    clickedTile.currentPieceHP = currentKingHp;
                    clickedTile.UpdateHealthVisual();
                    savedPlayerKingHP = currentKingHp;

                    Debug.Log($"<color=cyan>[Di Chuyển] Vua Ta đã tiến tới ô ({clickedTile.gridX}, {clickedTile.gridY}) với {currentKingHp} HP</color>");
                }
            }

            // Dù đi thành công hay bấm trượt ra ngoài thì cũng tắt vùng sáng và hủy chọn
            ClearMoveHighlights();
        }
    }

    // Kiểm tra xem ô đích có nằm trong 8 ô liền kề Vua và đang trống hay không
    bool IsValidKingMove(TileData fromTile, TileData toTile)
    {
        if (toTile.currentPiece != PieceType.None) return false; // Không dẫm lên ô đã có quân

        int dx = Mathf.Abs(toTile.gridX - fromTile.gridX);
        int dy = Mathf.Abs(toTile.gridY - fromTile.gridY);

        // Chuẩn luật Vua cờ vua: đi 1 ô theo mọi hướng (ngang, dọc, chéo)
        return (dx <= 1 && dy <= 1) && !(dx == 0 && dy == 0);
    }

    // Tô sáng các ô hợp lệ xung quanh Vua Ta
    void HighlightKingMoveZone(TileData kingTile)
    {
        ClearMoveHighlights(false); // Xóa màu cũ nhưng giữ lại biến selectedKingTile

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (gridMatrix[x, y] == null) continue;
                TileData tile = gridMatrix[x, y].GetComponent<TileData>();
                if (tile != null && IsValidKingMove(kingTile, tile))
                {
                    // Tô màu Xanh Ngọc / Xanh Lá dịu mắt báo hiệu ô có thể bước tới
                    tile.SetHighlight(true, new Color(0.2f, 0.85f, 0.5f, 1f));
                }
            }
        }
    }

    // Tắt toàn bộ vùng sáng di chuyển và trả bàn cờ về màu gốc
    public void ClearMoveHighlights(bool resetSelection = true)
    {
        if (resetSelection) selectedKingTile = null;

        if (gridMatrix == null) return;
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (gridMatrix[x, y] == null) continue;
                TileData tile = gridMatrix[x, y].GetComponent<TileData>();
                if (tile != null)
                {
                    tile.SetHighlight(false, Color.white);
                }
            }
        }
    }

    public TileData GetPlayerKingTile()
    {
        if (gridMatrix == null) return null;
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (gridMatrix[x, y] == null) continue;
                TileData tile = gridMatrix[x, y].GetComponent<TileData>();
                if (tile != null && tile.currentPiece == PieceType.King && tile.currentFaction == PieceFaction.Player)
                {
                    return tile;
                }
            }
        }
        return null;
    }

    // 2. KIỂM TRA XEM Ô MỤC TIÊU CÓ NẰM TRONG TẦM ĐÁNH CỦA HỆ BÀI (TỐT/MÃ/TƯỢNG/XE) KHÔNG
    public bool IsTileInCardRange(CardSuit suit, TileData targetTile)
    {
        TileData kingTile = GetPlayerKingTile();
        if (kingTile == null || targetTile == null) return false;

        int dx = Mathf.Abs(targetTile.gridX - kingTile.gridX);
        int dy = Mathf.Abs(targetTile.gridY - kingTile.gridY);

        if (dx == 0 && dy == 0) return false; // Không tự đánh vào chính mình

        switch (suit)
        {
            case CardSuit.Pawn:
                // Hệ Tốt (Kiếm cận chiến): Đánh được 8 ô liền kề xung quanh Vua
                return dx <= 1 && dy <= 1;

            case CardSuit.Knight:
                // Hệ Mã (Nhảy chữ L): Đúng chuẩn nước đi quân Mã cờ vua
                return (dx == 1 && dy == 2) || (dx == 2 && dy == 1);

            case CardSuit.Bishop:
                // Hệ Tượng (Gậy phép chéo): Nằm trên 2 đường chéo tính từ Vua
                return dx == dy;

            case CardSuit.Rook:
                // Hệ Xe (Pháo đài thẳng): Nằm cùng hàng ngang hoặc hàng dọc với Vua
                return dx == 0 || dy == 0;

            default:
                return false;
        }
    }

    public void HighlightCardAttackRange(bool show, CardSuit suit)
    {
        ClearMoveHighlights(true);

        if (!show || gridMatrix == null) return;

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (gridMatrix[x, y] == null) continue;
                TileData tile = gridMatrix[x, y].GetComponent<TileData>();
                if (tile != null && IsTileInCardRange(suit, tile))
                {
                    Color rangeColor;
                    if (tile.currentFaction == PieceFaction.Enemy)
                    {
                        rangeColor = new Color(1f, 0.25f, 0.25f, 1f); // Đỏ rực: Mục tiêu tấn công
                    }
                    else if (suit == CardSuit.Knight && tile.currentFaction == PieceFaction.Neutral)
                    {
                        rangeColor = new Color(0.2f, 0.9f, 0.6f, 1f); // Xanh ngọc: Ô trống Mã nhảy tới được!
                    }
                    else
                    {
                        rangeColor = new Color(0.85f, 0.65f, 0.2f, 1f); // Vàng cam: Đường đạn tầm đánh
                    }

                    tile.SetHighlight(true, rangeColor);
                }
            }
        }
    }


    // HÀM CORE: Thực thi hiệu ứng chiêu thức khi thả bài trúng ô mục tiêu hợp lệ
    public bool ExecuteCardSkill(CardData card, TileData targetTile)
    {
        TileData kingTile = GetPlayerKingTile();
        if (kingTile == null || targetTile == null || card == null) return false;

        int damage = card.GetFinalAttack();

        // 1. HỆ MÃ (KNIGHT): Nhảy chữ L tới ô chỉ định (Trống hoặc có Địch đều nhảy được)
        if (card.cardSuit == CardSuit.Knight)
        {
            if (targetTile.currentFaction == PieceFaction.Player) return false; // Không tự nhảy đè lên mình

            if (targetTile.currentFaction == PieceFaction.Enemy)
            {
                PieceType enemyType = targetTile.currentPiece;
                targetTile.TakeDamage(damage);

                // Nếu quân Địch vẫn còn sống sau cú giẫm -> Hất văng nó sang 1 ô trống lân cận
                if (targetTile.currentPiece != PieceType.None)
                {
                    TileData pushTile = FindEmptyAdjacentTile(targetTile, kingTile);
                    if (pushTile != null)
                    {
                        pushTile.SetPiece(enemyType, PieceFaction.Enemy);
                        pushTile.currentPieceHP = targetTile.currentPieceHP; // Giữ nguyên máu hiện tại
                        pushTile.TakeDamage(0); // Cập nhật lại số chữ máu trên đầu
                        Debug.Log($"<color=yellow>[Hệ Mã] Hất văng {enemyType} sang ô ({pushTile.gridX}, {pushTile.gridY})!</color>");
                    }
                    else
                    {
                        // Hết đường lùi -> Ép chết tại chỗ
                        targetTile.TakeDamage(999);
                    }
                }
            }

            // Di chuyển Vua Ta từ ô cũ nhảy thẳng tới đáp xuống ô chữ L!
            int kingHp = kingTile.currentPieceHP;
            kingTile.SetPiece(PieceType.None, PieceFaction.Neutral);
            targetTile.SetPiece(PieceType.King, PieceFaction.Player);
            targetTile.currentPieceHP = kingHp;
            targetTile.TakeDamage(0); // Cập nhật lại hiển thị máu của Vua

            Debug.Log($"<color=green>[Hệ Mã] Vua cưỡi ngựa nhảy tới ({targetTile.gridX}, {targetTile.gridY})!</color>");
            return true;
        }

        // CÁC HỆ CÒN LẠI (TỐT, TƯỢNG, XE): Bắt buộc phải nhắm trúng quân Địch
        if (targetTile.currentFaction != PieceFaction.Enemy) return false;

        // 2. HỆ XE (ROOK): Bắn pháo / Húc đẩy lùi quân Địch theo hướng thẳng
        if (card.cardSuit == CardSuit.Rook)
        {
            // Tính hướng đẩy lùi (Vector đơn vị -1, 0, hoặc 1)
            int dirX = Mathf.Clamp(targetTile.gridX - kingTile.gridX, -1, 1);
            int dirY = Mathf.Clamp(targetTile.gridY - kingTile.gridY, -1, 1);

            PieceType enemyType = targetTile.currentPiece;
            targetTile.TakeDamage(damage);

            // Nếu Địch còn sống -> Thực hiện Knockback đẩy lùi 1 ô ra phía sau
            if (targetTile.currentPiece != PieceType.None)
            {
                int knockX = targetTile.gridX + dirX;
                int knockY = targetTile.gridY + dirY;

                // Kiểm tra ô phía sau có nằm trong bàn cờ và đang trống không
                if (knockX >= 0 && knockX < width && knockY >= 0 && knockY < height)
                {
                    TileData knockTile = gridMatrix[knockX, knockY].GetComponent<TileData>();
                    if (knockTile != null && knockTile.currentPiece == PieceType.None)
                    {
                        int remainHp = targetTile.currentPieceHP;
                        targetTile.SetPiece(PieceType.None, PieceFaction.Neutral);
                        knockTile.SetPiece(enemyType, PieceFaction.Enemy);
                        knockTile.currentPieceHP = remainHp;
                        knockTile.TakeDamage(0);
                        Debug.Log($"<color=orange>[Hệ Xe - Knockback] Đẩy lùi {enemyType} về ({knockX}, {knockY})!</color>");
                    }
                    else
                    {
                        // Đập lưng vào quân khác -> Chịu thêm +2 sát thương va chạm!
                        targetTile.TakeDamage(2);
                        Debug.Log("<color=red>[Va Chạm] Địch bị đẩy đập lưng vào vật cản, chịu thêm 2 sát thương!</color>");
                    }
                }
                else
                {
                    // Đập lưng vào mép tường bàn cờ -> Chịu thêm +2 sát thương!
                    targetTile.TakeDamage(2);
                    Debug.Log("<color=red>[Va Chạm] Địch bị đẩy đập lưng vào tường, chịu thêm 2 sát thương!</color>");
                }
            }
            return true;
        }

        // 3. HỆ TỐT & HỆ TƯỢNG: Gây sát thương trực tiếp
        // Gây sát thương chính lên mục tiêu đã chọn
        targetTile.TakeDamage(damage);
        int splashDmg = Mathf.Max(1, damage / 2); // Sát thương lan bằng 50% sát thương gốc

        // KÍCH HOẠT HIỆU ỨNG CỦA 6 CHIÊU THỨC MỚI
        switch (card.skillPattern)
        {
            case SkillPattern.PawnThrust:
            case SkillPattern.RookPiercing:
                // Đâm xuyên / Bắn xuyên thấu thêm 1 ô ngay phía sau mục tiêu
                int dirX = Mathf.Clamp(targetTile.gridX - kingTile.gridX, -1, 1);
                int dirY = Mathf.Clamp(targetTile.gridY - kingTile.gridY, -1, 1);
                DamageEnemyAt(targetTile.gridX + dirX, targetTile.gridY + dirY, damage);
                break;

            case SkillPattern.PawnSweep:
                // Chém quét ngang sang 2 ô bên trái và bên phải mục tiêu
                DamageEnemyAt(targetTile.gridX - 1, targetTile.gridY, damage);
                DamageEnemyAt(targetTile.gridX + 1, targetTile.gridY, damage);
                break;

            case SkillPattern.PawnVampiric:
                // Kiếm hút máu: Hồi ngay +3 HP cho Vua Ta (không vượt quá máu tối đa)
                savedPlayerKingHP = Mathf.Min(maxPlayerKingHP, savedPlayerKingHP + 3);
                kingTile.currentPieceHP = savedPlayerKingHP;
                kingTile.UpdateHealthVisual();
                break;

            case SkillPattern.KnightLeap:
            case SkillPattern.BishopNova:
                // Dậm chấn động / Bùng nổ phép lan 4 ô xung quanh điểm trúng đòn
                DamageEnemyAt(targetTile.gridX + 1, targetTile.gridY, splashDmg);
                DamageEnemyAt(targetTile.gridX - 1, targetTile.gridY, splashDmg);
                DamageEnemyAt(targetTile.gridX, targetTile.gridY + 1, splashDmg);
                DamageEnemyAt(targetTile.gridX, targetTile.gridY - 1, splashDmg);
                break;
        }
        return true;
    }

    void DamageEnemyAt(int x, int y, int dmg)
    {
        if (x >= 0 && x < width && y >= 0 && y < height && gridMatrix[x, y] != null)
        {
            TileData t = gridMatrix[x, y].GetComponent<TileData>();
            if (t != null && t.currentFaction == PieceFaction.Enemy)
            {
                t.TakeDamage(dmg);
            }
        }
    }

    // Hàm phụ trợ: Tìm 1 ô trống xung quanh để hất quân Địch ra khi Mã nhảy tới
    TileData FindEmptyAdjacentTile(TileData centerTile, TileData excludeTile)
    {
        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                if (dx == 0 && dy == 0) continue;
                int nx = centerTile.gridX + dx;
                int ny = centerTile.gridY + dy;

                if (nx >= 0 && nx < width && ny >= 0 && ny < height)
                {
                    TileData neighbor = gridMatrix[nx, ny].GetComponent<TileData>();
                    if (neighbor != null && neighbor != excludeTile && neighbor.currentPiece == PieceType.None)
                    {
                        return neighbor;
                    }
                }
            }
        }
        return null;
    }

    // HÀM CORE AI: Phe Địch tự động tiến công và đánh trả Vua Ta trong lượt của chúng
    public void ExecuteEnemyTurnAI()
    {
        TileData kingTile = GetPlayerKingTile();
        if (kingTile == null || gridMatrix == null) return;

        // 1. THỰC THI NGAY CHIÊU CỦA XE, MÃ, TƯỢNG ĐÚNG THEO VỆT CẢNH BÁO ĐỎ TỪ LƯỢT TRƯỚC
        ExecutePlannedEnemyActions();

        // 2. Gom danh sách CHỈ CÁC QUÂN TỐT (Pawn) của Địch để đi bộ từng bước
        List<TileData> enemyPawnTiles = new List<TileData>();
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (gridMatrix[x, y] == null) continue;
                TileData tile = gridMatrix[x, y].GetComponent<TileData>();
                if (tile != null && tile.currentFaction == PieceFaction.Enemy && tile.currentPiece == PieceType.Pawn)
                {
                    enemyPawnTiles.Add(tile);
                }
            }
        }

        // 3. Duyệt qua từng quân Tốt (Pawn) để tiến lên hoặc chém cận chiến
        foreach (TileData enemyTile in enemyPawnTiles)
        {
            if (enemyTile.currentPiece != PieceType.Pawn) continue;

            int distToKingX = Mathf.Abs(enemyTile.gridX - kingTile.gridX);
            int distToKingY = Mathf.Abs(enemyTile.gridY - kingTile.gridY);

            if (distToKingX <= 1 && distToKingY <= 1)
            {
                // ÁP SÁT THÀNH CÔNG -> TẤN CÔNG VUA TA (Gây 3 sát thương)
                kingTile.TakeDamage(3);
                Debug.Log($"<color=red>[AI Địch] Tốt tại ({enemyTile.gridX},{enemyTile.gridY}) chém Vua Ta mất 3 máu!</color>");
            }
            else
            {
                // CHƯA TỚI TẦM ĐÁNH -> TIẾN LÊN 1 BƯỚC VỀ PHÍA VUA TA
                int stepX = (kingTile.gridX > enemyTile.gridX) ? 1 : (kingTile.gridX < enemyTile.gridX ? -1 : 0);
                int stepY = (kingTile.gridY > enemyTile.gridY) ? 1 : (kingTile.gridY < enemyTile.gridY ? -1 : 0);

                int nextX = enemyTile.gridX + stepX;
                int nextY = enemyTile.gridY + stepY;

                TileData targetMoveTile = GetValidEmptyTile(nextX, nextY);
                if (targetMoveTile == null && stepY != 0) targetMoveTile = GetValidEmptyTile(enemyTile.gridX, enemyTile.gridY + stepY);
                if (targetMoveTile == null && stepX != 0) targetMoveTile = GetValidEmptyTile(enemyTile.gridX + stepX, enemyTile.gridY);

                if (targetMoveTile != null)
                {
                    int remainHp = enemyTile.currentPieceHP;

                    enemyTile.SetPiece(PieceType.None, PieceFaction.Neutral);
                    targetMoveTile.SetPiece(PieceType.Pawn, PieceFaction.Enemy);
                    targetMoveTile.currentPieceHP = remainHp;
                    targetMoveTile.TakeDamage(0);
                }
            }
        }

        // 4. VẼ VỆT CẢNH BÁO MỚI CHO XE, MÃ, TƯỢNG TRƯỚC KHI TRẢ LƯỢT VỀ PHE TA
        PlanEnemyTelegraphs();
    }


    // Hàm phụ trợ: Kiểm tra ô tọa độ (x, y) có hợp lệ và đang trống hay không
    TileData GetValidEmptyTile(int x, int y)
    {
        if (x >= 0 && x < width && y >= 0 && y < height && gridMatrix[x, y] != null)
        {
            TileData t = gridMatrix[x, y].GetComponent<TileData>();
            if (t != null && t.currentPiece == PieceType.None) return t;
        }
        return null;
    }

    // HÀM XỬ LÝ KHI HẠ GỤC VUA ĐỊCH (THẮNG ROUND)

    void OpenPostBattleDraft()
    {
        if (CardRewardManager.Instance != null)
        {
            CardRewardManager.Instance.ShowPostBattleCardDraft();
        }
        else
        {
            ProceedToNextRound();
        }
    }

    public void ProceedToNextRound()
    {
        // 1. Lưu lại lượng máu hiện tại của Vua Ta trước khi sang Round mới
        if (gridMatrix != null)
        {
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    if (gridMatrix[x, y] == null) continue;
                    TileData t = gridMatrix[x, y].GetComponent<TileData>();
                    if (t != null && t.currentFaction == PieceFaction.Player && t.currentPiece == PieceType.King)
                    {
                        savedPlayerKingHP = t.currentPieceHP;
                        break;
                    }
                }
            }
        }

        NextRound(); // Tăng currentRound, tự phình map nếu chạm mốc và sinh lại đội hình mới!

        var deck = FindAnyObjectByType<DeckManager>();
        if (deck != null)
        {
            DeckManager.IsPlayerTurn = true;
            deck.currentTurn = DeckManager.TurnFaction.Player;
            if (deck.turnNotificationText != null) deck.turnNotificationText.text = "<color=green>LƯỢT PHE TA</color>";

            // >>> ĐẶT LẠI LƯỢT VỀ 1 KHI SANG ROUND MỚI <<<
            deck.ResetTurnCounter();
            deck.StartNewRoundDeck(); // <<< THU HỒI BÀI CŨ, XÁO LẠI VÀ BỐC ĐỦ 5 LÁ CHO ROUND MỚI
        }

        if (ManaManager.Instance != null)
        {
            ManaManager.Instance.ResetManaForNewTurn();
        }
    }

    // HÀM XỬ LÝ KHI VUA TA TỬ TRẬN (THUA CUỘC -> CHƠI LẠI TỪ ROUND 1)
    public void OnBattleDefeat()
    {
        DeckManager.IsPlayerTurn = false;
        var deck = FindAnyObjectByType<DeckManager>();
        if (deck != null && deck.turnNotificationText != null)
        {
            deck.turnNotificationText.text = "<color=red>THẤT BẠI! KHỞI ĐỘNG LẠI ROUND 1...</color>";
        }

        // Sau 2.5 giây tự động reset toàn bộ ván chơi về lại Round 1
        Invoke(nameof(RestartRunFromRoundOne), 2.5f);
    }


    void RestartRunFromRoundOne()
    {
        // 1. Hồi đầy chỉ số gốc TRƯỚC khi dựng lại bàn cờ (để Vua Ta sinh ra có đủ 30 HP)
        currentRound = 1;
        savedPlayerKingHP = maxPlayerKingHP;
        if (GoldManager.Instance != null)
        {
            GoldManager.Instance.ResetGoldForNewRun();
        }

        RebuildGridMidGame();
        UpdateRoundUI();

        // 2. Reset toàn bộ bộ bài về 12 lá gốc (cấp 0), đặt lại lượt và rút 5 lá mới
        var deck = FindAnyObjectByType<DeckManager>();
        if (deck != null)
        {
            deck.ResetDeckToDefault(); // Xóa bài mới, reset nâng cấp về 0 và trả lại 1/1 Vé
            deck.ResetTurnCounter();
            deck.StartNewRoundDeck();  // Dọn tay bài cũ, xáo lại 12 lá gốc và bốc 5 lá mới

            if (deck.turnNotificationText != null)
            {
                deck.turnNotificationText.text = "<color=green>LƯỢT PHE TA</color>";
            }
        }

        // 3. Hồi đầy Mana và Bước đi
        if (ManaManager.Instance != null)
        {
            ManaManager.Instance.ResetManaForNewTurn();
        }

        Debug.Log("<color=yellow>[New Run] Đã reset toàn bộ trận đấu về lại Round 1!</color>");
    }

    public void OnBattleVictory()
    {
        // 1. Vàng cơ bản cố định mỗi trận thắng
        int baseGold = 25;

        // 2. Kiểm tra Bonus 1: DIỆT SẠCH QUÂN ĐỊCH (Full Clear)
        int remainingEnemies = 0;
        if (gridMatrix != null)
        {
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    if (gridMatrix[x, y] == null) continue;
                    TileData tile = gridMatrix[x, y].GetComponent<TileData>();
                    if (tile != null && tile.currentFaction == PieceFaction.Enemy && tile.currentPiece != PieceType.None)
                    {
                        remainingEnemies++;
                    }
                }
            }
        }
        int clearBonus = (remainingEnemies == 0) ? 20 : 0; // Quét sạch 100% địch thưởng +20 Vàng!

        // 3. Kiểm tra Bonus 2: THẮNG CÀNG SỚM CÀNG NHIỀU TIỀN (Dựa trên Lượt hiện tại: Lượt 1 -> +20, Lượt 2 -> +15, Lượt 3 -> +10, Lượt 4 -> +5)
        var deck = FindAnyObjectByType<DeckManager>();
        int turnsUsed = (deck != null) ? deck.currentTurnCount : 5;
        int speedBonus = Mathf.Max(0, (5 - turnsUsed) * 5);

        int totalRewardGold = baseGold + clearBonus + speedBonus;

        if (GoldManager.Instance != null)
        {
            GoldManager.Instance.AddGold(totalRewardGold);
        }

        // Tạo chuỗi hiển thị chi tiết các khoản thưởng lên màn hình
        string bonusDetail = $"Cơ bản: +{baseGold}";
        if (clearBonus > 0) bonusDetail += $" | Diệt sạch: +{clearBonus}";
        if (speedBonus > 0) bonusDetail += $" | Tốc chiến: +{speedBonus}";

        if (deck != null && deck.turnNotificationText != null)
        {
            deck.turnNotificationText.text = $"<color=#FFD700>CHIẾN THẮNG! +{totalRewardGold} VÀNG</color>\n<size=65%><color=#00FFFF>({bonusDetail})</color></size>";
        }

        Debug.Log($"<color=#FFD700>[Thưởng Chiến Thắng] Tổng +{totalRewardGold} Vàng ({bonusDetail})</color>");

        DeckManager.IsPlayerTurn = false;
        Invoke(nameof(OpenPostBattleDraft), 1.8f); // Tăng lên 1.8s để người chơi kịp đọc rõ bảng cộng Vàng bonus!
    }

    void SpawnEnemiesByBudget()
    {
        // 1. Tính quỹ điểm ẩn: Khởi đầu 5 điểm, mỗi 4 Round tăng thêm +2 điểm
        int budget = 5 + ((currentRound - 1) / 4) * 2;
        Debug.Log($"<color=orange>[Enemy Director] Round {currentRound} - Quỹ điểm ẩn của Địch: {budget} điểm</color>");

        // Lấy danh sách các ô trống ở 2 hàng trên cùng (y = height - 1 và height - 2) để thả quân
        List<TileData> spawnSlots = new List<TileData>();
        for (int y = height - 1; y >= height - 2; y--)
        {
            for (int x = 0; x < width; x++)
            {
                if (gridMatrix[x, y] == null) continue;
                TileData t = gridMatrix[x, y].GetComponent<TileData>();
                if (t != null && t.currentPiece == PieceType.None)
                {
                    spawnSlots.Add(t);
                }
            }
        }

        // Xáo trộn ngẫu nhiên vị trí đứng của lính Địch
        for (int i = 0; i < spawnSlots.Count; i++)
        {
            TileData temp = spawnSlots[i];
            int r = Random.Range(i, spawnSlots.Count);
            spawnSlots[i] = spawnSlots[r];
            spawnSlots[r] = temp;
        }

        // 2. Chi tiêu quỹ điểm để thả quân vào các ô trống
        int slotIndex = 0;
        while (budget > 0 && slotIndex < spawnSlots.Count)
        {
            PieceType chosenType = PieceType.Pawn;
            int cost = 1;

            // Từ Round 3 trở đi: Mở khóa Xe (5đ), Mã (3đ), Tượng (3đ)
            if (currentRound >= 3)
            {
                List<PieceType> pool = new List<PieceType> { PieceType.Pawn };
                if (budget >= 3) { pool.Add(PieceType.Knight); pool.Add(PieceType.Bishop); }
                if (budget >= 5) { pool.Add(PieceType.Rook); }

                chosenType = pool[Random.Range(0, pool.Count)];
                if (chosenType == PieceType.Rook) cost = 5;
                else if (chosenType == PieceType.Knight || chosenType == PieceType.Bishop) cost = 3;
                else cost = 1;
            }

            budget -= cost;
            spawnSlots[slotIndex].SetPiece(chosenType, PieceFaction.Enemy);
            slotIndex++;
        }
    }



}


