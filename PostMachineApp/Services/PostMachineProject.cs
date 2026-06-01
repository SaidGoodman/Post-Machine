using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using PostMachineApp.Domain;

namespace PostMachineApp.Services
{
    public class PostMachineProject
    {
        public string TaskText { get; set; } = string.Empty;

        public MachineAlphabet Alphabet { get; set; }

        public TapeViewMode ViewMode { get; set; }

        public int HeadPosition { get; set; }

        public List<TapeCellData> Cells { get; set; } = new();

        public List<ProgramRowData> ProgramRows { get; set; } = new();
    }

    public class TapeCellData
    {
        public int Position { get; set; }

        public TapeSymbol Symbol { get; set; }
    }

    public class ProgramRowData
    {
        public string Command { get; set; } = string.Empty;

        public string Transition { get; set; } = string.Empty;

        public string Comment { get; set; } = string.Empty;
    }
}
