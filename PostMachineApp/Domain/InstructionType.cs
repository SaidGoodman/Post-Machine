using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PostMachineApp.Domain
{
    public enum InstructionType
    {
        MoveRight,
        MoveLeft,
        WriteMark,
        EraseMark,
        WriteZero,
        EraseToBlank,
        Branch,
        Stop
    }
}