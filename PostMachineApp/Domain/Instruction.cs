using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PostMachineApp.Domain
{
    public class Instruction
    {
        public int Number { get; set; }

        public InstructionType Type { get; set; }

        public int? NextLine { get; set; }

        public int? NextLineIfMarked { get; set; }

        public int? NextLineIfEmpty { get; set; }

        public int? NextLineIfBlank { get; set; }

        public int? NextLineIfZero { get; set; }

        public int? NextLineIfOne { get; set; }

        public string Comment { get; set; } = string.Empty;

        public Instruction(int number, InstructionType type)
        {
            Number = number;
            Type = type;
        }
    }
}