import type { Color } from "../types";
import PieceSprite from "./PieceSprite";

interface PromotionDialogProps {
  color: Color;
  options: string[];
  onPick: (piece: string) => void;
  onCancel: () => void;
}

export default function PromotionDialog({
  color,
  options,
  onPick,
  onCancel,
}: PromotionDialogProps) {
  return (
    <div className="modal-backdrop" onClick={onCancel}>
      <div
        className="promotion-dialog"
        onClick={(event) => event.stopPropagation()}
      >
        <div className="promotion-title">Promote to</div>
        <div className="promotion-options">
          {options.map((kind) => (
            <button
              key={kind}
              className="promotion-option"
              onClick={() => onPick(kind)}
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
