using Microsoft.VisualStudio.TestTools.UnitTesting;
using PostMachineApp.Domain;
using PostMachineApp.Services;

namespace PostMachineTests
{
    [TestClass]
    public class ProgramValidatorTests
    {
        [TestMethod]
        public void Validate_CorrectProgram_ReturnsValidResult()
        {
            // Arrange
            ProgramParser parser = new ProgramParser();
            ProgramValidator validator = new ProgramValidator();

            string text =
                "1. 1\r\n" +
                "2. Stop";

            List<Instruction> instructions = parser.Parse(text);

            // Act
            ValidationResult result = validator.Validate(instructions);

            // Assert
            Assert.IsTrue(result.IsValid);
        }

        [TestMethod]
        public void Validate_EmptyProgram_ReturnsInvalidResult()
        {
            // Arrange
            ProgramValidator validator = new ProgramValidator();
            List<Instruction> instructions = new List<Instruction>();

            // Act
            ValidationResult result = validator.Validate(instructions);

            // Assert
            Assert.IsFalse(result.IsValid);
        }

        [TestMethod]
        public void Validate_ProgramWithoutFirstLine_ReturnsInvalidResult()
        {
            // Arrange
            ProgramValidator validator = new ProgramValidator();

            List<Instruction> instructions = new List<Instruction>
            {
                new Instruction(2, InstructionType.Stop)
            };

            // Act
            ValidationResult result = validator.Validate(instructions);

            // Assert
            Assert.IsFalse(result.IsValid);
        }

        [TestMethod]
        public void Validate_TransitionToMissingLine_ReturnsInvalidResult()
        {
            // Arrange
            ProgramParser parser = new ProgramParser();
            ProgramValidator validator = new ProgramValidator();

            string text =
                "1. > 5\r\n" +
                "2. Stop";

            List<Instruction> instructions = parser.Parse(text);

            // Act
            ValidationResult result = validator.Validate(instructions);

            // Assert
            Assert.IsFalse(result.IsValid);
        }

        [TestMethod]
        public void Validate_TransitionToZero_ReturnsValidResult()
        {
            // Arrange
            ProgramParser parser = new ProgramParser();
            ProgramValidator validator = new ProgramValidator();

            string text = "1. > 0";

            List<Instruction> instructions = parser.Parse(text);

            // Act
            ValidationResult result = validator.Validate(instructions);

            // Assert
            Assert.IsTrue(result.IsValid);
        }
    }
}