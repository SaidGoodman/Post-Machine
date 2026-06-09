using System;
using System.Linq;
using PostMachineApp.Domain;

namespace PostMachineApp.Services
{
    public class CommandCatalog
    {
        public string[] GetCommands(MachineAlphabet alphabet)
        {
            if (alphabet == MachineAlphabet.Binary)
                return new[] { "0", "1", ">", "<", "?", "Stop" };

            return new[] { "X", "0", "1", ">", "<", "?", "Stop" };
        }

        public bool IsCommandAllowed(string command, MachineAlphabet alphabet)
        {
            if (string.IsNullOrWhiteSpace(command))
                return true;

            return GetCommands(alphabet).Contains(
                command.Trim(),
                StringComparer.OrdinalIgnoreCase
            );
        }
    }
}