using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using PostMachineApp.Domain;

namespace PostMachineApp.Services
{
    public class ProgramParser
    {
        public List<Instruction> Parse(string programText, MachineAlphabet alphabet = MachineAlphabet.Binary)
        {
            List<Instruction> instructions = new List<Instruction>();

            if (string.IsNullOrWhiteSpace(programText))
                return instructions;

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

                Instruction instruction = ParseTextInstruction(number, commandPart, alphabet);
                instructions.Add(instruction);
            }

            return instructions;
        }

        public List<Instruction> ParseRows(IEnumerable<ProgramRowData> rows, MachineAlphabet alphabet)
        {
            List<Instruction> instructions = new List<Instruction>();

            int rowNumber = 1;

            foreach (ProgramRowData row in rows)
            {
                bool isEmptyRow =
                    string.IsNullOrWhiteSpace(row.Command) &&
                    string.IsNullOrWhiteSpace(row.Transition) &&
                    string.IsNullOrWhiteSpace(row.Comment);

                if (!isEmptyRow)
                {
                    Instruction instruction = CreateInstruction(
                        rowNumber,
                        row.Command,
                        row.Transition,
                        row.Comment,
                        alphabet
                    );

                    instructions.Add(instruction);
                }

                rowNumber++;
            }

            return instructions;
        }

        private string PrepareLine(string line)
        {
            if (line == null)
                return string.Empty;

            string result = line.Trim();

            // Убираем комментарии, записанные через //.
            int commentIndex = result.IndexOf("//", StringComparison.Ordinal);

            if (commentIndex >= 0)
                result = result[..commentIndex].Trim();

            return result;
        }

        private Instruction ParseTextInstruction(int number, string commandPart, MachineAlphabet alphabet)
        {
            commandPart = RemoveTextComment(commandPart);

            if (string.IsNullOrWhiteSpace(commandPart))
                throw new FormatException($"В строке {number} отсутствует команда.");

            if (IsStopCommand(commandPart))
                return new Instruction(number, InstructionType.Stop);

            string command = commandPart[0].ToString();
            string transition = commandPart.Length > 1
                ? commandPart[1..].Trim()
                : string.Empty;

            return CreateInstruction(number, command, transition, string.Empty, alphabet);
        }

        private Instruction CreateInstruction(
            int number,
            string command,
            string transition,
            string comment,
            MachineAlphabet alphabet)
        {
            command = command.Trim();
            transition = transition.Trim();

            if (string.IsNullOrWhiteSpace(command))
                throw new FormatException($"В строке {number} не указана команда.");

            if (IsStopCommand(command))
            {
                return new Instruction(number, InstructionType.Stop)
                {
                    Comment = comment
                };
            }

            Instruction instruction = command switch
            {
                ">" => CreateSimpleInstruction(number, InstructionType.MoveRight, transition),
                "<" => CreateSimpleInstruction(number, InstructionType.MoveLeft, transition),
                "1" => CreateSimpleInstruction(number, InstructionType.WriteMark, transition),
                "0" => CreateZeroInstruction(number, transition, alphabet),
                "X" => CreateBlankInstruction(number, transition, alphabet),
                "?" => CreateBranchInstruction(number, transition, alphabet),
                _ => throw new FormatException($"В строке {number} указана неизвестная команда: {command}.")
            };

            instruction.Comment = comment;

            return instruction;
        }

        private bool IsStopCommand(string command)
        {
            return command.Equals("Stop", StringComparison.OrdinalIgnoreCase) ||
                   command == ".";
        }

        private Instruction CreateZeroInstruction(int number, string transition, MachineAlphabet alphabet)
        {
            if (alphabet == MachineAlphabet.Binary)
                return CreateSimpleInstruction(number, InstructionType.EraseMark, transition);

            return CreateSimpleInstruction(number, InstructionType.WriteZero, transition);
        }

        private Instruction CreateBlankInstruction(int number, string transition, MachineAlphabet alphabet)
        {
            if (alphabet == MachineAlphabet.Binary)
                throw new FormatException($"В строке {number} команда X используется только в троичном алфавите.");

            return CreateSimpleInstruction(number, InstructionType.EraseToBlank, transition);
        }

        private Instruction CreateSimpleInstruction(int number, InstructionType type, string transition)
        {
            Instruction instruction = new Instruction(number, type);

            if (!string.IsNullOrWhiteSpace(transition))
                instruction.NextLine = ParseLineNumber(transition, number);

            return instruction;
        }

        private Instruction CreateBranchInstruction(int number, string transition, MachineAlphabet alphabet)
        {
            if (string.IsNullOrWhiteSpace(transition))
                throw new FormatException($"В строке {number} для команды ? нужно указать переходы.");

            string[] parts = transition.Split(
                new[] { ',', ' ' },
                StringSplitOptions.RemoveEmptyEntries
            );

            if (alphabet == MachineAlphabet.Binary)
            {
                if (parts.Length != 2)
                    throw new FormatException($"В строке {number} команда ? должна иметь переходы вида: 5, 4.");

                return new Instruction(number, InstructionType.Branch)
                {
                    NextLineIfMarked = ParseLineNumber(parts[0], number),
                    NextLineIfEmpty = ParseLineNumber(parts[1], number)
                };
            }

            if (parts.Length != 3)
                throw new FormatException($"В строке {number} троичная команда ? должна иметь переходы вида: 3, 4, 5.");

            return new Instruction(number, InstructionType.Branch)
            {
                NextLineIfBlank = ParseLineNumber(parts[0], number),
                NextLineIfZero = ParseLineNumber(parts[1], number),
                NextLineIfOne = ParseLineNumber(parts[2], number)
            };
        }

        private int ParseLineNumber(string value, int currentLine)
        {
            value = value.Trim();

            if (!int.TryParse(value, out int lineNumber))
                throw new FormatException($"В строке {currentLine} неверно указан переход: {value}.");

            if (lineNumber < 0)
                throw new FormatException($"В строке {currentLine} номер перехода не может быть отрицательным.");

            return lineNumber;
        }

        private string RemoveTextComment(string commandPart)
        {
            int dashIndex = commandPart.IndexOf(" - ", StringComparison.Ordinal);

            if (dashIndex >= 0)
                commandPart = commandPart[..dashIndex].Trim();

            return commandPart.Trim();
        }
    }
}