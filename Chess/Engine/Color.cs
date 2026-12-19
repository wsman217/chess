using Chess.Exceptions;

namespace Chess.Engine;

public enum Color
{
    White = 0,
    Black = 1
}

public static class ColorExtensions
{
    extension(Color)
    {
        /// <summary>
        /// Parse a color string into the Color enum.
        /// </summary>
        /// <param name="colorString">Color string in the format of b or black and w or white for black and white respectively.</param>
        /// <returns>The corresponding Color enum.</returns>
        /// <exception cref="ColorFormatException">Throw when <paramref name="colorString"/> is not in the format of b, black, w, or white.</exception>
        public static Color Parse(string colorString)
        {
            return colorString.ToLowerInvariant() switch
            {
                "w" or "white" => Color.White,
                "b" or "black" => Color.Black,
                _ => throw new ColorFormatException($"Invalid color string: {colorString}")
            };
        }

        /// <summary>
        /// Determines the color enum based on if the symbol is lowercase or uppercase.
        /// </summary>
        /// <param name="inputSymbol"></param>
        /// <returns>White when symbol is uppercase, black otherwise.</returns>
        public static Color ParseFenColor(char inputSymbol)
        {
            if (!char.IsAsciiLetter(inputSymbol))
            {
                throw new FenFormatException($"Input symbol is not a valid color : {inputSymbol}");
            }
            return char.IsUpper(inputSymbol) ? Color.White : Color.Black;
        }
    }
    
    extension(Color color)
    {
        public Color Opposite()
        {
            return color.IsWhite() ? Color.Black : Color.White;
        }
        
        public bool IsWhite()
        {
            return color == Color.White;
        }

        public string ColorName()
        {
            return color.IsWhite() ? "white" : "black";
        }
    }
    
    extension(Color? color)
    {
        public bool IsWhite()
        {
            if (color is { } nonNullColor)
            {
                return nonNullColor.IsWhite();
            }

            return false;
        }
    }
}