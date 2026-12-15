import { useCallback, useEffect, useRef, useState } from "react";
import type { HubConnection } from "@microsoft/signalr";
import { getGame } from "../api";
import { applyMoveForDisplay } from "../boardLogic";
import { parseFen } from "../fen";
import { createConnection } from "../signalr";
import type { Cell, Color, GameDto, MoveDto } from "../types";
import Board from "../components/Board";
import GamePanel from "../components/GamePanel";
import PromotionDialog from "../components/PromotionDialog";
import type { ReturnablePiece } from "../components/PieceTray";

const PLACEMENT_FLAGS = 32;

interface GamePageProps {
  gameId: string;
  onLeave: () => void;
}

export default function GamePage({ gameId, onLeave }: GamePageProps) {
  const [game, setGame] = useState<GameDto | null>(null);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [connectionLost, setConnectionLost] = useState(false);
  const [pending, setPending] = useState<MoveDto | null>(null);
  const [promotion, setPromotion] = useState<{
    from: number;
    to: number;
    options: string[];
    color: Color;
  } | null>(null);
  const [flipped, setFlipped] = useState(false);
  const [linkCopied, setLinkCopied] = useState(false);
  const [notice, setNotice] = useState<string | null>(null);
  const [selected, setSelected] = useState<number | null>(null);
  const [traySelected, setTraySelected] = useState<string | null>(null);
  const traySelectedRef = useRef<string | null>(null);
  const connectionRef = useRef<HubConnection | null>(null);
  const busyRef = useRef(false);

  useEffect(() => {
    let cancelled = false;
    let connection: HubConnection | null = null;

    const handlers = {
      onUpdated: (dto: GameDto) => {
        if (cancelled) return;
        busyRef.current = false;
        setPending(null);
        const held = traySelectedRef.current;
        if (held && (dto.tray === null || !dto.tray.includes(held))) {
          traySelectedRef.current = null;
          setTraySelected(null);
        }
        if (dto.status !== "setup") {
          traySelectedRef.current = null;
          setTraySelected(null);
          setSelected(null);
        }
        setGame(dto);
      },
      onOpponentJoined: (dto: GameDto) => {
        if (cancelled) return;
        setGame(dto);
        setNotice("Opponent joined.");
      },
      onOpponentLeft: () => {
        if (cancelled) return;
        setNotice("Opponent left.");
      },
      onDrawOffered: (by: string) => {
        if (cancelled) return;
        setNotice(`${capitalize(by)} offers a draw.`);
      },
      onEnded: () => {
        if (cancelled) return;
      },
      onError: (message: string) => {
        if (cancelled) return;
        busyRef.current = false;
        setPending(null);
        setNotice(message);
      },
      onClosed: () => {
        if (cancelled) return;
        setConnectionLost(true);
      },
    };

    (async () => {
      try {
        const initial = await getGame(gameId);
        if (cancelled) return;
        setGame(initial);
      } catch (error) {
        if (!cancelled) {
          setLoadError(
            error instanceof Error ? error.message : "Game not found."
          );
        }
        return;
      }

      connection = createConnection(handlers);
      connectionRef.current = connection;
      try {
        await connection.start();
        const joined = await connection.invoke<GameDto | null>(
          "JoinGame",
          gameId
        );
        if (cancelled) return;
        if (joined) setGame(joined);
      } catch {
        if (!cancelled) setConnectionLost(true);
      }
    })();

    return () => {
      cancelled = true;
      connection?.stop();
      connectionRef.current = null;
    };
  }, [gameId]);

  useEffect(() => {
    if (!notice) return;
    const timer = setTimeout(() => setNotice(null), 4000);
    return () => clearTimeout(timer);
  }, [notice]);

  const sendMove = useCallback((from: number, to: number, promotionPiece?: string) => {
    const connection = connectionRef.current;
    if (!game || busyRef.current) return;
    busyRef.current = true;
    const legal = game.legalMoves.find(
      (move) =>
        move.from === from &&
        move.to === to &&
        (promotionPiece === undefined || move.promotion === promotionPiece)
    );
    const move: MoveDto = {
      from,
      to,
      promotion: promotionPiece ?? null,
      flags: legal?.flags ?? 0,
    };
    setPending(move);
    connection
      ?.invoke("MakeMove", from, to, promotionPiece ?? null)
      .catch(() => {
        busyRef.current = false;
        setPending(null);
        setNotice("Move could not be sent.");
      });
  }, [game]);

  const handleMove = useCallback(
    (from: number, to: number) => {
      if (!game) return;
      const matching = game.legalMoves.filter(
        (move) => move.from === from && move.to === to && move.promotion
      );
      if (matching.length > 0) {
        const options = [
          ...new Set(matching.map((move) => move.promotion as string)),
        ];
        setPromotion({
          from,
          to,
          options,
          color: game.turn as Color,
        });
        return;
      }
      sendMove(from, to);
    },
    [game, sendMove]
  );

  const handlePromotionPick = (piece: string) => {
    if (!promotion) return;
    sendMove(promotion.from, promotion.to, piece);
    setPromotion(null);
  };

  const selectTray = useCallback((symbol: string | null) => {
    traySelectedRef.current = symbol;
    setTraySelected(symbol);
    setSelected(null);
  }, []);

  const placeTrayPiece = useCallback(
    (square: number) => {
      const connection = connectionRef.current;
      const symbol = traySelectedRef.current;
      if (!game || !symbol || busyRef.current) return;
      busyRef.current = true;
      setPending({ from: -1, to: square, promotion: symbol, flags: PLACEMENT_FLAGS });
      connection
        ?.invoke("PlacePiece", square, symbol)
        .catch(() => {
          busyRef.current = false;
          setPending(null);
          setNotice("Piece could not be placed.");
        });
    },
    [game]
  );

  const returnToTray = useCallback(() => {
    const connection = connectionRef.current;
    const square = selected;
    if (!game || square === null || busyRef.current) return;
    busyRef.current = true;
    setPending({ from: square, to: -1, promotion: null, flags: PLACEMENT_FLAGS });
    setSelected(null);
    connection
      ?.invoke("RemovePiece", square)
      .catch(() => {
        busyRef.current = false;
        setPending(null);
        setNotice("Piece could not be returned.");
      });
  }, [game, selected]);

  const offerDraw = () => connectionRef.current?.invoke("OfferDraw").catch(() => {});
  const respondDraw = (accept: boolean) =>
    connectionRef.current?.invoke("RespondDraw", accept).catch(() => {});
  const resign = () => connectionRef.current?.invoke("Resign").catch(() => {});
  const finishSetup = () =>
    connectionRef.current
      ?.invoke("FinishSetup")
      .then(() => setNotice("Setup finished."))
      .catch(() => setNotice("Could not finish setup."));

  const copyLink = async () => {
    try {
      await navigator.clipboard.writeText(`${window.location.origin}/g/${gameId}`);
      setLinkCopied(true);
      setTimeout(() => setLinkCopied(false), 2000);
    } catch {
      setNotice("Could not copy the link.");
    }
  };

  if (loadError) {
    return (
      <div className="centered">
        <div className="error-banner">{loadError}</div>
        <button className="btn btn-primary" onClick={onLeave}>
          Back to lobby
        </button>
      </div>
    );
  }

  if (!game) {
    return <div className="centered loading">Loading game…</div>;
  }

  const parsed = parseFen(game.fen);
  const setupPhase = game.status === "setup";
  const displayBoard = pending
    ? applyMoveForDisplay(
        parsed.board,
        pending,
        game.enPassant,
        setupPhase ? (game.you ?? game.turn) : game.turn
      )
    : parsed.board;

  const lastMove =
    pending ?? (game.history.length > 0 ? game.history[game.history.length - 1] : null);

  const yourColor = (game.you ?? "white") as Color;
  const orientation: Color = flipped
    ? yourColor === "white"
      ? "black"
      : "white"
    : yourColor;

  const interactive =
    (setupPhase || (game.status === "active" && game.turn === game.you)) &&
    pending === null &&
    promotion === null &&
    !connectionLost;

  const setupOwnColor = setupOwnColorFor(game);
  const placeTargets =
    setupOwnColor && traySelected ? emptyOwnSquares(displayBoard, setupOwnColor) : null;
  const placement = placeTargets
    ? {
        targets: placeTargets,
        onPlace: placeTrayPiece,
        onCancel: () => selectTray(null),
      }
    : null;

  const selectedCell = setupOwnColor && selected !== null ? displayBoard[selected] : null;
  const returnable: ReturnablePiece | null =
    selected !== null &&
    selectedCell &&
    selectedCell !== "fog" &&
    selectedCell.color === setupOwnColor
      ? { square: selected, piece: selectedCell }
      : null;

  return (
    <div className="game">
      <div className="game-layout">
        <div className="game-topbar-wrap">
          <div className="game-topbar">
            <button className="btn btn-ghost" onClick={onLeave}>
              ← Lobby
            </button>
          </div>
        </div>
        <div className="board-wrap">
          {(connectionLost || notice) && (
              <div className="board-banners" aria-live="polite">
                {connectionLost && (
                    <div className="board-banner board-banner-error" role="alert">
                      <span>Connection lost. Reload the page to rejoin.</span>
                    </div>
                )}
                {notice && (
                    <div className="board-banner board-banner-notice">
                      <span>{notice}</span>
                      <button
                          type="button"
                          className="board-banner-dismiss"
                          onClick={() => setNotice(null)}
                          aria-label="Dismiss notice"
                      >
                        ×
                      </button>
                    </div>
                )}
              </div>
          )}
          <Board
            board={displayBoard}
            orientation={orientation}
            legalMoves={game.legalMoves}
            lastMove={lastMove}
            checkSquare={game.checkSquare}
            interactive={interactive}
            onMove={handleMove}
            selected={selected}
            onSelect={setSelected}
            placement={placement}
            setupOwnColor={setupOwnColor}
          />
        </div>
        <GamePanel
          game={game}
          onOfferDraw={offerDraw}
          onRespondDraw={respondDraw}
          onResign={resign}
          onFinishSetup={finishSetup}
          onCopyLink={copyLink}
          onFlip={() => setFlipped((value) => !value)}
          linkCopied={linkCopied}
          tray={game.tray}
          traySelected={traySelected}
          onSelectTray={selectTray}
          returnable={returnable}
          onReturnPiece={returnToTray}
          trayDisabled={!interactive || game.setupDone}
        />
      </div>

      {promotion && (
        <PromotionDialog
          color={promotion.color}
          options={promotion.options}
          onPick={handlePromotionPick}
          onCancel={() => setPromotion(null)}
        />
      )}
    </div>
  );
}

function capitalize(text: string): string {
  return text.charAt(0).toUpperCase() + text.slice(1);
}

// The viewer's own color while arranging — null for spectators, who have no
// half of the board to arrange.
function setupOwnColorFor(game: GameDto): Color | null {
  return game.status === "setup" && game.you ? (game.you as Color) : null;
}

function emptyOwnSquares(board: Cell[], color: Color): number[] {
  const targets: number[] = [];
  for (let square = 0; square < 64; square++) {
    const rank = Math.floor(square / 8);
    const own = color === "white" ? rank < 4 : rank >= 4;
    if (own && board[square] === null) targets.push(square);
  }
  return targets;
}
