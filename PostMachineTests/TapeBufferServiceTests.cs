using Microsoft.VisualStudio.TestTools.UnitTesting;
using PostMachineApp.Domain;
using PostMachineApp.Services;
using System;

namespace PostMachineTests
{
    [TestClass]
    public class TapeBufferServiceTests
    {
        [TestMethod]
        public void SaveAndRestore_ReturnsTapeToSavedState()
        {
            // Arrange
            Tape tape = new Tape();
            tape.SetCell(2, TapeSymbol.One);
            tape.SetCell(5, TapeSymbol.Zero);
            tape.SetHeadPosition(2);

            TapeBufferService bufferService = new TapeBufferService();

            // Act
            bufferService.Save(tape);

            tape.Clear();
            tape.SetHeadPosition(-3);

            bufferService.Restore(tape);

            // Assert
            Assert.AreEqual(TapeSymbol.One, tape.GetCell(2));
            Assert.AreEqual(TapeSymbol.Zero, tape.GetCell(5));
            Assert.AreEqual(2, tape.HeadPosition);
        }

        [TestMethod]
        public void Restore_WithoutSavedState_ThrowsException()
        {
            // Arrange
            Tape tape = new Tape();
            TapeBufferService bufferService = new TapeBufferService();

            // Act and Assert
            Assert.ThrowsException<InvalidOperationException>(() => bufferService.Restore(tape));
        }

        [TestMethod]
        public void Save_SetsHasSavedStateToTrue()
        {
            // Arrange
            Tape tape = new Tape();
            TapeBufferService bufferService = new TapeBufferService();

            // Act
            bufferService.Save(tape);

            // Assert
            Assert.IsTrue(bufferService.HasSavedState);
        }
    }
}