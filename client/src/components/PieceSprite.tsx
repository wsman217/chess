import {forwardRef, SVGAttributes} from "react";
import {Color, Piece, PieceKind} from "../types";
import {SVG_PIECE_MAP} from "./SvgPieces.tsx";

interface PieceSpriteProps {
    piece: Piece;
    className?: string;
}

interface SvgPieceProps extends SVGAttributes<SVGSVGElement> {
    color: Color;
    piece: PieceKind;
}

const SvgPiece = forwardRef<SVGSVGElement, SvgPieceProps>(
    ({color, piece, ...props}, ref) => {
        const PieceComponent = SVG_PIECE_MAP[color][piece];

        return <PieceComponent {...props} ref={ref}/>;
    },
);

export default function PieceSprite({piece, className}: PieceSpriteProps) {
    return (
        <SvgPiece color={piece.color} piece={piece.kind} className={className} width="90%" height="90%"/>
    );
}