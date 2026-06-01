using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PostMachineApp.Domain
{
    public enum ExecutionStatus
    {
        Ready,
        Running,
        Stopped,
        Error
    }
}