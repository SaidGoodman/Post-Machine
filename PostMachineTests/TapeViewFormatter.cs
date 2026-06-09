using Microsoft.VisualStudio.TestTools.UnitTesting;
using PostMachineApp.Domain;
using PostMachineApp.Services;

namespace PostMachineTests
{
    [TestClass]
    public class TapeViewFormatterTests
    {
        [TestMethod]
        public void FormatSymbol_BinaryDotsMode_MarkedCellReturnsStar()
        {
            TapeViewFormatter formatter = new TapeViewFormatter();

            string result = formatter.FormatSymbol(
                TapeSymbol.One,
                MachineAlphabet.Binary,
                TapeViewMode.Dots
            );

            Assert.AreEqual("*", result);
        }

        [TestMethod]
        public void FormatSymbol_BinaryCodeMode_EmptyCellReturnsZero()
        {
            TapeViewFormatter formatter = new TapeViewFormatter();

            string result = formatter.FormatSymbol(
                TapeSymbol.Empty,
                MachineAlphabet.Binary,
                TapeViewMode.BinaryCode
            );

            Assert.AreEqual("0", result);
        }

        [TestMethod]
        public void FormatSymbol_TernaryMode_ZeroSymbolReturnsZero()
        {
            TapeViewFormatter formatter = new TapeViewFormatter();

            string result = formatter.FormatSymbol(
                TapeSymbol.Zero,
                MachineAlphabet.Ternary,
                TapeViewMode.Dots
            );

            Assert.AreEqual("0", result);
        }

        [TestMethod]
        public void GetNextSymbol_BinaryMode_EmptyBecomesOne()
        {
            TapeViewFormatter formatter = new TapeViewFormatter();

            TapeSymbol result = formatter.GetNextSymbol(
                TapeSymbol.Empty,
                MachineAlphabet.Binary
            );

            Assert.AreEqual(TapeSymbol.One, result);
        }

        [TestMethod]
        public void GetNextSymbol_TernaryMode_ZeroBecomesOne()
        {
            TapeViewFormatter formatter = new TapeViewFormatter();

            TapeSymbol result = formatter.GetNextSymbol(
                TapeSymbol.Zero,
                MachineAlphabet.Ternary
            );

            Assert.AreEqual(TapeSymbol.One, result);
        }

        [TestMethod]
        public void FormatPosition_PositivePosition_ReturnsPlusPrefix()
        {
            TapeViewFormatter formatter = new TapeViewFormatter();

            string result = formatter.FormatPosition(5);

            Assert.AreEqual("+5", result);
        }
    }
}