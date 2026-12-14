# Piece sprites

Drop PNG files here using these exact names and the board will render them:

- `white-pawn.png`, `white-knight.png`, `white-bishop.png`
- `white-rook.png`, `white-queen.png`, `white-king.png`
- `black-pawn.png`, `black-knight.png`, `black-bishop.png`
- `black-rook.png`, `black-queen.png`, `black-king.png`

Square images work best (e.g. 128x128). Paths are configured in `src/sprites.ts`.
Any missing or broken image automatically falls back to the Unicode piece glyph,
so the game is fully playable without these files.
