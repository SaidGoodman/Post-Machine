using Microsoft.VisualStudio.TestTools.UnitTesting;
using PostMachineApp.Domain;
using PostMachineApp.Services;

namespace PostMachineTests
{
    [TestClass]
    public class ProgramParserTests
    {
        [TestMethod]
        public void Parse_SimpleProgram_ReturnsCorrectInstructionCount()
        {
            // Arrange
            ProgramParser parser = new ProgramParser();

            string text =
                "1. 1\r\n" +
                "2. >\r\n" +
                "3. Stop";

            // Act
            List<Instruction> instructions = parser.Parse(text);

            // Assert
            Assert.AreEqual(3, instructions.Count);
        }

        [TestMethod]
        public void Parse_WriteCommand_ReturnsWriteMarkInstruction()
        {
            // Arrange
            ProgramParser parser = new ProgramParser();

            // Act
            List<Instruction> instructions = parser.Parse("1. 1");

            // Assert
            Assert.AreEqual(InstructionType.WriteMark, instructions[0].Type);
        }

        [TestMethod]
        public void Parse_MoveRightCommand_ReturnsMoveRightInstruction()
        {
            // Arrange
            ProgramParser parser = new ProgramParser();

            // Act
            List<Instruction> instructions = parser.Parse("1. >");

            // Assert
            Assert.AreEqual(InstructionType.MoveRight, instructions[0].Type);
        }

        [TestMethod]
        public void Parse_BranchCommand_ReturnsCorrectTransitions()
        {
            // Arrange
            ProgramParser parser = new ProgramParser();

            // Act
            List<Instruction> instructions = parser.Parse("1. ? 5, 4");

            // Assert
            Assert.AreEqual(InstructionType.Branch, instructions[0].Type);
            Assert.AreEqual(5, instructions[0].NextLineIfMarked);
            Assert.AreEqual(4, instructions[0].NextLineIfEmpty);
        }

        [TestMethod]
        public void Parse_UnknownCommand_ThrowsException()
        {
            // Arrange
            ProgramParser parser = new ProgramParser();

            // Act and Assert
            Assert.ThrowsException<FormatException>(() => parser.Parse("1. A"));
        }
    }
}