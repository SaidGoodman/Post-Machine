using Microsoft.VisualStudio.TestTools.UnitTesting;
using PostMachineApp.Domain;

namespace PostMachineTests
{
    [TestClass]
    public class TapeTests
    {
        [TestMethod]
        public void WriteMark_OnEmptyCell_CellBecomesMarked()
        {
            // Arrange
            Tape tape = new Tape();

            // Act
            tape.WriteMark();

            // Assert
            Assert.IsTrue(tape.IsMarked());
        }

        [TestMethod]
        public void EraseMark_OnMarkedCell_CellBecomesEmpty()
        {
            // Arrange
            Tape tape = new Tape();
            tape.WriteMark();

            // Act
            tape.EraseMark();

            // Assert
            Assert.IsFalse(tape.IsMarked());
        }

        [TestMethod]
        public void MoveRight_IncreasesHeadPosition()
        {
            // Arrange
            Tape tape = new Tape();

            // Act
            tape.MoveRight();

            // Assert
            Assert.AreEqual(1, tape.HeadPosition);
        }

        [TestMethod]
        public void MoveLeft_DecreasesHeadPosition()
        {
            // Arrange
            Tape tape = new Tape();

            // Act
            tape.MoveLeft();

            // Assert
            Assert.AreEqual(-1, tape.HeadPosition);
        }

        [TestMethod]
        public void WriteMark_OnMarkedCell_ThrowsException()
        {
            // Arrange
            Tape tape = new Tape();
            tape.WriteMark();

            // Act and Assert
            Assert.ThrowsException<InvalidOperationException>(() => tape.WriteMark());
        }

        [TestMethod]
        public void EraseMark_OnEmptyCell_ThrowsException()
        {
            // Arrange
            Tape tape = new Tape();

            // Act and Assert
            Assert.ThrowsException<InvalidOperationException>(() => tape.EraseMark());
        }
    }
}