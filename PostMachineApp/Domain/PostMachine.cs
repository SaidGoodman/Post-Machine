using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PostMachineApp.Domain
{
    public class PostMachine
    {
        private readonly Dictionary<int, Instruction> _program = new();

        public Tape Tape { get; } = new();

        public MachineAlphabet Alphabet { get; private set; } = MachineAlphabet.Binary;

        public int CurrentLine { get; private set; } = 1;

        public int StepCount { get; private set; }

        public ExecutionStatus Status { get; private set; } = ExecutionStatus.Ready;

        public string LastMessage { get; private set; } = "Машина готова к работе.";

        public void LoadProgram(IEnumerable<Instruction> instructions, MachineAlphabet alphabet = MachineAlphabet.Binary)
        {
            _program.Clear();

            foreach (Instruction instruction in instructions)
            {
                _program[instruction.Number] = instruction;
            }

            Alphabet = alphabet;
            CurrentLine = 1;
            StepCount = 0;
            Status = ExecutionStatus.Ready;
            LastMessage = "Программа загружена.";
        }

        public void Reset()
        {
            CurrentLine = 1;
            StepCount = 0;
            Status = ExecutionStatus.Ready;
            LastMessage = "Выполнение сброшено.";
        }

        public void Step()
        {
            if (Status == ExecutionStatus.Stopped || Status == ExecutionStatus.Error)
                return;

            if (CurrentLine == 0)
            {
                Status = ExecutionStatus.Stopped;
                LastMessage = "Программа завершена переходом на строку 0.";
                return;
            }

            if (!_program.ContainsKey(CurrentLine))
            {
                SetError($"Ошибка: строка {CurrentLine} отсутствует в программе.");
                return;
            }

            Status = ExecutionStatus.Running;

            Instruction instruction = _program[CurrentLine];

            try
            {
                ExecuteInstruction(instruction);
                StepCount++;

                if (CurrentLine == 0 && Status != ExecutionStatus.Error)
                {
                    Status = ExecutionStatus.Stopped;
                    LastMessage = "Программа завершена переходом на строку 0.";
                }
            }
            catch (Exception ex)
            {
                SetError(ex.Message);
            }
        }

        private void ExecuteInstruction(Instruction instruction)
        {
            switch (instruction.Type)
            {
                case InstructionType.MoveRight:
                    Tape.MoveRight();
                    GoToNextLine(instruction);
                    break;

                case InstructionType.MoveLeft:
                    Tape.MoveLeft();
                    GoToNextLine(instruction);
                    break;

                case InstructionType.WriteMark:
                    if (Alphabet == MachineAlphabet.Binary)
                        Tape.WriteMark();
                    else
                        Tape.WriteOne();

                    GoToNextLine(instruction);
                    break;

                case InstructionType.EraseMark:
                    Tape.EraseMark();
                    GoToNextLine(instruction);
                    break;

                case InstructionType.WriteZero:
                    Tape.WriteZero();
                    GoToNextLine(instruction);
                    break;

                case InstructionType.EraseToBlank:
                    Tape.EraseToBlank();
                    GoToNextLine(instruction);
                    break;

                case InstructionType.Branch:
                    ExecuteBranch(instruction);
                    break;

                case InstructionType.Stop:
                    Status = ExecutionStatus.Stopped;
                    LastMessage = "Программа завершена командой Stop.";
                    break;

                default:
                    SetError("Ошибка: неизвестная команда.");
                    break;
            }
        }

        private void GoToNextLine(Instruction instruction)
        {
            CurrentLine = instruction.NextLine ?? instruction.Number + 1;
            LastMessage = $"Выполнена команда {instruction.Number}.";
        }

        private void ExecuteBranch(Instruction instruction)
        {
            if (Alphabet == MachineAlphabet.Binary)
            {
                if (instruction.NextLineIfMarked == null || instruction.NextLineIfEmpty == null)
                {
                    SetError("Ошибка: для команды ? должны быть указаны два перехода.");
                    return;
                }

                CurrentLine = Tape.IsMarked()
                    ? instruction.NextLineIfMarked.Value
                    : instruction.NextLineIfEmpty.Value;

                LastMessage = $"Выполнено ветвление из строки {instruction.Number}.";
                return;
            }

            if (instruction.NextLineIfBlank == null ||
                instruction.NextLineIfZero == null ||
                instruction.NextLineIfOne == null)
            {
                SetError("Ошибка: для троичной команды ? должны быть указаны три перехода.");
                return;
            }

            CurrentLine = Tape.CurrentSymbol switch
            {
                TapeSymbol.Empty => instruction.NextLineIfBlank.Value,
                TapeSymbol.Zero => instruction.NextLineIfZero.Value,
                TapeSymbol.One => instruction.NextLineIfOne.Value,
                _ => instruction.Number + 1
            };

            LastMessage = $"Выполнено троичное ветвление из строки {instruction.Number}.";
        }

        private void SetError(string message)
        {
            Status = ExecutionStatus.Error;
            LastMessage = message;
        }
    }
}