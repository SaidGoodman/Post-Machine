using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using PostMachineApp.Domain;

namespace PostMachineApp.Services
{
    public class ProgramValidator
    {
        public ValidationResult Validate(IEnumerable<Instruction> instructions, MachineAlphabet alphabet = MachineAlphabet.Binary)
        {
            ValidationResult result = new();

            List<Instruction> program = instructions.ToList();

            if (program.Count == 0)
            {
                result.AddError("Программа не содержит команд.");
                return result;
            }

            CheckDuplicateLines(program, result);
            CheckStartLine(program, result);
            CheckTransitions(program, alphabet, result);

            return result;
        }

        private void CheckDuplicateLines(List<Instruction> program, ValidationResult result)
        {
            List<int> duplicateLines = program
                .GroupBy(instruction => instruction.Number)
                .Where(group => group.Count() > 1)
                .Select(group => group.Key)
                .ToList();

            foreach (int line in duplicateLines)
            {
                result.AddError($"Строка {line} встречается в программе несколько раз.");
            }
        }

        private void CheckStartLine(List<Instruction> program, ValidationResult result)
        {
            bool hasFirstLine = program.Any(instruction => instruction.Number == 1);

            if (!hasFirstLine)
                result.AddError("В программе отсутствует строка 1. Выполнение должно начинаться с первой строки.");
        }

        private void CheckTransitions(List<Instruction> program, MachineAlphabet alphabet, ValidationResult result)
        {
            HashSet<int> existingLines = program
                .Select(instruction => instruction.Number)
                .ToHashSet();

            foreach (Instruction instruction in program)
            {
                if (instruction.Number <= 0)
                {
                    result.AddError($"Номер строки должен быть положительным. Ошибка в строке {instruction.Number}.");
                    continue;
                }

                switch (instruction.Type)
                {
                    case InstructionType.MoveRight:
                    case InstructionType.MoveLeft:
                    case InstructionType.WriteMark:
                    case InstructionType.EraseMark:
                    case InstructionType.WriteZero:
                    case InstructionType.EraseToBlank:
                        CheckSimpleTransition(instruction, existingLines, result);
                        break;

                    case InstructionType.Branch:
                        CheckBranchTransition(instruction, alphabet, existingLines, result);
                        break;

                    case InstructionType.Stop:
                        break;
                }
            }
        }

        private void CheckSimpleTransition(
            Instruction instruction,
            HashSet<int> existingLines,
            ValidationResult result)
        {
            int targetLine = instruction.NextLine ?? instruction.Number + 1;

            if (!IsStopLine(targetLine) && !existingLines.Contains(targetLine))
            {
                result.AddError(
                    $"В строке {instruction.Number} указан переход на несуществующую строку {targetLine}."
                );
            }
        }

        private void CheckBranchTransition(
            Instruction instruction,
            MachineAlphabet alphabet,
            HashSet<int> existingLines,
            ValidationResult result)
        {
            if (alphabet == MachineAlphabet.Binary)
            {
                if (instruction.NextLineIfMarked == null || instruction.NextLineIfEmpty == null)
                {
                    result.AddError($"В строке {instruction.Number} для команды ? должны быть указаны два перехода.");
                    return;
                }

                CheckTarget(instruction.Number, instruction.NextLineIfMarked.Value, existingLines, result, "при значении 1");
                CheckTarget(instruction.Number, instruction.NextLineIfEmpty.Value, existingLines, result, "при значении 0");
                return;
            }

            if (instruction.NextLineIfBlank == null ||
                instruction.NextLineIfZero == null ||
                instruction.NextLineIfOne == null)
            {
                result.AddError($"В строке {instruction.Number} для троичной команды ? должны быть указаны три перехода.");
                return;
            }

            CheckTarget(instruction.Number, instruction.NextLineIfBlank.Value, existingLines, result, "при пустой ячейке");
            CheckTarget(instruction.Number, instruction.NextLineIfZero.Value, existingLines, result, "при значении 0");
            CheckTarget(instruction.Number, instruction.NextLineIfOne.Value, existingLines, result, "при значении 1");
        }

        private void CheckTarget(
            int sourceLine,
            int targetLine,
            HashSet<int> existingLines,
            ValidationResult result,
            string conditionText)
        {
            if (!IsStopLine(targetLine) && !existingLines.Contains(targetLine))
            {
                result.AddError(
                    $"В строке {sourceLine} указан переход на несуществующую строку {targetLine} {conditionText}."
                );
            }
        }

        private bool IsStopLine(int lineNumber)
        {
            return lineNumber == 0;
        }
    }
}