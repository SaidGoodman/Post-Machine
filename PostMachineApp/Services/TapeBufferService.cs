using System;
using System.Collections.Generic;
using PostMachineApp.Domain;

namespace PostMachineApp.Services
{
    public class TapeBufferService
    {
        private Dictionary<int, TapeSymbol> savedCells = new Dictionary<int, TapeSymbol>();

        private int savedHeadPosition;

        public bool HasSavedState { get; private set; }

        public void Save(Tape tape)
        {
            if (tape == null)
                throw new ArgumentNullException(nameof(tape));

            savedCells = tape.GetCellsCopy();
            savedHeadPosition = tape.HeadPosition;
            HasSavedState = true;
        }

        public void Restore(Tape tape)
        {
            if (tape == null)
                throw new ArgumentNullException(nameof(tape));

            if (!HasSavedState)
                throw new InvalidOperationException("Буфер ленты пуст. Сначала необходимо запомнить состояние ленты.");

            tape.LoadCells(new Dictionary<int, TapeSymbol>(savedCells), savedHeadPosition);
        }

        public int GetSavedHeadPosition()
        {
            if (!HasSavedState)
                throw new InvalidOperationException("Буфер ленты пуст.");

            return savedHeadPosition;
        }
    }
}