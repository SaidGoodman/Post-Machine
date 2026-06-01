using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PostMachineApp.Domain
{
    public class Tape
    {
        private readonly Dictionary<int, TapeSymbol> _cells = new();

        public int HeadPosition { get; private set; }

        public TapeSymbol CurrentSymbol => GetCell(HeadPosition);

        public Tape()
        {
            HeadPosition = 0;
        }

        public TapeSymbol GetCell(int position)
        {
            return _cells.TryGetValue(position, out TapeSymbol symbol)
                ? symbol
                : TapeSymbol.Empty;
        }

        public bool IsMarked()
        {
            return CurrentSymbol == TapeSymbol.One;
        }

        public bool IsMarkedAt(int position)
        {
            return GetCell(position) == TapeSymbol.One;
        }

        public void SetCell(int position, bool value)
        {
            SetCell(position, value ? TapeSymbol.One : TapeSymbol.Empty);
        }

        public void SetCell(int position, TapeSymbol symbol)
        {
            if (symbol == TapeSymbol.Empty)
            {
                _cells.Remove(position);
                return;
            }

            _cells[position] = symbol;
        }

        public void WriteMark()
        {
            if (CurrentSymbol == TapeSymbol.One)
                throw new InvalidOperationException("Невозможно поставить метку: текущая ячейка уже отмечена.");

            SetCell(HeadPosition, TapeSymbol.One);
        }

        public void EraseMark()
        {
            if (CurrentSymbol != TapeSymbol.One)
                throw new InvalidOperationException("Невозможно стереть метку: текущая ячейка пустая.");

            SetCell(HeadPosition, TapeSymbol.Empty);
        }

        public void WriteZero()
        {
            SetCell(HeadPosition, TapeSymbol.Zero);
        }

        public void WriteOne()
        {
            SetCell(HeadPosition, TapeSymbol.One);
        }

        public void EraseToBlank()
        {
            SetCell(HeadPosition, TapeSymbol.Empty);
        }

        public void MoveRight()
        {
            HeadPosition++;
        }

        public void MoveLeft()
        {
            HeadPosition--;
        }

        public void SetHeadPosition(int position)
        {
            HeadPosition = position;
        }

        public void Clear()
        {
            _cells.Clear();
            HeadPosition = 0;
        }

        public Dictionary<int, TapeSymbol> GetCellsCopy()
        {
            return new Dictionary<int, TapeSymbol>(_cells);
        }

        public void LoadCells(Dictionary<int, TapeSymbol> cells, int headPosition)
        {
            _cells.Clear();

            foreach (var cell in cells)
            {
                if (cell.Value != TapeSymbol.Empty)
                    _cells[cell.Key] = cell.Value;
            }

            HeadPosition = headPosition;
        }
    }
}
