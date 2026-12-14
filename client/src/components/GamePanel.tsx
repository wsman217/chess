import type { Color, GameDto, HistoryMoveDto } from "../types";
import PieceTray from "./PieceTray";
import type { ReturnablePiece } from "./PieceTray";

interface GamePanelProps {
  game: GameDto;
  onOfferDraw: () => void;
  onRespondDraw: (accept: boolean) => void;
  onResign: () => void;
  onFinishSetup: () => void;
  onCopyLink: () => void;
  onFlip: () => void;
  linkCopied: boolean;
  tray: string[] | null;
  traySelected: string | null;
  onSelectTray: (symbol: string | null) => void;
  returnable: ReturnablePiece | null;
  onReturnPiece: () => void;
  trayDisabled: boolean;
}

interface MoveRow {
  number: number;
  white: string;
  black: string;
}

function rowsOf(history: HistoryMoveDto[]): MoveRow[] {
  const rows = new Map<number, MoveRow>();
  for (const move of history) {
    const row = rows.get(move.number) ?? { number: move.number, white: "", black: "" };
    row[move.side] = move.san;
    rows.set(move.number, row);
  }
  return [...rows.values()].sort((a, b) => a.number - b.number);
}

function resultText(game: GameDto): string {
  const result = game.result;
  if (!result) return "";
  const reason = result.reason
    .replace(/([A-Z])/g, " $1")
    .trim()
    .toLowerCase();
  if (!result.winner) return `Draw by ${reason}.`;
  const youWon = result.winner === game.you;
  return `${youWon ? "You won" : "You lost"} by ${reason}.`;
}

export default function GamePanel({
  game,
  onOfferDraw,
  onRespondDraw,
  onResign,
  onFinishSetup,
  onCopyLink,
  onFlip,
  linkCopied,
  tray,
  traySelected,
  onSelectTray,
  returnable,
  onReturnPiece,
  trayDisabled,
}: GamePanelProps) {
  const yourTurn = game.status === "active" && game.turn === game.you;
  const pendingOffer = game.drawOfferedBy !== null;
  const yourOffer = game.drawOfferedBy === game.you;

  const rows = rowsOf(game.history);

  return (
    <div className="panel">
      <div className="panel-header">
        <div className="variant-name">{game.variantName}</div>
        <div className="game-id">Room {game.id}</div>
      </div>

      <div className="status-box">
        {game.status === "waiting" && (
          <div className="status-line">
            Waiting for an opponent to join…
            <button className="btn btn-small" onClick={onCopyLink}>
              {linkCopied ? "Copied!" : "Copy invite link"}
            </button>
          </div>
        )}
        {game.status === "setup" && (
          <div className="status-line your-turn">
            {game.setupDone
              ? "Waiting for opponent to finish setup…"
              : "Place your pieces from the tray, then finish setup."}
          </div>
        )}
        {game.status === "setup" && !game.setupDone && (
          <div className="setup-actions">
            <button className="btn btn-primary" onClick={onFinishSetup}>
              Finish setup
            </button>
            <span className="setup-opponent">
              {game.opponentSetupDone ? "Opponent is ready" : "Opponent is arranging…"}
            </span>
          </div>
        )}
        {game.status === "active" && (
          <div className={`status-line ${yourTurn ? "your-turn" : ""}`}>
            {game.checkSquare !== null
              ? yourTurn
                ? "You are in check!"
                : `${capitalize(game.turn)} is in check.`
              : yourTurn
                ? "Your turn"
                : `${capitalize(game.turn)} to move`}
          </div>
        )}
        {game.variant === "three-check" && (game.status === "active" || game.status === "setup") && (
          <div className="status-line">
            Checks — White {game.whiteChecks} · Black {game.blackChecks}
          </div>
        )}
        {game.status === "ended" && (
          <div className="status-line ended">{resultText(game)}</div>
        )}
        {(game.status === "active" || game.status === "setup") && game.you && (
          <div className="you-are">
            You play {game.you} {game.you === "white" ? "\u2654" : "\u265A"}
          </div>
        )}
      </div>

      {game.status === "setup" && tray !== null && game.you && (
        <PieceTray
          tray={tray}
          selected={traySelected}
          onSelect={onSelectTray}
          returnable={returnable}
          onReturn={onReturnPiece}
          disabled={trayDisabled}
          color={game.you as Color}
        />
      )}

      {game.status === "active" && pendingOffer && !yourOffer && (
        <div className="draw-offer">
          <span>Opponent offers a draw</span>
          <div className="draw-actions">
            <button className="btn btn-small" onClick={() => onRespondDraw(true)}>
              Accept
            </button>
            <button
              className="btn btn-small btn-ghost"
              onClick={() => onRespondDraw(false)}
            >
              Decline
            </button>
          </div>
        </div>
      )}
      {game.status === "active" && yourOffer && (
        <div className="draw-offer">
          <span>Draw offered — waiting for response</span>
        </div>
      )}

      <div className="actions">
        <button
          className="btn"
          onClick={onOfferDraw}
          disabled={game.status !== "active" || pendingOffer}
        >
          Offer draw
        </button>
        <button
          className="btn btn-danger"
          onClick={onResign}
          disabled={game.status !== "active" && game.status !== "setup"}
        >
          Resign
        </button>
        <button className="btn btn-ghost" onClick={onFlip}>
          Flip board
        </button>
        <button className="btn btn-ghost" onClick={onCopyLink}>
          {linkCopied ? "Copied!" : "Copy link"}
        </button>
      </div>

      <div className="moves">
        <div className="moves-title">Moves</div>
        {rows.length === 0 && <div className="moves-empty">No moves yet</div>}
        {rows.length !== 0 && 
            <div className="move-row">
              <span className="move-number"></span>
              <span className="move-white">White</span>
              <span className="move-black">Black</span>
            </div>
        }
        {rows.map((row) => (
          <div key={row.number} className="move-row">
            <span className="move-number">{row.number}.</span>
            <span className="move-white">{row.white}</span>
            <span className="move-black">{row.black}</span>
          </div>
        ))}
      </div>
    </div>
  );
}

function capitalize(text: string): string {
  return text.charAt(0).toUpperCase() + text.slice(1);
}
