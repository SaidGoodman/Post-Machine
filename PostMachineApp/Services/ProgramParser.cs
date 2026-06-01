using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using PostMachineApp.Domain;

namespace PostMachineApp.Services
{
    public class ProgramParser
    {
        public List<Instruction> Parse(string programText)
        {
            if (string.IsNullOrWhiteSpace(programText))
                return new List<Instruction>();

            List<Instruction> instructions = new();
            string[] lines = programText.Split(
                new[] { "\r\n", "\n" },
                StringSplitOptions.None
            );

            int autoNumber = 1;

            foreach (string rawLine in lines)
            {
                string line = PrepareLine(rawLine);

                if (string.IsNullOrWhiteSpace(line))
                    continue;

                int number;
                string commandPart;

                Match match = Regex.Match(line, @"^(\d+)\s*[\.\)]?\s*(.*)$");

                if (match.Success)
                {
                    number = int.Parse(match.Groups[1].Value);
                    commandPart = match.Groups[2].Value.Trim();
                    autoNumber = number + 1;
                }
                else
                {
                    number = autoNumber;
                    commandPart = line;
                    autoNumber++;
                }

                Instruction instruction = ParseInstruction(number, commandPart);
                instructions.Add(instruction);
            }

            return instructions;
        }

        private string PrepareLine(string line)
        {
            if (line == null)
                return string.Empty;

            string result = line.Trim();

            // Убираем комментарии из текста программы
            int commentIndex = result.IndexOf("//", StringComparison.Ordinal);

            if (commentIndex >= 0)
                result = result[..commentIndex].Trim();

            return result;
        }

        private Instruction ParseInstruction(int number, string commandPart)
        {
            if (string.IsNullOrWhiteSpace(commandPart))
                throw new FormatException($"В строке {number} отсутствует команда.");

            commandPart = RemoveTextComment(commandPart);

            if (commandPart.Equals("Stop", StringComparison.OrdinalIgnoreCase) ||
                commandPart == ".")
            {
                return new Instruction(number, InstructionType.Stop);
            }

            string command = commandPart[0].ToString();
            string arguments = commandPart.Length > 1
                ? commandPart[1..].Trim()
                : string.Empty;

            return command switch
            {
                ">" => ParseSimpleCommand(number, InstructionType.MoveRight, arguments),
                "<" => ParseSimpleCommand(number, InstructionType.MoveLeft, arguments),
                "1" => ParseSimpleCommand(number, InstructionType.WriteMark, arguments),
                "0" => ParseSimpleCommand(number, InstructionType.EraseMark, arguments),
                "?" => ParseBranchCommand(number, arguments),
                _ => throw new FormatException($"В строке {number} указана неизвестная команда: {commandPart}.")
            };
        }

        private Instruction ParseSimpleCommand(int number, InstructionType type, string arguments)
        {
            Instruction instruction = new(number, type);

            if (!string.IsNullOrWhiteSpace(arguments))
            {
                instruction.NextLine = ParseLineNumber(arguments, number);
            }

            return instruction;
        }

        private Instruction ParseBranchCommand(int number, string arguments)
        {
            if (string.IsNullOrWhiteSpace(arguments))
                throw new FormatException($"В строке {number} для команды ? не указаны переходы.");

            string[] parts = arguments
                .Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length != 2)
                throw new FormatException($"В строке {number} команда ? должна иметь два перехода: ? J1, J0.");

            Instruction instruction = new(number, InstructionType.Branch)
            {
                NextLineIfMarked = ParseLineNumber(parts[0], number),
                NextLineIfEmpty = ParseLineNumber(parts[1], number)
            };

            return instruction;
        }

        private int ParseLineNumber(string value, int currentLine)
        {
            value = value.Trim();

            if (!int.TryParse(value, out int lineNumber))
                throw new FormatException($"В строке {currentLine} неверно указан номер перехода: {value}.");

            if (lineNumber < 0)
                throw new FormatException($"В строке {currentLine} номер перехода не может быть отрицательным.");

            return lineNumber;
        }

        private string RemoveTextComment(string commandPart)
        {
            // Позволяет писать строки вида: 1. 0 - стереть метку
            int dashIndex = commandPart.IndexOf(" - ", StringComparison.Ordinal);

            if (dashIndex >= 0)
                commandPart = commandPart[..dashIndex].Trim();

            return commandPart.Trim();
        }
    }
}