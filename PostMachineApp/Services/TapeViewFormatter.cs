using PostMachineApp.Domain;

namespace PostMachineApp.Services
{
    public class TapeViewFormatter
    {
        public string FormatSymbol(
            TapeSymbol symbol,
            MachineAlphabet alphabet,
            TapeViewMode viewMode)
        {
            if (alphabet == MachineAlphabet.Ternary)
            {
                return symbol switch
                {
                    TapeSymbol.Empty => string.Empty,
                    TapeSymbol.Zero => "0",
                    TapeSymbol.One => "1",
                    _ => string.Empty
                };
            }

            if (viewMode == TapeViewMode.BinaryCode)
                return symbol == TapeSymbol.One ? "1" : "0";

            if (viewMode == TapeViewMode.Checks)
                return symbol == TapeSymbol.One ? "v" : string.Empty;

            return symbol == TapeSymbol.One ? "*" : string.Empty;
        }

        public TapeSymbol GetNextSymbol(
            TapeSymbol currentSymbol,
            MachineAlphabet alphabet)
        {
            if (alphabet == MachineAlphabet.Binary)
            {
                return currentSymbol == TapeSymbol.One
                    ? TapeSymbol.Empty
                    : TapeSymbol.One;
            }

            return currentSymbol switch
            {
                TapeSymbol.Empty => TapeSymbol.Zero,
                TapeSymbol.Zero => TapeSymbol.One,
                TapeSymbol.One => TapeSymbol.Empty,
                _ => TapeSymbol.Empty
            };
        }

        public string FormatPosition(int position)
        {
            if (position > 0)
                return "+" + position;

            return position.ToString();
        }
    }
}