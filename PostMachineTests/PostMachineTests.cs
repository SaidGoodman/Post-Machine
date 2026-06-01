using Microsoft.VisualStudio.TestTools.UnitTesting;
using PostMachineApp.Domain;

namespace PostMachineTests
{
    [TestClass]
    public class PostMachineTests
    {
        [TestMethod]
        public void Step_WriteMarkCommand_WritesMarkToCurrentCell()
        {
            // Arrange
            PostMachine machine = new PostMachine();

            List<Instruction> program = new List<Instruction>
            {
                new Instruction(1, InstructionType.WriteMark),
                new Instruction(2, InstructionType.Stop)
            };

            machine.LoadProgram(program);

            // Act
            machine.Step();

            // Assert
            Assert.IsTrue(machine.Tape.IsMarked());
            Assert.AreEqual(2, machine.CurrentLine);
        }

        [TestMethod]
        public void Step_MoveRightCommand_ChangesHeadPosition()
        {
            // Arrange
            PostMachine machine = new PostMachine();

            List<Instruction> program = new List<Instruction>
            {
                new Instruction(1, InstructionType.MoveRight),
                new Instruction(2, InstructionType.Stop)
            };

            machine.LoadProgram(program);

            // Act
            machine.Step();

            // Assert
            Assert.AreEqual(1, machine.Tape.HeadPosition);
            Assert.AreEqual(2, machine.CurrentLine);
        }

        [TestMethod]
        public void Step_StopCommand_ChangesStatusToStopped()
        {
            // Arrange
            PostMachine machine = new PostMachine();

            List<Instruction> program = new List<Instruction>
            {
                new Instruction(1, InstructionType.Stop)
            };

            machine.LoadProgram(program);

            // Act
            machine.Step();

            // Assert
            Assert.AreEqual(ExecutionStatus.Stopped, machine.Status);
        }

        [TestMethod]
        public void Step_BranchOnMarkedCell_GoesToMarkedTransition()
        {
            // Arrange
            PostMachine machine = new PostMachine();
            machine.Tape.WriteMark();

            List<Instruction> program = new List<Instruction>
            {
                new Instruction(1, InstructionType.Branch)
                {
                    NextLineIfMarked = 3,
                    NextLineIfEmpty = 2
                },
                new Instruction(2, InstructionType.Stop),
                new Instruction(3, InstructionType.Stop)
            };

            machine.LoadProgram(program);

            // Act
            machine.Step();

            // Assert
            Assert.AreEqual(3, machine.CurrentLine);
        }

        [TestMethod]
        public void Step_BranchOnEmptyCell_GoesToEmptyTransition()
        {
            // Arrange
            PostMachine machine = new PostMachine();

            List<Instruction> program = new List<Instruction>
            {
                new Instruction(1, InstructionType.Branch)
                {
                    NextLineIfMarked = 3,
                    NextLineIfEmpty = 2
                },
                new Instruction(2, InstructionType.Stop),
                new Instruction(3, InstructionType.Stop)
            };

            machine.LoadProgram(program);

            // Act
            machine.Step();

            // Assert
            Assert.AreEqual(2, machine.CurrentLine);
        }

        [TestMethod]
        public void Step_WriteMarkOnMarkedCell_ChangesStatusToError()
        {
            // Arrange
            PostMachine machine = new PostMachine();
            machine.Tape.WriteMark();

            List<Instruction> program = new List<Instruction>
            {
                new Instruction(1, InstructionType.WriteMark),
                new Instruction(2, InstructionType.Stop)
            };

            machine.LoadProgram(program);

            // Act
            machine.Step();

            // Assert
            Assert.AreEqual(ExecutionStatus.Error, machine.Status);
        }

        [TestMethod]
        public void Step_EraseMarkOnEmptyCell_ChangesStatusToError()
        {
            // Arrange
            PostMachine machine = new PostMachine();

            List<Instruction> program = new List<Instruction>
            {
                new Instruction(1, InstructionType.EraseMark),
                new Instruction(2, InstructionType.Stop)
            };

            machine.LoadProgram(program);

            // Act
            machine.Step();

            // Assert
            Assert.AreEqual(ExecutionStatus.Error, machine.Status);
        }

        [TestMethod]
        public void Step_TransitionToZero_ChangesStatusToStopped()
        {
            // Arrange
            PostMachine machine = new PostMachine();

            List<Instruction> program = new List<Instruction>
            {
                new Instruction(1, InstructionType.MoveRight)
                {
                    NextLine = 0
                }
            };

            machine.LoadProgram(program);

            // Act
            machine.Step();
            machine.Step();

            // Assert
            Assert.AreEqual(ExecutionStatus.Stopped, machine.Status);
        }
    }
}