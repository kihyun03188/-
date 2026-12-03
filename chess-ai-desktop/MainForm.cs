using System.Drawing;
using System.Windows.Forms;

namespace KnightMind;

public sealed class MainForm : Form
{
    private readonly StockfishEngine engine;
    private ChessPosition game = new();
    private readonly List<string> playedMoves = new();
    private readonly Button[,] squares = new Button[8, 8];
    private readonly ListBox moveList = new();
    private readonly Label gameStatus = new();
    private readonly Label engineStatus = new();
    private readonly Label boardCaption = new();
    private readonly ComboBox difficultyCombo = new();
    private readonly ComboBox sideCombo = new();
    private readonly Button newGameButton = new();
    private readonly Button undoButton = new();
    private readonly Button hintButton = new();
    private readonly Button flipButton = new();

    private bool humanIsWhite = true;
    private bool flipped;
    private bool isBusy;
    private bool engineReady;
    private int selectedSquare = -1;
    private List<ChessMove> selectedMoves = new();
    private ChessMove? lastMove;
    private ChessMove? hintMove;
    private string statusMessage = "엔진을 준비하고 있습니다…";

    private static readonly Color LightSquare = Color.FromArgb(235, 220, 190);
    private static readonly Color DarkSquare = Color.FromArgb(153, 113, 76);
    private static readonly Color SelectedSquare = Color.FromArgb(91, 153, 207);
    private static readonly Color TargetSquare = Color.FromArgb(150, 190, 139);
    private static readonly Color LastMoveSquare = Color.FromArgb(208, 174, 91);
    private static readonly Color CheckSquare = Color.FromArgb(190, 92, 91);
    private static readonly Dictionary<char, string> PieceSymbols = new()
    {
        ['K'] = "♔", ['Q'] = "♕", ['R'] = "♖", ['B'] = "♗", ['N'] = "♘", ['P'] = "♙",
        ['k'] = "♚", ['q'] = "♛", ['r'] = "♜", ['b'] = "♝", ['n'] = "♞", ['p'] = "♟"
    };

    public MainForm()
    {
        engine = new StockfishEngine(Path.Combine(AppContext.BaseDirectory, "engine", "stockfish.exe"));

        Text = "KnightMind Chess · AI 대국";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1120, 790);
        MinimumSize = new Size(980, 700);
        BackColor = Color.FromArgb(12, 19, 32);
        ForeColor = Color.FromArgb(235, 242, 252);
        Font = new Font("Segoe UI", 9.5f);

        BuildUi();
        NewGame();

        Shown += async (_, _) => await InitializeEngineAsync();
        FormClosing += (_, _) => engine.Dispose();
    }

    private void BuildUi()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = BackColor,
            Padding = new Padding(16)
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));
        Controls.Add(root);

        var left = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = BackColor,
            Padding = new Padding(0, 0, 16, 0)
        };
        left.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        left.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.Controls.Add(left, 0, 0);

        var heading = new Label
        {
            Text = "KNIGHTMIND  /  CHESS AI",
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 17, FontStyle.Bold),
            ForeColor = Color.FromArgb(129, 226, 198),
            TextAlign = ContentAlignment.MiddleLeft
        };
        left.Controls.Add(heading, 0, 0);

        var boardFrame = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(5),
            BackColor = Color.FromArgb(23, 35, 53)
        };
        left.Controls.Add(boardFrame, 0, 1);

        var board = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 8,
            RowCount = 8,
            Margin = new Padding(0),
            BackColor = Color.FromArgb(23, 35, 53),
            CellBorderStyle = TableLayoutPanelCellBorderStyle.None
        };
        for (int i = 0; i < 8; i++)
        {
            board.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 12.5f));
            board.RowStyles.Add(new RowStyle(SizeType.Percent, 12.5f));
        }
        boardFrame.Controls.Add(board);

        for (int row = 0; row < 8; row++)
        for (int col = 0; col < 8; col++)
        {
            var button = new Button
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0),
                FlatStyle = FlatStyle.Flat,
                UseVisualStyleBackColor = false,
                Font = new Font("Segoe UI Symbol", 39, FontStyle.Regular),
                Cursor = Cursors.Hand,
                Tag = 0,
                TabStop = false
            };
            button.FlatAppearance.BorderSize = 0;
            button.Click += SquareClicked;
            squares[row, col] = button;
            board.Controls.Add(button, col, row);
        }

        var side = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(18, 29, 46),
            Padding = new Padding(18)
        };
        root.Controls.Add(side, 1, 0);

        var stack = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            BackColor = Color.Transparent,
            Padding = new Padding(0)
        };
        side.Controls.Add(stack);

        stack.Controls.Add(MakeLabel("대국 설정", 19, 230, 16, true, Color.FromArgb(127, 227, 197)));
        engineStatus.Text = "Stockfish 엔진 준비 중…";
        engineStatus.Size = new Size(300, 34);
        engineStatus.ForeColor = Color.FromArgb(170, 190, 211);
        stack.Controls.Add(engineStatus);

        stack.Controls.Add(MakeLabel("난이도", 18, 300, 8, true));
        difficultyCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        difficultyCombo.Items.AddRange(new object[] { "쉬움", "보통", "어려움", "강함" });
        difficultyCombo.SelectedIndex = 1;
        difficultyCombo.Width = 300;
        difficultyCombo.Height = 31;
        difficultyCombo.BackColor = Color.FromArgb(30, 44, 65);
        difficultyCombo.ForeColor = Color.White;
        stack.Controls.Add(difficultyCombo);

        stack.Controls.Add(MakeLabel("내 진영", 18, 300, 8, true));
        sideCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        sideCombo.Items.AddRange(new object[] { "백 (먼저 두기)", "흑 (AI가 먼저 두기)" });
        sideCombo.SelectedIndex = 0;
        sideCombo.Width = 300;
        sideCombo.Height = 31;
        sideCombo.BackColor = Color.FromArgb(30, 44, 65);
        sideCombo.ForeColor = Color.White;
        stack.Controls.Add(sideCombo);

        var buttons = new FlowLayoutPanel
        {
            Width = 310,
            Height = 84,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            Margin = new Padding(0, 13, 0, 8),
            BackColor = Color.Transparent
        };
        newGameButton.Text = "새 게임";
        newGameButton.Click += (_, _) => NewGame();
        ConfigureButton(newGameButton, Color.FromArgb(44, 112, 91), 145, 34);
        buttons.Controls.Add(newGameButton);

        undoButton.Text = "한 수 되돌리기";
        undoButton.Click += (_, _) => UndoTurn();
        ConfigureButton(undoButton, Color.FromArgb(45, 64, 88), 145, 34);
        buttons.Controls.Add(undoButton);

        hintButton.Text = "AI 추천 수";
        hintButton.Click += async (_, _) => await ShowHintAsync();
        ConfigureButton(hintButton, Color.FromArgb(78, 67, 116), 145, 34);
        buttons.Controls.Add(hintButton);

        flipButton.Text = "보드 뒤집기";
        flipButton.Click += (_, _) => { flipped = !flipped; RefreshBoard(); };
        ConfigureButton(flipButton, Color.FromArgb(45, 64, 88), 145, 34);
        buttons.Controls.Add(flipButton);
        stack.Controls.Add(buttons);

        gameStatus.Text = statusMessage;
        gameStatus.Size = new Size(300, 48);
        gameStatus.Font = new Font("Segoe UI", 11, FontStyle.Bold);
        gameStatus.ForeColor = Color.FromArgb(238, 215, 151);
        stack.Controls.Add(gameStatus);

        stack.Controls.Add(MakeLabel("수순", 18, 300, 8, true));
        moveList.Width = 300;
        moveList.Height = 270;
        moveList.BackColor = Color.FromArgb(9, 16, 28);
        moveList.ForeColor = Color.FromArgb(220, 231, 246);
        moveList.BorderStyle = BorderStyle.FixedSingle;
        moveList.Font = new Font("Consolas", 10);
        stack.Controls.Add(moveList);

        var foot = MakeLabel("말을 클릭한 뒤 이동할 칸을 클릭하세요.\n초록색 칸은 합법적인 이동 위치입니다.", 20, 300, 9, false, Color.FromArgb(150, 169, 192));
        foot.Height = 48;
        stack.Controls.Add(foot);

        var engineNote = MakeLabel("AI 엔진: Stockfish 18\n인터넷 연결 없이 PC에서 실행됩니다.", 19, 300, 8, false, Color.FromArgb(132, 153, 177));
        engineNote.Height = 42;
        stack.Controls.Add(engineNote);
    }

    private Label MakeLabel(string text, int top, int width, float size, bool bold, Color? color = null)
    {
        return new Label
        {
            Text = text,
            Width = width,
            Height = Math.Max(24, top + 6),
            Margin = new Padding(0, 9, 0, 3),
            ForeColor = color ?? Color.FromArgb(222, 233, 247),
            Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular),
            TextAlign = ContentAlignment.MiddleLeft
        };
    }

    private static void ConfigureButton(Button button, Color color, int width, int height)
    {
        button.Width = width;
        button.Height = height;
        button.BackColor = color;
        button.ForeColor = Color.White;
        button.FlatStyle = FlatStyle.Flat;
        button.Font = new Font("Segoe UI", 9, FontStyle.Bold);
        button.Cursor = Cursors.Hand;
        button.FlatAppearance.BorderSize = 0;
        button.Margin = new Padding(0, 0, 8, 8);
    }

    private async Task InitializeEngineAsync()
    {
        engineStatus.Text = "Stockfish 엔진 연결 중…";
        try
        {
            await engine.StartAsync();
            engineReady = true;
            engineStatus.Text = "● Stockfish 18 준비 완료";
            engineStatus.ForeColor = Color.FromArgb(127, 227, 197);
            UpdateStatus();

            if (!IsHumanTurn())
                await PerformAiMoveAsync();
        }
        catch (Exception ex)
        {
            engineStatus.Text = "엔진을 시작하지 못했습니다.";
            engineStatus.ForeColor = Color.FromArgb(239, 154, 142);
            statusMessage = ex.Message;
            UpdateStatus();
            MessageBox.Show(this,
                "AI 엔진을 시작하지 못했습니다.\n압축 파일 안의 engine 폴더가 있는지 확인해 주세요.\n\n" + ex.Message,
                "KnightMind Chess", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void NewGame()
    {
        if (isBusy) return;

        humanIsWhite = sideCombo.SelectedIndex == 0;
        flipped = !humanIsWhite;
        game = new ChessPosition();
        playedMoves.Clear();
        lastMove = null;
        hintMove = null;
        selectedSquare = -1;
        selectedMoves.Clear();
        statusMessage = "새 게임을 시작합니다.";
        SetControlsEnabled(true);
        RefreshBoard();
        UpdateMoveList();

        if (engineReady && !IsHumanTurn())
            _ = PerformAiMoveAsync();
        else
            UpdateStatus();
    }

    private void SquareClicked(object? sender, EventArgs e)
    {
        if (isBusy || !engineReady || !IsHumanTurn() || game.IsGameOver(out _))
            return;
        if (sender is not Button button || button.Tag is not int square)
            return;

        char piece = game.PieceAt(square);
        if (selectedSquare < 0)
        {
            SelectSquare(square);
            return;
        }

        if (square == selectedSquare)
        {
            ClearSelection();
            return;
        }

        if (piece != '\0' && char.IsUpper(piece) == humanIsWhite)
        {
            SelectSquare(square);
            return;
        }

        List<ChessMove> options = selectedMoves.Where(m => m.To == square).ToList();
        if (options.Count == 0)
        {
            ClearSelection();
            return;
        }

        ChessMove move = options.Count == 1 ? options[0] : options.First(m => m.Promotion == 'q');
        if (options.Count > 1)
        {
            char? promotion = ChoosePromotion();
            if (promotion is null)
                return;
            move = options.First(m => char.ToLowerInvariant(m.Promotion) == promotion.Value);
        }

        string uci = move.ToUci();
        if (!game.TryMakeUciMove(uci))
        {
            statusMessage = "이동을 처리하지 못했습니다.";
            UpdateStatus();
            return;
        }

        playedMoves.Add(uci);
        lastMove = move;
        hintMove = null;
        ClearSelection();
        RefreshBoard();
        UpdateMoveList();

        if (!game.IsGameOver(out _))
            _ = PerformAiMoveAsync();
        else
            UpdateStatus();
    }

    private void SelectSquare(int square)
    {
        char piece = game.PieceAt(square);
        if (piece == '\0' || char.IsUpper(piece) != humanIsWhite)
        {
            ClearSelection();
            return;
        }

        selectedSquare = square;
        selectedMoves = game.LegalMoves().Where(m => m.From == square).ToList();
        hintMove = null;
        RefreshBoard();
    }

    private void ClearSelection()
    {
        selectedSquare = -1;
        selectedMoves.Clear();
        RefreshBoard();
    }

    private async Task PerformAiMoveAsync()
    {
        if (isBusy || !engineReady || IsHumanTurn() || game.IsGameOver(out _))
            return;

        isBusy = true;
        statusMessage = "AI가 수를 생각하고 있어요…";
        UpdateStatus();
        SetControlsEnabled(false);

        try
        {
            (int elo, int time) = DifficultySettings();
            string uci = await engine.GetBestMoveAsync(game.ToFen(), elo, time);
            if (string.IsNullOrWhiteSpace(uci) || !game.TryMakeUciMove(uci))
                throw new InvalidOperationException("AI가 유효한 수를 반환하지 않았습니다.");

            playedMoves.Add(uci);
            lastMove = ParseUci(uci);
            hintMove = null;
            statusMessage = $"AI 이동: {FormatUci(uci)}";
            UpdateMoveList();
        }
        catch (Exception ex)
        {
            statusMessage = "AI 오류: " + ex.Message;
            MessageBox.Show(this, ex.Message, "AI 엔진 오류", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            isBusy = false;
            SetControlsEnabled(true);
            RefreshBoard();
            UpdateStatus();
        }
    }

    private async Task ShowHintAsync()
    {
        if (isBusy || !engineReady || !IsHumanTurn() || game.IsGameOver(out _))
            return;

        isBusy = true;
        statusMessage = "추천 수를 분석하고 있어요…";
        SetControlsEnabled(false);
        UpdateStatus();

        try
        {
            (int elo, int time) = DifficultySettings();
            string uci = await engine.GetBestMoveAsync(game.ToFen(), elo, Math.Max(400, time));
            if (string.IsNullOrWhiteSpace(uci))
                throw new InvalidOperationException("추천 수를 찾지 못했습니다.");

            hintMove = ParseUci(uci);
            statusMessage = "AI 추천 수: " + FormatUci(uci);
        }
        catch (Exception ex)
        {
            statusMessage = "추천 수 분석 실패: " + ex.Message;
        }
        finally
        {
            isBusy = false;
            SetControlsEnabled(true);
            RefreshBoard();
            UpdateStatus();
        }
    }

    private (int elo, int time) DifficultySettings()
    {
        return difficultyCombo.SelectedIndex switch
        {
            0 => (1400, 250),
            1 => (1700, 500),
            2 => (2200, 900),
            _ => (2800, 1500)
        };
    }

    private void UndoTurn()
    {
        if (isBusy || playedMoves.Count == 0)
            return;

        int desiredCount = IsHumanTurn() ? 2 : 1;
        int count = Math.Min(desiredCount, playedMoves.Count);
        playedMoves.RemoveRange(playedMoves.Count - count, count);
        game = new ChessPosition();
        foreach (string move in playedMoves)
        {
            if (!game.TryMakeUciMove(move))
                throw new InvalidOperationException("수순을 되돌리는 중 저장된 수를 재생하지 못했습니다.");
        }

        lastMove = playedMoves.Count > 0 ? ParseUci(playedMoves[^1]) : null;
        hintMove = null;
        ClearSelection();
        UpdateMoveList();
        statusMessage = "이전 수순으로 되돌렸습니다.";
        RefreshBoard();
        UpdateStatus();
    }

    private void RefreshBoard()
    {
        int checkedKing = game.IsInCheck() ? FindKing(game.WhiteToMove) : -1;
        var legalTargets = selectedMoves.Select(m => m.To).ToHashSet();

        for (int row = 0; row < 8; row++)
        for (int col = 0; col < 8; col++)
        {
            int rank = flipped ? row : 7 - row;
            int file = flipped ? 7 - col : col;
            int square = rank * 8 + file;
            char piece = game.PieceAt(square);
            Button button = squares[row, col];
            button.Tag = square;
            button.Text = piece == '\0'
                ? (legalTargets.Contains(square) ? "•" : "")
                : PieceSymbols[piece];
            button.ForeColor = piece == '\0'
                ? Color.FromArgb(35, 94, 68)
                : char.IsUpper(piece) ? Color.FromArgb(250, 250, 242) : Color.FromArgb(28, 32, 40);

            Color tile = ((file + rank) % 2 == 0) ? LightSquare : DarkSquare;
            if (lastMove is ChessMove last && (square == last.From || square == last.To))
                tile = LastMoveSquare;
            if (legalTargets.Contains(square))
                tile = TargetSquare;
            if (hintMove is ChessMove hint && (square == hint.From || square == hint.To))
                tile = Color.FromArgb(115, 163, 211);
            if (square == checkedKing)
                tile = CheckSquare;
            if (square == selectedSquare)
                tile = SelectedSquare;

            button.BackColor = tile;
            button.FlatAppearance.MouseOverBackColor = ControlPaint.Light(tile, 0.12f);
            button.FlatAppearance.MouseDownBackColor = ControlPaint.Dark(tile, 0.08f);
        }

        boardCaption.Text = flipped ? "흑의 시점" : "백의 시점";
        UpdateStatus();
    }

    private int FindKing(bool white)
    {
        char king = white ? 'K' : 'k';
        for (int i = 0; i < 64; i++)
            if (game.PieceAt(i) == king)
                return i;
        return -1;
    }

    private void UpdateMoveList()
    {
        moveList.BeginUpdate();
        moveList.Items.Clear();
        for (int i = 0; i < playedMoves.Count; i += 2)
        {
            string white = FormatUci(playedMoves[i]);
            string black = i + 1 < playedMoves.Count ? FormatUci(playedMoves[i + 1]) : "…";
            moveList.Items.Add($"{i / 2 + 1,2}.  {white,-15} {black}");
        }
        if (moveList.Items.Count > 0)
            moveList.TopIndex = moveList.Items.Count - 1;
        moveList.EndUpdate();
    }

    private void UpdateStatus()
    {
        if (game.IsGameOver(out string result))
        {
            gameStatus.Text = result;
            gameStatus.ForeColor = Color.FromArgb(244, 210, 143);
            return;
        }

        gameStatus.Text = isBusy ? statusMessage : game.TurnStatus();
        gameStatus.ForeColor = isBusy ? Color.FromArgb(244, 210, 143) : Color.FromArgb(221, 235, 249);
    }

    private void SetControlsEnabled(bool enabled)
    {
        newGameButton.Enabled = enabled;
        undoButton.Enabled = enabled && playedMoves.Count > 0;
        hintButton.Enabled = enabled && engineReady;
        flipButton.Enabled = enabled;
        difficultyCombo.Enabled = enabled;
        sideCombo.Enabled = enabled;
    }

    private bool IsHumanTurn() => game.WhiteToMove == humanIsWhite;

    private char? ChoosePromotion()
    {
        using var dialog = new Form
        {
            Text = "폰 승격",
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            ClientSize = new Size(330, 110),
            MaximizeBox = false,
            MinimizeBox = false,
            BackColor = Color.FromArgb(18, 29, 46),
            ForeColor = Color.White
        };

        var label = new Label
        {
            Text = "승격할 기물을 선택하세요.",
            Location = new Point(12, 8),
            Size = new Size(300, 25),
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = Color.White
        };
        dialog.Controls.Add(label);

        char? choice = null;
        string[] names = { "퀸", "룩", "비숍", "나이트" };
        char[] pieces = { 'q', 'r', 'b', 'n' };
        for (int i = 0; i < names.Length; i++)
        {
            int index = i;
            var button = new Button
            {
                Text = names[i],
                Location = new Point(12 + i * 78, 47),
                Size = new Size(70, 42),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(45, 66, 91),
                ForeColor = Color.White
            };
            button.Click += (_, _) => { choice = pieces[index]; dialog.DialogResult = DialogResult.OK; };
            dialog.Controls.Add(button);
        }

        return dialog.ShowDialog(this) == DialogResult.OK ? choice : null;
    }

    private static ChessMove ParseUci(string uci)
    {
        int from = ParseSquare(uci[..2]);
        int to = ParseSquare(uci.Substring(2, 2));
        char promotion = uci.Length >= 5 ? uci[4] : '\0';
        return new ChessMove(from, to, promotion);
    }

    private static int ParseSquare(string square)
    {
        int file = square[0] - 'a';
        int rank = square[1] - '1';
        return rank * 8 + file;
    }

    private static string FormatUci(string uci)
    {
        if (uci.Length < 4) return uci;
        string text = $"{uci[..2]} → {uci.Substring(2, 2)}";
        if (uci.Length > 4) text += $"={char.ToUpperInvariant(uci[4])}";
        return text;
    }
}
