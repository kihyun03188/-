namespace KnightMind;

public readonly record struct ChessMove(int From, int To, char Promotion = '\0')
{
    public string ToUci()
    {
        string move = SquareName(From) + SquareName(To);
        return Promotion == '\0' ? move : move + char.ToLowerInvariant(Promotion);
    }

    public static string SquareName(int square)
        => $"{(char)('a' + square % 8)}{1 + square / 8}";
}

public sealed class ChessPosition
{
    private readonly char[] board = new char[64];
    private bool whiteToMove = true;
    private bool whiteKingSide = true;
    private bool whiteQueenSide = true;
    private bool blackKingSide = true;
    private bool blackQueenSide = true;
    private int enPassantSquare = -1;
    private int halfmoveClock;
    private int fullmoveNumber = 1;
    private readonly List<string> repetitionKeys = new();

    public bool WhiteToMove => whiteToMove;
    public int HalfmoveClock => halfmoveClock;
    public int FullmoveNumber => fullmoveNumber;
    public int MoveCount => fullmoveNumber * 2 - (whiteToMove ? 2 : 1);

    public ChessPosition()
    {
        const string back = "RNBQKBNR";
        for (int file = 0; file < 8; file++)
        {
            board[file] = back[file];
            board[8 + file] = 'P';
            board[48 + file] = 'p';
            board[56 + file] = char.ToLowerInvariant(back[file]);
        }
        repetitionKeys.Add(PositionKey());
    }

    private ChessPosition(ChessPosition source)
    {
        Array.Copy(source.board, board, 64);
        whiteToMove = source.whiteToMove;
        whiteKingSide = source.whiteKingSide;
        whiteQueenSide = source.whiteQueenSide;
        blackKingSide = source.blackKingSide;
        blackQueenSide = source.blackQueenSide;
        enPassantSquare = source.enPassantSquare;
        halfmoveClock = source.halfmoveClock;
        fullmoveNumber = source.fullmoveNumber;
    }

    public char PieceAt(int square) => square is >= 0 and < 64 ? board[square] : '\0';

    public IReadOnlyList<ChessMove> LegalMoves()
    {
        var legal = new List<ChessMove>(48);
        bool side = whiteToMove;

        for (int from = 0; from < 64; from++)
        {
            char piece = board[from];
            if (piece == '\0' || IsWhite(piece) != side)
                continue;

            foreach (ChessMove move in PseudoMovesFrom(from))
            {
                var copy = new ChessPosition(this);
                copy.ApplyUnchecked(move);
                if (!copy.IsKingInCheck(side))
                    legal.Add(move);
            }
        }

        return legal;
    }

    public bool TryMakeUciMove(string? uci)
    {
        if (string.IsNullOrWhiteSpace(uci) || uci.Length < 4)
            return false;

        string normalized = uci.Trim().ToLowerInvariant();
        ChessMove? requested = LegalMoves().FirstOrDefault(m =>
            string.Equals(m.ToUci(), normalized, StringComparison.OrdinalIgnoreCase));

        if (requested is null)
            return false;

        ApplyUnchecked(requested.Value);
        repetitionKeys.Add(PositionKey());
        return true;
    }

    public bool IsInCheck() => IsKingInCheck(whiteToMove);

    public bool IsGameOver(out string result)
    {
        IReadOnlyList<ChessMove> legal = LegalMoves();
        if (legal.Count == 0)
        {
            if (IsKingInCheck(whiteToMove))
                result = whiteToMove ? "체크메이트 · 흑 승리" : "체크메이트 · 백 승리";
            else
                result = "무승부 · 스테일메이트";
            return true;
        }

        if (halfmoveClock >= 100)
        {
            result = "무승부 · 50수 규칙";
            return true;
        }

        if (repetitionKeys.Count(key => key == PositionKey()) >= 3)
        {
            result = "무승부 · 3회 반복";
            return true;
        }

        if (IsInsufficientMaterial())
        {
            result = "무승부 · 기물 부족";
            return true;
        }

        result = "";
        return false;
    }

    public string TurnStatus()
    {
        if (IsGameOver(out string result))
            return result;

        return $"{(whiteToMove ? "백" : "흑")} 차례" + (IsInCheck() ? " · 체크!" : "");
    }

    public string ToFen()
    {
        var placement = new System.Text.StringBuilder();
        for (int rank = 7; rank >= 0; rank--)
        {
            int empty = 0;
            for (int file = 0; file < 8; file++)
            {
                char piece = board[rank * 8 + file];
                if (piece == '\0')
                {
                    empty++;
                }
                else
                {
                    if (empty > 0)
                    {
                        placement.Append(empty);
                        empty = 0;
                    }
                    placement.Append(piece);
                }
            }

            if (empty > 0)
                placement.Append(empty);
            if (rank > 0)
                placement.Append('/');
        }

        string castle = "";
        if (whiteKingSide) castle += "K";
        if (whiteQueenSide) castle += "Q";
        if (blackKingSide) castle += "k";
        if (blackQueenSide) castle += "q";
        if (castle.Length == 0) castle = "-";

        string ep = enPassantSquare < 0 ? "-" : ChessMove.SquareName(enPassantSquare);
        return $"{placement} {(whiteToMove ? "w" : "b")} {castle} {ep} {halfmoveClock} {fullmoveNumber}";
    }

    private IEnumerable<ChessMove> PseudoMovesFrom(int from)
    {
        char piece = board[from];
        bool white = IsWhite(piece);
        int file = from % 8;
        int rank = from / 8;

        switch (char.ToLowerInvariant(piece))
        {
            case 'p':
            {
                int direction = white ? 1 : -1;
                int startRank = white ? 1 : 6;
                int promotionRank = white ? 7 : 0;
                int nextRank = rank + direction;

                if (OnBoard(file, nextRank))
                {
                    int forward = nextRank * 8 + file;
                    if (board[forward] == '\0')
                    {
                        AddPawnMove(from, forward, promotionRank, white, outMoves: null);
                        foreach (ChessMove move in PawnMoves(from, forward, promotionRank, white))
                            yield return move;

                        int twoRank = rank + direction * 2;
                        if (rank == startRank && board[twoRank * 8 + file] == '\0')
                            yield return new ChessMove(from, twoRank * 8 + file);
                    }

                    for (int df = -1; df <= 1; df += 2)
                    {
                        int targetFile = file + df;
                        if (!OnBoard(targetFile, nextRank))
                            continue;

                        int target = nextRank * 8 + targetFile;
                        if (board[target] != '\0' && IsWhite(board[target]) != white)
                        {
                            foreach (ChessMove move in PawnMoves(from, target, promotionRank, white))
                                yield return move;
                        }
                        else if (target == enPassantSquare)
                        {
                            yield return new ChessMove(from, target);
                        }
                    }
                }
                break;
            }

            case 'n':
            {
                int[,] offsets = { { 1, 2 }, { 2, 1 }, { 2, -1 }, { 1, -2 }, { -1, -2 }, { -2, -1 }, { -2, 1 }, { -1, 2 } };
                for (int i = 0; i < offsets.GetLength(0); i++)
                {
                    int f = file + offsets[i, 0];
                    int r = rank + offsets[i, 1];
                    if (!OnBoard(f, r)) continue;
                    int to = r * 8 + f;
                    if (board[to] == '\0' || IsWhite(board[to]) != white)
                        yield return new ChessMove(from, to);
                }
                break;
            }

            case 'b':
                foreach (ChessMove move in RayMoves(from, white, new[] { (1, 1), (1, -1), (-1, 1), (-1, -1) }))
                    yield return move;
                break;

            case 'r':
                foreach (ChessMove move in RayMoves(from, white, new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }))
                    yield return move;
                break;

            case 'q':
                foreach (ChessMove move in RayMoves(from, white, new[] { (1, 1), (1, -1), (-1, 1), (-1, -1), (1, 0), (-1, 0), (0, 1), (0, -1) }))
                    yield return move;
                break;

            case 'k':
            {
                for (int df = -1; df <= 1; df++)
                for (int dr = -1; dr <= 1; dr++)
                {
                    if (df == 0 && dr == 0) continue;
                    int f = file + df;
                    int r = rank + dr;
                    if (!OnBoard(f, r)) continue;
                    int to = r * 8 + f;
                    if (board[to] == '\0' || IsWhite(board[to]) != white)
                        yield return new ChessMove(from, to);
                }

                if (white && from == 4 && !IsSquareAttacked(4, false))
                {
                    if (whiteKingSide && board[5] == '\0' && board[6] == '\0' &&
                        board[7] == 'R' && !IsSquareAttacked(5, false) && !IsSquareAttacked(6, false))
                        yield return new ChessMove(4, 6);

                    if (whiteQueenSide && board[1] == '\0' && board[2] == '\0' && board[3] == '\0' &&
                        board[0] == 'R' && !IsSquareAttacked(3, false) && !IsSquareAttacked(2, false))
                        yield return new ChessMove(4, 2);
                }
                else if (!white && from == 60 && !IsSquareAttacked(60, true))
                {
                    if (blackKingSide && board[61] == '\0' && board[62] == '\0' &&
                        board[63] == 'r' && !IsSquareAttacked(61, true) && !IsSquareAttacked(62, true))
                        yield return new ChessMove(60, 62);

                    if (blackQueenSide && board[57] == '\0' && board[58] == '\0' && board[59] == '\0' &&
                        board[56] == 'r' && !IsSquareAttacked(59, true) && !IsSquareAttacked(58, true))
                        yield return new ChessMove(60, 58);
                }
                break;
            }
        }
    }

    private static void AddPawnMove(int from, int to, int promotionRank, bool white, List<ChessMove>? outMoves)
    {
        // Kept for readability; move emission is performed by PawnMoves below.
    }

    private static IEnumerable<ChessMove> PawnMoves(int from, int to, int promotionRank, bool white)
    {
        if (to / 8 != promotionRank)
        {
            yield return new ChessMove(from, to);
            yield break;
        }

        foreach (char promotion in new[] { 'q', 'r', 'b', 'n' })
            yield return new ChessMove(from, to, promotion);
    }

    private IEnumerable<ChessMove> RayMoves(int from, bool white, (int df, int dr)[] directions)
    {
        int file = from % 8;
        int rank = from / 8;
        foreach ((int df, int dr) in directions)
        {
            int f = file + df;
            int r = rank + dr;
            while (OnBoard(f, r))
            {
                int to = r * 8 + f;
                if (board[to] == '\0')
                {
                    yield return new ChessMove(from, to);
                }
                else
                {
                    if (IsWhite(board[to]) != white)
                        yield return new ChessMove(from, to);
                    break;
                }
                f += df;
                r += dr;
            }
        }
    }

    private void ApplyUnchecked(ChessMove move)
    {
        char moving = board[move.From];
        char captured = board[move.To];
        bool white = IsWhite(moving);
        int fromFile = move.From % 8;
        int toFile = move.To % 8;

        if (char.ToLowerInvariant(moving) == 'p' && move.To == enPassantSquare && captured == '\0' && fromFile != toFile)
        {
            int capturedSquare = move.To + (white ? -8 : 8);
            captured = board[capturedSquare];
            board[capturedSquare] = '\0';
        }

        if (char.ToLowerInvariant(moving) == 'k' && Math.Abs(move.To - move.From) == 2)
        {
            if (move.To > move.From)
            {
                board[move.From + 1] = board[move.From + 3];
                board[move.From + 3] = '\0';
            }
            else
            {
                board[move.From - 1] = board[move.From - 4];
                board[move.From - 4] = '\0';
            }
        }

        board[move.To] = move.Promotion == '\0'
            ? moving
            : (white ? char.ToUpperInvariant(move.Promotion) : char.ToLowerInvariant(move.Promotion));
        board[move.From] = '\0';

        UpdateCastlingRights(moving, move.From, move.To, captured);

        enPassantSquare = -1;
        if (char.ToLowerInvariant(moving) == 'p' && Math.Abs(move.To - move.From) == 16)
            enPassantSquare = (move.From + move.To) / 2;

        halfmoveClock = char.ToLowerInvariant(moving) == 'p' || captured != '\0' ? 0 : halfmoveClock + 1;
        if (!whiteToMove)
            fullmoveNumber++;
        whiteToMove = !whiteToMove;
    }

    private void UpdateCastlingRights(char moving, int from, int to, char captured)
    {
        if (moving == 'K') { whiteKingSide = false; whiteQueenSide = false; }
        if (moving == 'k') { blackKingSide = false; blackQueenSide = false; }

        if (moving == 'R' && from == 0) whiteQueenSide = false;
        if (moving == 'R' && from == 7) whiteKingSide = false;
        if (moving == 'r' && from == 56) blackQueenSide = false;
        if (moving == 'r' && from == 63) blackKingSide = false;

        if (captured == 'R' && to == 0) whiteQueenSide = false;
        if (captured == 'R' && to == 7) whiteKingSide = false;
        if (captured == 'r' && to == 56) blackQueenSide = false;
        if (captured == 'r' && to == 63) blackKingSide = false;
    }

    private bool IsKingInCheck(bool white)
    {
        char king = white ? 'K' : 'k';
        int square = Array.IndexOf(board, king);
        return square >= 0 && IsSquareAttacked(square, !white);
    }

    private bool IsSquareAttacked(int square, bool byWhite)
    {
        int file = square % 8;
        int rank = square / 8;

        int pawnRank = rank + (byWhite ? -1 : 1);
        char pawn = byWhite ? 'P' : 'p';
        if (OnBoard(file - 1, pawnRank) && board[pawnRank * 8 + file - 1] == pawn) return true;
        if (OnBoard(file + 1, pawnRank) && board[pawnRank * 8 + file + 1] == pawn) return true;

        int[,] knightOffsets = { { 1, 2 }, { 2, 1 }, { 2, -1 }, { 1, -2 }, { -1, -2 }, { -2, -1 }, { -2, 1 }, { -1, 2 } };
        char knight = byWhite ? 'N' : 'n';
        for (int i = 0; i < knightOffsets.GetLength(0); i++)
        {
            int f = file + knightOffsets[i, 0];
            int r = rank + knightOffsets[i, 1];
            if (OnBoard(f, r) && board[r * 8 + f] == knight) return true;
        }

        char king = byWhite ? 'K' : 'k';
        for (int df = -1; df <= 1; df++)
        for (int dr = -1; dr <= 1; dr++)
        {
            if (df == 0 && dr == 0) continue;
            int f = file + df;
            int r = rank + dr;
            if (OnBoard(f, r) && board[r * 8 + f] == king) return true;
        }

        if (RayAttacked(file, rank, byWhite, new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }, "rq")) return true;
        if (RayAttacked(file, rank, byWhite, new[] { (1, 1), (1, -1), (-1, 1), (-1, -1) }, "bq")) return true;
        return false;
    }

    private bool RayAttacked(int file, int rank, bool byWhite, (int df, int dr)[] directions, string validPieces)
    {
        foreach ((int df, int dr) in directions)
        {
            int f = file + df;
            int r = rank + dr;
            while (OnBoard(f, r))
            {
                char piece = board[r * 8 + f];
                if (piece != '\0')
                {
                    if (IsWhite(piece) == byWhite && validPieces.Contains(char.ToLowerInvariant(piece)))
                        return true;
                    break;
                }
                f += df;
                r += dr;
            }
        }
        return false;
    }

    private bool IsInsufficientMaterial()
    {
        var nonKings = board.Where(p => p != '\0' && char.ToLowerInvariant(p) != 'k').ToArray();
        if (nonKings.Any(p => "pqr".Contains(char.ToLowerInvariant(p))))
            return false;
        if (nonKings.Length <= 1)
            return true;

        if (nonKings.All(p => char.ToLowerInvariant(p) == 'b'))
        {
            var bishopSquares = board.Select((piece, index) => (piece, index))
                .Where(x => char.ToLowerInvariant(x.piece) == 'b')
                .Select(x => (x.index % 8 + x.index / 8) % 2)
                .Distinct()
                .Count();
            return bishopSquares <= 1;
        }

        return false;
    }

    private string PositionKey()
    {
        string fen = ToFen();
        string[] parts = fen.Split(' ');
        return string.Join(' ', parts.Take(4));
    }

    private static bool IsWhite(char piece) => char.IsUpper(piece);
    private static bool OnBoard(int file, int rank) => file is >= 0 and < 8 && rank is >= 0 and < 8;
}
