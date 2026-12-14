import {forwardRef, SVGAttributes} from "react";
import {Color, Piece} from "../types";
import {SVG_PIECE_MAP} from "./SvgPieces.tsx";

interface PieceSpriteProps {
    piece: Piece;
    className?: string;
}

interface SvgPieceProps extends SVGAttributes<SVGSVGElement> {
    color: Color;
    piece: string;
}

// Renders any piece symbol a variant introduces but the sprite library has no
// art for yet: a colored disc carrying the symbol's letter, so the board stays
// readable instead of crashing on an unknown component.
const FallbackPiece = forwardRef<SVGSVGElement, SvgPieceProps>(
    ({color, piece, ...props}, ref) => {
        const fill = color === "white" ? "white" : "black";
        const stroke = color === "white" ? "black" : "white";

        return (
            <svg
                xmlns="http://www.w3.org/2000/svg"
                version="1.1"
                viewBox="0 0 45 45"
                {...props}
                ref={ref}
            >
                <circle
                    cx="22.5"
                    cy="22.5"
                    r="17"
                    style={{fill, stroke, strokeWidth: "1.5"}}
                />
                <text
                    x="22.5"
                    y="23.5"
                    textAnchor="middle"
                    style={{
                        fill: stroke,
                        fontSize: "20px",
                        fontWeight: "bold",
                        fontFamily: "sans-serif",
                    }}
                >
                    {piece.toUpperCase()}
                </text>
            </svg>
        );
    },
);

const SvgPiece = forwardRef<SVGSVGElement, SvgPieceProps>(
    ({color, piece, ...props}, ref) => {
        const PieceComponent = SVG_PIECE_MAP[color][piece];
        if (!PieceComponent) {
            return <FallbackPiece color={color} piece={piece} {...props} ref={ref}/>;
        }

        return <PieceComponent {...props} ref={ref}/>;
    },
);

export default function PieceSprite({piece, className}: PieceSpriteProps) {
    return (
        <SvgPiece color={piece.color} piece={piece.kind} className={className} width="90%" height="90%"/>
    );
}
