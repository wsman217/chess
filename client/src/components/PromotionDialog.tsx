import type { PieceKind, Color } from "../types";
import PieceSprite from "./PieceSprite";

interface PromotionDialogProps {
  color: Color;
  options: string[];
  onPick: (piece: string) => void;
  onCancel: () => void;
}

const ORDER: Record<string, PieceKind> = {
  q: "queen",
  r: "rook",
  b: "bishop",
  n: "knight",
  k: "king"
};

export default function PromotionDialog({
  color,
  options,
  onPick,
  onCancel,
}: PromotionDialogProps) {
  const keys = Object.keys(ORDER).filter((kind) => options.includes(kind));
  const pieces = keys.map((key) => ORDER[key]);

  return (
    <div className="modal-backdrop" onClick={onCancel}>
      <div
        className="promotion-dialog"
        onClick={(event) => event.stopPropagation()}
      >
        <div className="promotion-title">Promote to</div>
        <div className="promotion-options">
          {pieces.map((kind) => (
            <button
              key={kind}
              className="promotion-option"
              onClick={() => onPick(kind[0])}
            >
              <PieceSprite piece={{ color, kind }} className="promotion-piece" />
            </button>
          ))}
        </div>
        <button className="btn btn-ghost" onClick={onCancel}>
          Cancel
        </button>
      </div>
    </div>
  );
}
