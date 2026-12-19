using Chess.Exceptions;
using Chess.Models;
using Chess.Services;

namespace Chess.Engine;

using System.Text;

public static class Fen
{
    public const string StandardPosition =
        "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";

    // Emitted in the placement field of a masked FEN for a square the viewer
    // may not see. Never used by the canonical board representation.
    public const char HiddenSquare = '?';

    public static GameState Parse(string fen, PieceCatalog? pieces = null)
    {
        var state = new GameState(pieces);
        ReadInto(state, fen);
        return state;
    }
    
    /// <summary>
    /// Parses every field of a FEN into an existing state. The placement field 
    /// resolves through the state's own catalog, so a starting-position literal
    /// is read against the variant's pieces and fails loudly on a symbol the
    /// variant does not define.
    /// </summary>
    /// <param name="state"></param>
    /// <param name="fen"></param>
    /// <exception cref="FormatException">
    /// Thrown on invalid Fen formatting.
    /// </exception>
    public static void ReadInto(GameState state, string fen)
    {
        var parts = fen.Split(' ');
        if (parts.Length != 6)
        {
            throw new FenFormatException($"Invalid FEN: {fen}");
        }

        ParsePlacement(parts[0], state);
        
        state.SideToMove = Color.Parse(parts[1]);

        ParseCastling(parts[2], state);

        state.EnPassantSquare = parts[3] == "-" ? -1 : Squares.FromName(parts[3]);

        state.HalfMoveClock = int.Parse(parts[4]);

        state.FullMoveNumber = int.Parse(parts[5]);
    }

    public static char SymbolOf(Piece piece)
    {
        if (piece.IsEmpty)
        {
            return '?';
        }
        var symbol = piece.Def!.FenSymbol;
        return piece.Color.IsWhite()
            ? char.ToUpperInvariant(symbol)
            : symbol;
    }

    // TODO doc block this.
    // symbolOverride replaces the character emitted for a square; returning
    // '\0' keeps the real symbol. A masked square is written as HiddenSquare,
    // one token per square, so hidden and visible squares can be interleaved
    // without breaking the digit runs the placement field relies on.
    // castlingOverride and enPassantOverride replace the fields that would
    // otherwise name squares a hidden-information viewer may not see.
    public static string Generate(
        GameState state,
        Func<int, char>? symbolOverride = null,
        string? castlingOverride = null,
        string? enPassantOverride = null)
    {
        var builder = new StringBuilder();
        for (var rank = 7; rank >= 0; rank--)
        {
            var empty = 0;
            for (var file = 0; file < 8; file++)
            {
                var square = Squares.Make(file, rank);
                var piece = state.Board[square];
                var symbol = symbolOverride?.Invoke(square) ?? '\0';
                if (symbol == HiddenSquare)
                {
                    if (empty > 0)
                    {
                        builder.Append(empty);
                        empty = 0;
                    }

                    builder.Append(HiddenSquare);
                    continue;
                }

                if (piece.IsEmpty)
                {
                    empty++;
                    continue;
                }

                if (empty > 0)
                {
                    builder.Append(empty);
                    empty = 0;
                }

                builder.Append(symbol == '\0' ? SymbolOf(piece) : symbol);
            }

            if (empty > 0)
                builder.Append(empty);
            if (rank > 0)
                builder.Append('/');
        }

        builder.Append(state.SideToMove.IsWhite() ? " w " : " b ");
        builder.Append(castlingOverride ?? GenerateCastling(state));
        builder.Append(' ');
        builder.Append(enPassantOverride ??
                       (state.EnPassantSquare < 0 ? "-" : Squares.Name(state.EnPassantSquare)));
        builder.Append(' ');
        builder.Append(state.HalfMoveClock);
        builder.Append(' ');
        builder.Append(state.FullMoveNumber);
        return builder.ToString();
    }

    // TODO Docblock this.
    // During the setup phase each player sees their own half exactly as they arranged it,
    // while the opponent's half is faked with the variant's untouched setup position so
    // nothing about the hidden placement leaks; spectators see the faked position for both
    // halves. Once setup finishes the real position is served to everyone.
    public static string GenerateHiddenSetupFen(GameStoreDto game, Color? viewer)
    {
        var actual = game.Engine.State;
        var standard = new GameState(game.Variant.Pieces);
        game.Variant.Setup.Apply(standard, Random.Shared);
        if (viewer is not { } color)
        {
            return Generate(standard);
        }
        for (var square = 0; square < Squares.Count; square++)
        {
            if (game.Variant.SetupRules.RevealsSquare(color, square))
            {
                standard.Board.SetPiece(square, actual.Board[square]);
            }
        }

        return Generate(standard);
    }
    
    private static void ParsePlacement(string field, GameState state)
    {
        var rows = field.Split('/');
        // TODO For variable board sizes this will need to pull the board size from somewhere rather than being static.
        if (rows.Length != 8)
            throw new FenBoardFormatException($"Invalid FEN placement: {field}");

        var rank = rows.Length - 1;
        foreach (var row in rows)
        {
            var file = 0;
            foreach (var symbol in row)
            {
                
                if (TryParseChar(symbol, out var digit))
                {
                    file += digit;
                    continue;
                }

                var def = state.Pieces.FindBySymbol(symbol);
                if (def is null)
                {
                    throw new FenFormatException($"Invalid piece symbol: {symbol}");
                }

                // TODO For variable board sizes this will need to pull the board size from somewhere rather than being static.
                if (file > 7)
                {
                    throw new FenFormatException($"Invalid FEN row '{row}': too many squares");
                }
                
                var color = Color.ParseFenColor(symbol);
                state.Board.SetPiece(Squares.Make(file, rank), new Piece(color, def));
                file++;
            }

            // TODO For variable board sizes this will need to pull the board size from somewhere rather than being static.
            if (file != 8)
                throw new FormatException($"Invalid FEN row '{row}': expected 8 files, got {file}");
            rank--;
        }
    }

    // TODO turn this into a doc comment. Can wait until we get more solid work on castling rules.
    // Reads both conventional rights (KQkq) and Chess960 file symbols (e.g. "HAha"), where
    // each letter names a rook's file. A rook is king-side or queen-side purely by whether
    // its file sits at or beyond the king's file, and the geometry is rebuilt from the
    // actual king and rook squares so castling works from any starting configuration.
    private static void ParseCastling(string field, GameState state)
    {
        var whiteKing = state.Board.KingSquare(Color.White);
        var blackKing = state.Board.KingSquare(Color.Black);

        var whiteKingRook = 7;
        var whiteQueenRook = 0;
        var blackKingRook = 7;
        var blackQueenRook = 0;
        var rights = CastlingRights.None;

        foreach (var symbol in field)
            switch (symbol)
            {
                case 'K':
                    rights |= CastlingRights.WhiteKingSide;
                    break;
                case 'Q':
                    rights |= CastlingRights.WhiteQueenSide;
                    break;
                case 'k':
                    rights |= CastlingRights.BlackKingSide;
                    break;
                case 'q':
                    rights |= CastlingRights.BlackQueenSide;
                    break;
                case '-':
                    break;
                default:
                {
                    var file = char.ToUpperInvariant(symbol) - 'A';
                    var color = Color.ParseFenColor(symbol);
                    var kingStart = color.IsWhite() ? whiteKing : blackKing;
                    // TODO Look further into the rules on castling with ambiguous rook locations like Chess960 because
                    //  as this is now it bases the castling availability on whether or not the rooks are to the left or 
                    //  right of the king for queenside and kingside castling respectively whereas I think in Chess960 it
                    //  actually bases it on a standard chess layout so if the rooks are on the left half of the board or
                    //  right half of the board. 
                    // TODO should also decide if castling parsing should live in here or should be abstracted out into 
                    //  the variant registration to allow for more variations of castling. Possibly with a builder or
                    //  something to make castling variations easier.
                    var kingSide = kingStart >= 0 && file >= Squares.File(kingStart);
                    if (color.IsWhite())
                    {
                        if (kingSide)
                        {
                            rights |= CastlingRights.WhiteKingSide;
                            whiteKingRook = file;
                        }
                        else
                        {
                            rights |= CastlingRights.WhiteQueenSide;
                            whiteQueenRook = file;
                        }
                    }
                    else
                    {
                        if (kingSide)
                        {
                            rights |= CastlingRights.BlackKingSide;
                            blackKingRook = file;
                        }
                        else
                        {
                            rights |= CastlingRights.BlackQueenSide;
                            blackQueenRook = file;
                        }
                    }

                    break;
                }
            }

        // TODO For variable board sizes this will need to pull the board size from somewhere rather than being static.
        state.CastlingGeometry = new CastlingGeometry(
            whiteKing >= 0 ? whiteKing : 4,
            blackKing >= 0 ? blackKing : 60,
            Squares.Make(whiteKingRook, 0),
            Squares.Make(whiteQueenRook, 0),
            Squares.Make(blackKingRook, 7),
            Squares.Make(blackQueenRook, 7));
        state.Castling = rights;
    }

    private static string GenerateCastling(GameState state)
    {
        var rights = state.Castling;
        if (rights == CastlingRights.None)
            return "-";

        var builder = new StringBuilder();
        if (rights.HasFlag(CastlingRights.WhiteKingSide)) builder.Append('K');
        if (rights.HasFlag(CastlingRights.WhiteQueenSide)) builder.Append('Q');
        if (rights.HasFlag(CastlingRights.BlackKingSide)) builder.Append('k');
        if (rights.HasFlag(CastlingRights.BlackQueenSide)) builder.Append('q');
        return builder.ToString();
    }

    private static bool TryParseChar(char input, out int output)
    {
        if (char.IsDigit(input))
        {
            output = input - '0';
            return true;
        }

        output = 0;
        return false;
    }
}