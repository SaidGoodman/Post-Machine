using Microsoft.VisualStudio.TestTools.UnitTesting;
using PostMachineApp.Domain;
using PostMachineApp.Services;
using System.Linq;

namespace PostMachineTests
{
    [TestClass]
    public class CommandCatalogTests
    {
        [TestMethod]
        public void GetCommands_BinaryAlphabet_DoesNotContainX()
        {
            CommandCatalog catalog = new CommandCatalog();

            string[] commands = catalog.GetCommands(MachineAlphabet.Binary);

            Assert.IsFalse(commands.Contains("X"));
        }

        [TestMethod]
        public void GetCommands_TernaryAlphabet_ContainsX()
        {
            CommandCatalog catalog = new CommandCatalog();

            string[] commands = catalog.GetCommands(MachineAlphabet.Ternary);

            Assert.IsTrue(commands.Contains("X"));
        }

        [TestMethod]
        public void IsCommandAllowed_BinaryAlphabet_XReturnsFalse()
        {
            CommandCatalog catalog = new CommandCatalog();

            bool result = catalog.IsCommandAllowed("X", MachineAlphabet.Binary);

            Assert.IsFalse(result);
        }

        [TestMethod]
        public void IsCommandAllowed_TernaryAlphabet_XReturnsTrue()
        {
            CommandCatalog catalog = new CommandCatalog();

            bool result = catalog.IsCommandAllowed("X", MachineAlphabet.Ternary);

            Assert.IsTrue(result);
        }

        [TestMethod]
        public void IsCommandAllowed_EmptyCommand_ReturnsTrue()
        {
            CommandCatalog catalog = new CommandCatalog();

            bool result = catalog.IsCommandAllowed("", MachineAlphabet.Binary);

            Assert.IsTrue(result);
        }
    }
}