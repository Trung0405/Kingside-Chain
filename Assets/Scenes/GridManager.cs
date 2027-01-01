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

    [Header("Hình Ảnh Quân Cờ 2.5D (Kéo ảnh Sprite vào đây)")]
    public Sprite playerKingSprite;
    public Sprite enemyKingSprite;
    public Sprite enemyPawnSprite;
    public Sprite enemyKnightSprite;
    public Sprite enemyBishopSprite;
    public Sprite enemyRookSprite;
    private GameObject arenaContainer;

    public Sprite GetPieceSprite(PieceType type, PieceFaction faction)
    {
        if (faction == PieceFaction.Player && type == PieceType.King) return playerKingSprite;
        if (faction == PieceFaction.Enemy)
        {
            switch (type)
            {
                case PieceType.King: return enemyKingSprite;
                case PieceType.Pawn: return enemyPawnSprite;
                case PieceType.Knight: return enemyKnightSprite;
                case PieceType.Bishop: return enemyBishopSprite;
                case PieceType.Rook: return enemyRookSprite;
            }
        }
        return null;
    }


    public int CurrentRound
    {
        get => currentRound;
        set
        {
            if (currentRound != value)
            {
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

                // 1. Tô màu cam mờ toàn bộ các ô quân đặc biệt có thể nhảy/vươn tới
                ShowEnemyPotentialRange(tile);

                if (tile.currentPiece == PieceType.Rook)
                    PlanRookCharge(tile, kingTile);
                else if (tile.currentPiece == PieceType.Knight)
                    PlanKnightAoEJump(tile, kingTile);
                else if (tile.currentPiece == PieceType.Bishop)
                    PlanBishopZigzag(tile, kingTile);
            }
        }
    }

    // 1. XE ĐỊCH: Húc thẳng nếu thông đường; nếu bị đồng đội chặn mặt thì tự động lách sang làn trống bên cạnh!
    void PlanRookCharge(TileData rook, TileData king)
    {
        EnemyActionPlan plan = new EnemyActionPlan { attackerTile = rook, pieceType = PieceType.Rook };

        int dx = 0;
        int dy = 0;
        int maxSteps = Mathf.Max(width, height);

        if (rook.gridX == king.gridX)
        {
            dy = (int)Mathf.Sign(king.gridY - rook.gridY);
            TraceRookLine(rook.gridX, rook.gridY, 0, dy, maxSteps, plan);

            // Nếu bị đồng đội đứng chắn ngay trước mặt (không đi được bước nào) -> Tự động lách ngang 1 ô sang trái hoặc phải để thoát kẹt!
            if (plan.dangerTiles.Count == 0)
            {
                int sideDir = (rook.gridX > width / 2) ? -1 : 1; // Ưu tiên lách vào phía trung tâm bàn cờ
                TraceRookLine(rook.gridX, rook.gridY, sideDir, 0, 1, plan);
                if (plan.dangerTiles.Count == 0)
                    TraceRookLine(rook.gridX, rook.gridY, -sideDir, 0, 1, plan);
            }
        }
        else if (rook.gridY == king.gridY)
        {
            dx = (int)Mathf.Sign(king.gridX - rook.gridX);
            TraceRookLine(rook.gridX, rook.gridY, dx, 0, maxSteps, plan);

            // Nếu bị đồng đội chắn ngang -> Tự động lách dọc 1 ô (tiến hoặc lùi) để thoát kẹt!
            if (plan.dangerTiles.Count == 0)
            {
                int vertDir = (rook.gridY > king.gridY) ? -1 : 1;
                TraceRookLine(rook.gridX, rook.gridY, 0, vertDir, 1, plan);
                if (plan.dangerTiles.Count == 0)
                    TraceRookLine(rook.gridX, rook.gridY, 0, -vertDir, 1, plan);
            }
        }
        else
        {
            // Lệch cả hàng lẫn cột -> Trượt thẳng 1 trục để khóa góc, nếu kẹt đồng đội thì thử trục còn lại!
            int diffX = king.gridX - rook.gridX;
            int diffY = king.gridY - rook.gridY;

            if (Mathf.Abs(diffX) <= Mathf.Abs(diffY))
            {
                TraceRookLine(rook.gridX, rook.gridY, (int)Mathf.Sign(diffX), 0, Mathf.Abs(diffX), plan);
                if (plan.dangerTiles.Count == 0)
                    TraceRookLine(rook.gridX, rook.gridY, 0, (int)Mathf.Sign(diffY), Mathf.Abs(diffY), plan);
            }
            else
            {
                TraceRookLine(rook.gridX, rook.gridY, 0, (int)Mathf.Sign(diffY), Mathf.Abs(diffY), plan);
                if (plan.dangerTiles.Count == 0)
                    TraceRookLine(rook.gridX, rook.gridY, (int)Mathf.Sign(diffX), 0, Mathf.Abs(diffX), plan);
            }
        }
        if (plan.destinationTile != null && plan.destinationTile != king)
        {
            plan.destinationTile.SetDangerWarning(true, new Color(1f, 0.85f, 0.1f, 1f)); // Tô Vàng điểm dừng của Xe
            ShowPreviewAttackFromLanding(plan.destinationTile, king, PieceType.Rook);    // Chiếu vệt Đỏ hướng húc tiếp theo!
        }

        if (plan.dangerTiles.Count > 0) currentEnemyPlans.Add(plan);
    }

    // Hàm phụ trợ: Tìm ô nhảy chữ L trống gần Vua Ta nhất từ vị trí hiện tại của Mã
    TileData FindBestKnightLandingTile(TileData knight, TileData king)
    {
        int[] lx = { -2, -2, -1, -1, 1, 1, 2, 2 };
        int[] ly = { -1, 1, -2, 2, -2, 2, -1, 1 };

        TileData bestLanding = null;
        float minDist = 999f;

        for (int i = 0; i < 8; i++)
        {
            int nx = knight.gridX + lx[i];
            int ny = knight.gridY + ly[i];
            if (nx >= 0 && nx < width && ny >= 0 && ny < height && gridMatrix[nx, ny] != null)
            {
                TileData candidate = gridMatrix[nx, ny].GetComponent<TileData>();
                if (candidate != null && candidate.currentPiece == PieceType.None)
                {
                    float dist = Vector2.Distance(new Vector2(nx, ny), new Vector2(king.gridX, king.gridY));
                    if (dist < minDist)
                    {
                        minDist = dist;
                        bestLanding = candidate;
                    }
                }
            }
        }
        return bestLanding;
    }

        // Lấy đúng 3 ô trước mặt ô Vàng theo HƯỚNG NHẢY CHỮ L của con Mã (Trái / Phải / Lên / Xuống)!
    List<TileData> GetKnightFront3Tiles(TileData knightOrigin, TileData yellowLanding)
    {
        List<TileData> redTiles = new List<TileData>();

        int jumpX = yellowLanding.gridX - knightOrigin.gridX; // -2, -1, +1, hoặc +2
        int jumpY = yellowLanding.gridY - knightOrigin.gridY; // -2, -1, +1, hoặc +2

        if (Mathf.Abs(jumpX) > Mathf.Abs(jumpY))
        {
            // Mã nhảy ngang (Trái -2 hoặc Phải +2) -> Chém 3 ô cột dọc ngay trước hướng nhảy!
            int dirX = (jumpX > 0) ? 1 : -1;
            for (int oy = -1; oy <= 1; oy++)
            {
                int ax = yellowLanding.gridX + dirX;
                int ay = yellowLanding.gridY + oy;
                if (ax >= 0 && ax < width && ay >= 0 && ay < height && gridMatrix[ax, ay] != null)
                {
                    redTiles.Add(gridMatrix[ax, ay].GetComponent<TileData>());
                }
            }
        }
        else
        {
            // Mã nhảy dọc (Xuống -2 hoặc Lên +2) -> Chém 3 ô hàng ngang ngay trước hướng nhảy!
            int dirY = (jumpY > 0) ? 1 : -1;
            for (int ox = -1; ox <= 1; ox++)
            {
                int ax = yellowLanding.gridX + ox;
                int ay = yellowLanding.gridY + dirY;
                if (ax >= 0 && ax < width && ay >= 0 && ay < height && gridMatrix[ax, ay] != null)
                {
                    redTiles.Add(gridMatrix[ax, ay].GetComponent<TileData>());
                }
            }
        }

        return redTiles;
    }


    // 2. MÃ ĐỊCH: Hiển thị Ô Vàng (điểm đáp gần Vua nhất) + 5 Ô Đỏ hình chữ U xoay theo ô Vàng!
    void PlanKnightAoEJump(TileData knight, TileData king)
    {
        TileData bestLanding = FindBestKnightLandingTile(knight, king);
        if (bestLanding != null)
        {
            EnemyActionPlan plan = new EnemyActionPlan
            {
                attackerTile = knight,
                pieceType = PieceType.Knight,
                destinationTile = bestLanding
            };

            // 1. Tô màu Vàng rực cho điểm đáp
            plan.dangerTiles.Add(bestLanding);
            bestLanding.SetDangerWarning(true, new Color(1f, 0.85f, 0.1f, 1f));

            // 2. Tô màu Đỏ Cam cho đúng 5 ô bao quanh ô Vàng hướng về phía Vua Ta!
            List<TileData> redTiles = GetKnightFront3Tiles(knight, bestLanding);
            foreach (TileData t in redTiles)
            {
                plan.dangerTiles.Add(t);
                t.SetDangerWarning(true);
            }

            currentEnemyPlans.Add(plan);
        }
    }



    // 3. TƯỢNG ĐỊCH (20 HP): Nếu cùng đường chéo thì bắn tia phép chéo tới Vua; nếu lệch thì lướt chéo tới điểm giao đường chéo!
    void PlanBishopZigzag(TileData bishop, TileData king)
    {
        EnemyActionPlan plan = new EnemyActionPlan { attackerTile = bishop, pieceType = PieceType.Bishop };

        int diffX = king.gridX - bishop.gridX;
        int diffY = king.gridY - bishop.gridY;

        // Trường hợp 1: Đã thẳng đường chéo chính xác với Vua Ta -> Bắn tia phép đỏ cam thẳng tới Vua!
        if (Mathf.Abs(diffX) == Mathf.Abs(diffY))
        {
            int dx = (int)Mathf.Sign(diffX);
            int dy = (int)Mathf.Sign(diffY);
            TraceBishopDiagonal(bishop.gridX, bishop.gridY, dx, dy, Mathf.Abs(diffX), plan, false);
            if (plan.dangerTiles.Count > 0) currentEnemyPlans.Add(plan);
            return;
        }

        // Trường hợp 1.5: Nếu đã áp sát trong bán kính 2.5 ô quanh Vua Ta (dù lệch màu ô!) -> Niệm chú Vòng Tròn Phép 8 ô xung quanh Vua / quanh Tượng!
        float currentDist = Vector2.Distance(new Vector2(bishop.gridX, bishop.gridY), new Vector2(king.gridX, king.gridY));
        if (currentDist <= 2.5f)
        {
            // Khóa mục tiêu thẳng vào ô của Vua Ta và 4 ô kề bên Vua!
            int[] tx = { 0, -1, 1, 0, 0 };
            int[] ty = { 0, 0, 0, -1, 1 };
            for (int i = 0; i < 5; i++)
            {
                int ax = king.gridX + tx[i];
                int ay = king.gridY + ty[i];
                if (ax >= 0 && ax < width && ay >= 0 && ay < height)
                {
                    TileData targetAoE = gridMatrix[ax, ay].GetComponent<TileData>();
                    plan.dangerTiles.Add(targetAoE);
                    targetAoE.SetDangerWarning(true); // Tô ĐỎ CAM khóa thẳng vào mặt Vua Ta!
                }
            }
            if (plan.dangerTiles.Count > 0) currentEnemyPlans.Add(plan);
            return;
        }


        // Trường hợp 2: Quét 4 hướng chéo (1-2 ô) tìm góc gần Vua nhất (kể cả khác màu ô vẫn áp sát khóa góc!)
        int[] diagX = { -1, 1, -1, 1 };
        int[] diagY = { 1, 1, -1, -1 };

        int bestDirX = 0;
        int bestDirY = 0;
        int bestSteps = 0;
        float bestScore = -999f;

        for (int d = 0; d < 4; d++)
        {
            for (int step = 1; step <= 2; step++)
            {
                int nx = bishop.gridX + diagX[d] * step;
                int ny = bishop.gridY + diagY[d] * step;

                if (nx < 0 || nx >= width || ny < 0 || ny >= height) break;
                TileData checkTile = gridMatrix[nx, ny].GetComponent<TileData>();
                if (checkTile.currentPiece != PieceType.None) break;

                // Độ lệch so với đường chéo của Vua (0 = thẳng chéo tuyệt đối, 1 = lệch 1 ô sát đường chéo)
                int diagOffset = Mathf.Abs(Mathf.Abs(king.gridX - nx) - Mathf.Abs(king.gridY - ny));
                // Ưu tiên chọn ô đáp tiến gần Vua Ta nhất (và ưu tiên sải bước dài 2 ô thay vì thụt lùi về 1 ô!)
                float distToKing = Vector2.Distance(new Vector2(nx, ny), new Vector2(king.gridX, king.gridY));
                float score = -distToKing * 10f + step * 2f;


                if (score > bestScore)
                {
                    bestScore = score;
                    bestDirX = diagX[d];
                    bestDirY = diagY[d];
                    bestSteps = step;
                }
            }
        }

        if (bestSteps > 0)
        {
            TraceBishopDiagonal(bishop.gridX, bishop.gridY, bestDirX, bestDirY, bestSteps, plan, true);
        }

        if (plan.destinationTile != null && plan.destinationTile != king)
        {
            plan.destinationTile.SetDangerWarning(true, new Color(1f, 0.85f, 0.1f, 1f)); // Tô Vàng điểm đáp của Tượng
            ShowPreviewAttackFromLanding(plan.destinationTile, king, PieceType.Bishop);  // Chiếu vệt Đỏ tia phép tiếp theo!
        }

        if (plan.dangerTiles.Count > 0) currentEnemyPlans.Add(plan);
    }


    void TraceBishopDiagonal(int startX, int startY, int dx, int dy, int maxSteps, EnemyActionPlan plan, bool isRepositioning)
    {
        int cx = startX + dx;
        int cy = startY + dy;
        int steps = 0;

        while (cx >= 0 && cx < width && cy >= 0 && cy < height && steps < maxSteps)
        {
            TileData step = gridMatrix[cx, cy].GetComponent<TileData>();
            if (step.currentFaction == PieceFaction.Enemy) break;

            plan.dangerTiles.Add(step);
            // Lướt chọn vị trí tô màu Hồng Tía sáng, bắn tia phép trực diện tô màu Đỏ Cam!
            if (isRepositioning)
                step.SetDangerWarning(true, new Color(0.95f, 0.25f, 0.65f, 1f));
            else
                step.SetDangerWarning(true);

            plan.destinationTile = step;

            if (step.currentFaction == PieceFaction.Player) break;

            cx += dx;
            cy += dy;
            steps++;
        }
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
        BuildRoyalArenaFrame();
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
                if (king != null && (attacker.gridX == king.gridX || attacker.gridY == king.gridY))
                {
                    int dx = (attacker.gridX == king.gridX) ? 0 : (int)Mathf.Sign(king.gridX - attacker.gridX);
                    int dy = (attacker.gridY == king.gridY) ? 0 : (int)Mathf.Sign(king.gridY - attacker.gridY);
                    int nextX = attacker.gridX + dx;
                    int nextY = attacker.gridY + dy;

                    // Chỉ bẻ hướng húc thẳng nếu ô ngay trước mặt không bị đồng đội chặn!
                    if (nextX >= 0 && nextX < width && nextY >= 0 && nextY < height &&
                        gridMatrix[nextX, nextY].GetComponent<TileData>().currentFaction != PieceFaction.Enemy)
                    {
                        plan.dangerTiles.Clear();
                        TraceRookLine(attacker.gridX, attacker.gridY, dx, dy, Mathf.Max(width, height), plan);
                    }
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
                TileData king = FindPlayerKingTile();
                TileData actualLanding = plan.destinationTile;

                // Nắn lại điểm đáp chữ L theo vị trí mới nhất của Vua Ta ("Vùng lên thay")!
                if (king != null)
                {
                    TileData updatedLanding = FindBestKnightLandingTile(attacker, king);
                    if (updatedLanding != null) actualLanding = updatedLanding;
                }

                if (actualLanding != null && actualLanding.currentPiece == PieceType.None)
                {
                    int hp = attacker.currentPieceHP;
                    attacker.SetPiece(PieceType.None, PieceFaction.Neutral);
                    actualLanding.SetPiece(PieceType.Knight, PieceFaction.Enemy);
                    actualLanding.currentPieceHP = hp;
                    actualLanding.UpdateHealthVisual();

                    // Gây sát thương hình nón 3 ô trước mặt hướng về phía Vua Ta
                    if (king != null)
                    {
                        List<TileData> hitCone = GetKnightFront3Tiles(king, actualLanding);
                        foreach (TileData t in hitCone)
                        {
                            if (t.currentFaction == PieceFaction.Player)
                            {
                                t.TakeDamage(atkDamage);
                            }
                        }
                    }
                }
            }

            else if (plan.pieceType == PieceType.Bishop)
            {
                int bishopDmg = 6;
                TileData finalDest = null;
                foreach (TileData t in plan.dangerTiles)
                {
                    if (t.currentFaction == PieceFaction.Player)
                    {
                        t.TakeDamage(bishopDmg);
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

                    // Nếu lướt tới ngay sát cạnh Vua Ta (cách 1 ô) -> Phóng phép cận chiến 5 sát thương!
                    TileData king = FindPlayerKingTile();
                    if (king != null && Mathf.Abs(finalDest.gridX - king.gridX) <= 1 && Mathf.Abs(finalDest.gridY - king.gridY) <= 1)
                    {
                        king.TakeDamage(5);
                    }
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
                PlanEnemyTelegraphs();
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
                    int currentKingShield = selectedKingTile.currentShield; // 1. Lưu lại Giáp hiện tại

                    // 2. Xóa Vua ở ô cũ và đặt Vua sang ô mới
                    selectedKingTile.SetPiece(PieceType.None, PieceFaction.Neutral);
                    clickedTile.SetPiece(PieceType.King, PieceFaction.Player);

                    // 3. Ép lại đúng lượng máu thực tế cho ô mới & đồng bộ savedPlayerKingHP
                    clickedTile.currentPieceHP = currentKingHp;
                    clickedTile.currentShield = currentKingShield;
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
                PlanEnemyTelegraphs();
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

    // 2. KIỂM TRA XEM Ô MỤC TIÊU CÓ NẰM TRONG TẦM ĐÁNH CỦA LÁ BÀI KHÔNG
    public bool IsTileInCardRange(CardData card, TileData targetTile)
    {
        TileData kingTile = GetPlayerKingTile();
        if (card == null || kingTile == null || targetTile == null) return false;

        // Cho phép lá bài tạo Giáp (PawnGuard) thả trực tiếp lên ô của Vua Ta!
        if (card.skillPattern == SkillPattern.PawnGuard)
        {
            return targetTile == kingTile;
        }

        int dx = Mathf.Abs(targetTile.gridX - kingTile.gridX);
        int dy = Mathf.Abs(targetTile.gridY - kingTile.gridY);

        if (dx == 0 && dy == 0) return false; // Không tự đánh vào chính mình

        switch (card.cardSuit)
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

    public void HighlightCardAttackRange(bool show, CardData card)
    {
        ClearMoveHighlights(true);

        if (!show || card == null || gridMatrix == null) return;

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (gridMatrix[x, y] == null) continue;
                TileData tile = gridMatrix[x, y].GetComponent<TileData>();
                if (tile != null && IsTileInCardRange(card, tile))
                {
                    Color rangeColor;
                    if (card.skillPattern == SkillPattern.PawnGuard && tile.currentFaction == PieceFaction.Player)
                    {
                        rangeColor = new Color(0.1f, 0.85f, 1f, 1f); // Xanh Lơ: Ô Vua Ta nhận Giáp Khiên!
                    }
                    else if (tile.currentFaction == PieceFaction.Enemy)
                    {
                        rangeColor = new Color(1f, 0.25f, 0.25f, 1f); // Đỏ rực: Mục tiêu tấn công
                    }
                    else if (card.cardSuit == CardSuit.Knight && tile.currentFaction == PieceFaction.Neutral)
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



    public bool ExecuteCardSkill(CardData card, TileData targetTile)
    {
        TileData kingTile = GetPlayerKingTile();
        if (kingTile == null || targetTile == null || card == null) return false;

        // 0. LÁ BÀI PHÒNG THỦ / TẠO GIÁP (PawnGuard): Thả lên Vua Ta để nhận +8 Giáp Khiên!
        if (card.skillPattern == SkillPattern.PawnGuard)
        {
            if (targetTile != kingTile) return false; // Bắt buộc thả trúng Vua Ta
            kingTile.AddShield(8);
            Debug.Log("<color=cyan>[Phòng Thủ] Vua Ta nhận +8 Giáp Khiên!</color>");
            return true;
        }

        int damage = card.GetFinalAttack() + kingTile.bonusStrength;

        // 1. HỆ MÃ (KNIGHT): Nhảy chữ L tới ô chỉ định (Trống hoặc có Địch đều nhảy được)
        if (card.cardSuit == CardSuit.Knight)
        {
            if (targetTile.currentFaction == PieceFaction.Player) return false;

            if (targetTile.currentFaction == PieceFaction.Enemy)
            {
                PieceType enemyType = targetTile.currentPiece;
                targetTile.TakeDamage(damage);

                if (targetTile.currentPiece != PieceType.None)
                {
                    TileData pushTile = FindEmptyAdjacentTile(targetTile, kingTile);
                    if (pushTile != null)
                    {
                        pushTile.SetPiece(enemyType, PieceFaction.Enemy);
                        pushTile.currentPieceHP = targetTile.currentPieceHP;
                        pushTile.UpdateHealthVisual();
                    }
                    else
                    {
                        targetTile.TakeDamage(999);
                    }
                }
            }

            // Kích hoạt chiêu thức đặc biệt của hệ Mã (VD: KnightLeap nổ lan 4 ô xung quanh điểm đáp)
            ApplySkillPatternEffects(card, kingTile, targetTile, damage);

            // Di chuyển Vua Ta từ ô cũ nhảy thẳng tới đáp xuống ô chữ L!
            int kingHp = kingTile.currentPieceHP;
            kingTile.SetPiece(PieceType.None, PieceFaction.Neutral);
            targetTile.SetPiece(PieceType.King, PieceFaction.Player);
            targetTile.currentPieceHP = kingHp;
            targetTile.UpdateHealthVisual();
            savedPlayerKingHP = kingHp;

            PlanEnemyTelegraphs();
            return true;
        }

        // CÁC HỆ CÒN LẠI (TỐT, TƯỢNG, XE): Bắt buộc phải nhắm trúng quân Địch
        if (targetTile.currentFaction != PieceFaction.Enemy)
        {
            PlanEnemyTelegraphs();
            return false;
        }

        // 2. HỆ XE (ROOK): Phân biệt giữa Pháo Xuyên Giáp (RookPiercing) và Pháo Đẩy Lùi thường
        if (card.cardSuit == CardSuit.Rook)
        {
            int dirX = Mathf.Clamp(targetTile.gridX - kingTile.gridX, -1, 1);
            int dirY = Mathf.Clamp(targetTile.gridY - kingTile.gridY, -1, 1);

            if (card.skillPattern == SkillPattern.RookPiercing)
            {
                // Bắn tia xuyên suốt toàn bộ hàng/cột từ ngay sát mặt Vua Ta tới tận mép bàn cờ!
                int cx = kingTile.gridX + dirX;
                int cy = kingTile.gridY + dirY;
                while (cx >= 0 && cx < width && cy >= 0 && cy < height)
                {
                    DamageEnemyAt(cx, cy, damage);
                    cx += dirX;
                    cy += dirY;
                }
                return true;
            }

            // Hệ Xe thường (The Rook - Fire): Gây sát thương + Đẩy lùi 1 ô
            PieceType enemyType = targetTile.currentPiece;
            targetTile.TakeDamage(damage);

            if (targetTile.currentPiece != PieceType.None)
            {
                int knockX = targetTile.gridX + dirX;
                int knockY = targetTile.gridY + dirY;

                if (knockX >= 0 && knockX < width && knockY >= 0 && knockY < height)
                {
                    TileData knockTile = gridMatrix[knockX, knockY].GetComponent<TileData>();
                    if (knockTile != null && knockTile.currentPiece == PieceType.None)
                    {
                        int remainHp = targetTile.currentPieceHP;
                        targetTile.SetPiece(PieceType.None, PieceFaction.Neutral);
                        knockTile.SetPiece(enemyType, PieceFaction.Enemy);
                        knockTile.currentPieceHP = remainHp;
                        knockTile.UpdateHealthVisual();
                    }
                    else
                    {
                        targetTile.TakeDamage(2);
                    }
                }
                else
                {
                    targetTile.TakeDamage(2);
                }
            }

            PlanEnemyTelegraphs();
            return true;
        }

        // 3. HỆ TỐT & HỆ TƯỢNG: Gây sát thương chính + Kích hoạt hiệu ứng chiêu thức mở rộng
        targetTile.TakeDamage(damage);
        ApplySkillPatternEffects(card, kingTile, targetTile, damage);

        return true;
    }

    void ApplySkillPatternEffects(CardData card, TileData kingTile, TileData targetTile, int damage)
    {
        int splashDmg = Mathf.Max(1, damage / 2);

        // 1. Xử lý hình dạng chiêu thức (AOE, Xuyên thấu, Hút máu)
        switch (card.skillPattern)
        {
            case SkillPattern.PawnThrust:
                int tDirX = Mathf.Clamp(targetTile.gridX - kingTile.gridX, -1, 1);
                int tDirY = Mathf.Clamp(targetTile.gridY - kingTile.gridY, -1, 1);
                DamageEnemyAt(targetTile.gridX + tDirX, targetTile.gridY + tDirY, damage);
                break;

            case SkillPattern.PawnSweep:
                DamageEnemyAt(targetTile.gridX - 1, targetTile.gridY, damage);
                DamageEnemyAt(targetTile.gridX + 1, targetTile.gridY, damage);
                break;

            case SkillPattern.PawnVampiric:
                savedPlayerKingHP = Mathf.Min(maxPlayerKingHP, savedPlayerKingHP + 3);
                kingTile.currentPieceHP = savedPlayerKingHP;
                kingTile.UpdateHealthVisual();
                break;

            case SkillPattern.KnightLeap:
                DamageEnemyAt(targetTile.gridX + 1, targetTile.gridY, splashDmg);
                DamageEnemyAt(targetTile.gridX - 1, targetTile.gridY, splashDmg);
                DamageEnemyAt(targetTile.gridX, targetTile.gridY + 1, splashDmg);
                DamageEnemyAt(targetTile.gridX, targetTile.gridY - 1, splashDmg);
                break;

            case SkillPattern.BishopNova:
                for (int ox = -1; ox <= 1; ox++)
                {
                    for (int oy = -1; oy <= 1; oy++)
                    {
                        if (ox == 0 && oy == 0) continue;
                        DamageEnemyAt(targetTile.gridX + ox, targetTile.gridY + oy, splashDmg);
                    }
                }
                break;
        }

        // 2. Xử lý hiệu ứng bất lợi độc lập (nếu mục tiêu vẫn còn sống sau đòn đánh)
        if (targetTile.currentPiece != PieceType.None && card.statusEffect != CardStatusEffect.None)
        {
            int val = Mathf.Max(1, card.statusValue); // Mặc định tối thiểu 1 nếu quên nhập số
            switch (card.statusEffect)
            {
                case CardStatusEffect.Bleed: targetTile.AddBleed(val); break;
                case CardStatusEffect.Vulnerable: targetTile.ApplyVulnerable(val); break;
                case CardStatusEffect.Stunned: targetTile.ApplyStun(val); break;
                case CardStatusEffect.Slowed: targetTile.ApplySlow(val); break;
                case CardStatusEffect.Burn: targetTile.AddBurn(val); break;
                case CardStatusEffect.Fear: targetTile.ApplyFear(val); break;
                case CardStatusEffect.Paralyzed: targetTile.ApplyParalyze(val); break;
            }
        }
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

    // Hiển thị mờ toàn bộ tầm hoạt động có thể nhảy/đi của quân đặc biệt
    void ShowEnemyPotentialRange(TileData enemy)
    {
        Color faintWarning = new Color(0.85f, 0.45f, 0.2f, 0.45f); // Cam mờ báo tầm hoạt động

        if (enemy.currentPiece == PieceType.Knight)
        {
            int[] lx = { -2, -2, -1, -1, 1, 1, 2, 2 };
            int[] ly = { -1, 1, -2, 2, -2, 2, -1, 1 };
            for (int i = 0; i < 8; i++)
            {
                int nx = enemy.gridX + lx[i];
                int ny = enemy.gridY + ly[i];
                if (nx >= 0 && nx < width && ny >= 0 && ny < height && gridMatrix[nx, ny] != null)
                {
                    TileData t = gridMatrix[nx, ny].GetComponent<TileData>();
                    if (t != null && t.currentPiece == PieceType.None)
                        t.SetDangerWarning(true, faintWarning);
                }
            }
        }
        else if (enemy.currentPiece == PieceType.Bishop)
        {
            int[] dx = { -1, 1, -1, 1 };
            int[] dy = { 1, 1, -1, -1 };
            for (int d = 0; d < 4; d++)
            {
                for (int step = 1; step <= 2; step++)
                {
                    int nx = enemy.gridX + dx[d] * step;
                    int ny = enemy.gridY + dy[d] * step;
                    if (nx < 0 || nx >= width || ny < 0 || ny >= height || gridMatrix[nx, ny] == null) break;
                    TileData t = gridMatrix[nx, ny].GetComponent<TileData>();
                    if (t == null || t.currentPiece != PieceType.None) break;
                    t.SetDangerWarning(true, faintWarning);
                }
            }
        }
        else if (enemy.currentPiece == PieceType.Rook)
        {
            int[] dx = { -1, 1, 0, 0 };
            int[] dy = { 0, 0, -1, 1 };
            for (int d = 0; d < 4; d++)
            {
                int cx = enemy.gridX + dx[d];
                int cy = enemy.gridY + dy[d];
                while (cx >= 0 && cx < width && cy >= 0 && cy < height && gridMatrix[cx, cy] != null)
                {
                    TileData t = gridMatrix[cx, cy].GetComponent<TileData>();
                    if (t == null || t.currentFaction == PieceFaction.Enemy) break;
                    t.SetDangerWarning(true, faintWarning);
                    if (t.currentFaction == PieceFaction.Player) break;
                    cx += dx[d];
                    cy += dy[d];
                }
            }
        }
    }

    // Hàm phụ trợ: Vẽ trước tia Đỏ Cam cảnh báo hướng tấn công tiếp theo từ ô điểm đáp (Ô Vàng) của Xe & Tượng!
    void ShowPreviewAttackFromLanding(TileData landingTile, TileData king, PieceType pieceType)
    {
        if (landingTile == null || king == null) return;

        if (pieceType == PieceType.Rook)
        {
            // Từ ô Vàng điểm dừng của Xe, chiếu trước đường thẳng nhắm vào Vua Ta
            if (landingTile.gridX == king.gridX || landingTile.gridY == king.gridY)
            {
                int dx = (landingTile.gridX == king.gridX) ? 0 : (int)Mathf.Sign(king.gridX - landingTile.gridX);
                int dy = (landingTile.gridY == king.gridY) ? 0 : (int)Mathf.Sign(king.gridY - landingTile.gridY);
                int cx = landingTile.gridX + dx;
                int cy = landingTile.gridY + dy;

                while (cx >= 0 && cx < width && cy >= 0 && cy < height && gridMatrix[cx, cy] != null)
                {
                    TileData t = gridMatrix[cx, cy].GetComponent<TileData>();
                    if (t == null || t.currentFaction == PieceFaction.Enemy) break;
                    t.SetDangerWarning(true); // Tô Đỏ Cam cảnh báo đường húc!
                    if (t.currentFaction == PieceFaction.Player) break;
                    cx += dx;
                    cy += dy;
                }
            }
        }

        else if (pieceType == PieceType.Bishop)
        {
            int diffX = king.gridX - landingTile.gridX;
            int diffY = king.gridY - landingTile.gridY;

            // 1. Nếu từ ô Vàng đã thẳng đường chéo với Vua -> Chiếu tia phép Đỏ Cam thẳng tới Vua!
            if (Mathf.Abs(diffX) == Mathf.Abs(diffY) && diffX != 0)
            {
                int dx = (int)Mathf.Sign(diffX);
                int dy = (int)Mathf.Sign(diffY);
                int cx = landingTile.gridX + dx;
                int cy = landingTile.gridY + dy;

                while (cx >= 0 && cx < width && cy >= 0 && cy < height && gridMatrix[cx, cy] != null)
                {
                    TileData t = gridMatrix[cx, cy].GetComponent<TileData>();
                    if (t == null || t.currentFaction == PieceFaction.Enemy) break;
                    t.SetDangerWarning(true);
                    if (t.currentFaction == PieceFaction.Player) break;
                    cx += dx;
                    cy += dy;
                }
            }
            else
            {
                // 2. Khi lướt Zigzag tới ô Vàng -> Hiện cảnh báo 4 ô đỏ dấu cộng (+) xung quanh ô Vàng!
                int[] tx = { -1, 1, 0, 0 };
                int[] ty = { 0, 0, -1, 1 };
                for (int i = 0; i < 4; i++)
                {
                    int ax = landingTile.gridX + tx[i];
                    int ay = landingTile.gridY + ty[i];
                    if (ax >= 0 && ax < width && ay >= 0 && ay < height && gridMatrix[ax, ay] != null)
                    {
                        gridMatrix[ax, ay].GetComponent<TileData>().SetDangerWarning(true);
                    }
                }
            }
        }
    }

    void BuildRoyalArenaFrame()
    {
        if (arenaContainer != null) Destroy(arenaContainer);
        if (gridMatrix == null || gridMatrix[0, 0] == null || gridMatrix[width - 1, height - 1] == null) return;

        arenaContainer = new GameObject("RoyalArenaEnvironment");

        // Lấy chính xác tọa độ thực tế từ 2 ô góc đối diện của bàn cờ!
        Vector3 bottomLeft = gridMatrix[0, 0].transform.position;
        Vector3 topRight = gridMatrix[width - 1, height - 1].transform.position;

        float minX = bottomLeft.x - cellSize * 0.5f;
        float maxX = topRight.x + cellSize * 0.5f;
        float minZ = bottomLeft.z - cellSize * 0.5f;
        float maxZ = topRight.z + cellSize * 0.5f;

        float boardWidth = maxX - minX;
        float boardHeight = maxZ - minZ;
        float centerX = (minX + maxX) * 0.5f;
        float centerZ = (minZ + maxZ) * 0.5f;

        // 1. Thảm sàn đấu Đá Đen Hoàng Gia trải rộng kín màn hình
        GameObject mat = GameObject.CreatePrimitive(PrimitiveType.Cube);
        mat.name = "ObsidianBattleMat";
        mat.transform.SetParent(arenaContainer.transform);
        mat.transform.position = new Vector3(centerX, -0.4f, centerZ);
        mat.transform.localScale = new Vector3(boardWidth + 30f, 0.1f, boardHeight + 24f);
        Destroy(mat.GetComponent<Collider>());
        ApplyUnlitColor(mat, new Color(0.067f, 0.082f, 0.122f, 1f), -20); // Đá Đen (#11151F)

        // 2. Bệ lót viền trong màu Xám Đá Tối
        GameObject innerBase = GameObject.CreatePrimitive(PrimitiveType.Cube);
        innerBase.name = "InnerStoneBase";
        innerBase.transform.SetParent(arenaContainer.transform);
        innerBase.transform.position = new Vector3(centerX, -0.25f, centerZ);
        innerBase.transform.localScale = new Vector3(boardWidth + 0.65f, 0.08f, boardHeight + 0.65f);
        Destroy(innerBase.GetComponent<Collider>());
        ApplyUnlitColor(innerBase, new Color(0.118f, 0.145f, 0.212f, 1f), -15);

        // 3. Bốn thanh viền Vàng Kim Hoàng Gia (#FACC15) ôm khít 4 mép bàn cờ!
        Color royalGold = new Color(0.98f, 0.80f, 0.08f, 1f);
        float borderThickness = 0.22f;
        float borderHeight = 0.08f;

        CreateBorderBar("GoldBorder_Top", new Vector3(centerX, -0.15f, maxZ + borderThickness * 0.5f), new Vector3(boardWidth + borderThickness * 2f, borderHeight, borderThickness), royalGold);
        CreateBorderBar("GoldBorder_Bottom", new Vector3(centerX, -0.15f, minZ - borderThickness * 0.5f), new Vector3(boardWidth + borderThickness * 2f, borderHeight, borderThickness), royalGold);
        CreateBorderBar("GoldBorder_Left", new Vector3(minX - borderThickness * 0.5f, -0.15f, centerZ), new Vector3(borderThickness, borderHeight, boardHeight), royalGold);
        CreateBorderBar("GoldBorder_Right", new Vector3(maxX + borderThickness * 0.5f, -0.15f, centerZ), new Vector3(borderThickness, borderHeight, boardHeight), royalGold);

        // 4. Đường chỉ Vàng Kim mảnh chạy viền ngoài (tạo khung thảm đấu trường 2 lớp chuẩn Yu-Gi-Oh!)
        Color dimGold = new Color(0.75f, 0.58f, 0.12f, 1f);
        float outerPad = 0.9f;
        float thinLine = 0.07f;

        CreateBorderBar("OuterTrim_Top", new Vector3(centerX, -0.2f, maxZ + outerPad), new Vector3(boardWidth + outerPad * 2f, 0.05f, thinLine), dimGold);
        CreateBorderBar("OuterTrim_Bottom", new Vector3(centerX, -0.2f, minZ - outerPad), new Vector3(boardWidth + outerPad * 2f, 0.05f, thinLine), dimGold);
        CreateBorderBar("OuterTrim_Left", new Vector3(minX - outerPad, -0.2f, centerZ), new Vector3(thinLine, 0.05f, boardHeight + outerPad * 2f), dimGold);
        CreateBorderBar("OuterTrim_Right", new Vector3(maxX + outerPad, -0.2f, centerZ), new Vector3(thinLine, 0.05f, boardHeight + outerPad * 2f), dimGold);

        // 5. Dựng hàng trụ đá & ngọn lửa/ngọc sáng dọc 2 bên cánh đấu trường!
        int pillarCount = Mathf.Max(3, height / 2 + 1);
        for (int i = 0; i < pillarCount; i++)
        {
            float t = (pillarCount == 1) ? 0.5f : (float)i / (pillarCount - 1);
            float pz = Mathf.Lerp(minZ - 0.5f, maxZ + 0.5f, t);

            // Trụ bên Trái & bên Phải cách mép bàn cờ 2.2 đơn vị
            SpawnArenaPillar(new Vector3(minX - 2.2f, 0f, pz), i == 0 || i == pillarCount - 1);
            SpawnArenaPillar(new Vector3(maxX + 2.2f, 0f, pz), i == 0 || i == pillarCount - 1);
        }

    }

    void CreateBorderBar(string barName, Vector3 pos, Vector3 scale, Color color)
    {
        GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bar.name = barName;
        bar.transform.SetParent(arenaContainer.transform);
        bar.transform.position = pos;
        bar.transform.localScale = scale;
        Destroy(bar.GetComponent<Collider>());
        ApplyUnlitColor(bar, color, -10);
    }

    void ApplyUnlitColor(GameObject obj, Color col, int sortOrder = -10)
    {
        Renderer r = obj.GetComponent<Renderer>();
        if (r == null) return;
        Shader sh = Shader.Find("Sprites/Default");
        if (sh != null) r.material.shader = sh;
        r.material.color = col;
        r.sortingOrder = sortOrder; // Luôn nằm dưới mặt bàn cờ (sortingOrder = 0), không bao giờ che ô cờ!
    }

    void SpawnArenaPillar(Vector3 basePos, bool isCornerMajor)
    {
        float pHeight = isCornerMajor ? 1.1f : 0.75f;
        float pWidth = isCornerMajor ? 0.55f : 0.42f;

        // Thân trụ đá đen
        GameObject pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pillar.name = "ArenaPillar";
        pillar.transform.SetParent(arenaContainer.transform);
        pillar.transform.position = new Vector3(basePos.x, pHeight * 0.5f - 0.3f, basePos.z);
        pillar.transform.localScale = new Vector3(pWidth, pHeight, pWidth);
        Destroy(pillar.GetComponent<Collider>());
        ApplyUnlitColor(pillar, new Color(0.16f, 0.20f, 0.29f, 1f), -5);

        // Viền mũ trụ màu Vàng Kim
        GameObject cap = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cap.name = "PillarGoldCap";
        cap.transform.SetParent(arenaContainer.transform);
        cap.transform.position = new Vector3(basePos.x, pHeight - 0.25f, basePos.z);
        cap.transform.localScale = new Vector3(pWidth + 0.14f, 0.12f, pWidth + 0.14f);
        Destroy(cap.GetComponent<Collider>());
        ApplyUnlitColor(cap, new Color(0.98f, 0.80f, 0.08f, 1f), -4);

        // Quả cầu lửa / pha lê phát sáng trên đỉnh trụ
        GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        orb.name = "PillarCrystalOrb";
        orb.transform.SetParent(arenaContainer.transform);
        orb.transform.position = new Vector3(basePos.x, pHeight - 0.02f, basePos.z);
        orb.transform.localScale = Vector3.one * (isCornerMajor ? 0.34f : 0.24f);
        Destroy(orb.GetComponent<Collider>());
        Color orbColor = isCornerMajor ? new Color(1f, 0.45f, 0.1f, 1f) : new Color(0.2f, 0.8f, 1f, 1f);
        ApplyUnlitColor(orb, orbColor, -3);
    }

}


