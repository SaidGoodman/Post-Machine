using Microsoft.VisualStudio.TestTools.UnitTesting;
using PostMachineApp.Domain;
using PostMachineApp.Services;
using System;
using System.IO;

namespace PostMachineTests
{
    [TestClass]
    public class JsonProjectStorageTests
    {
        [TestMethod]
        public void SaveAndLoad_Project_ReturnsSameMainData()
        {
            // Arrange
            IProjectStorage storage = new JsonProjectStorage();

            string path = Path.Combine(
                Path.GetTempPath(),
                Guid.NewGuid() + ".pmp"
            );

            PostMachineProject project = new PostMachineProject
            {
                TaskText = "Тестовая задача",
                Alphabet = MachineAlphabet.Ternary,
                ViewMode = TapeViewMode.BinaryCode,
                HeadPosition = 5
            };

            project.Cells.Add(new TapeCellData
            {
                Position = 2,
                Symbol = TapeSymbol.One
            });

            project.Cells.Add(new TapeCellData
            {
                Position = 3,
                Symbol = TapeSymbol.Zero
            });

            project.ProgramRows.Add(new ProgramRowData
            {
                Command = "1",
                Transition = "2",
                Comment = "Запись единицы"
            });

            try
            {
                // Act
                storage.Save(path, project);
                PostMachineProject loadedProject = storage.Load(path);

                // Assert
                Assert.AreEqual(project.TaskText, loadedProject.TaskText);
                Assert.AreEqual(project.Alphabet, loadedProject.Alphabet);
                Assert.AreEqual(project.ViewMode, loadedProject.ViewMode);
                Assert.AreEqual(project.HeadPosition, loadedProject.HeadPosition);
                Assert.AreEqual(2, loadedProject.Cells.Count);
                Assert.AreEqual(1, loadedProject.ProgramRows.Count);
            }
            finally
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
        }

        [TestMethod]
        public void Load_MissingFile_ThrowsFileNotFoundException()
        {
            // Arrange
            IProjectStorage storage = new JsonProjectStorage();

            string path = Path.Combine(
                Path.GetTempPath(),
                Guid.NewGuid() + ".pmp"
            );

            // Act and Assert
            Assert.ThrowsException<FileNotFoundException>(() => storage.Load(path));
        }

        [TestMethod]
        public void Save_NullProject_ThrowsArgumentNullException()
        {
            // Arrange
            IProjectStorage storage = new JsonProjectStorage();

            string path = Path.Combine(
                Path.GetTempPath(),
                Guid.NewGuid() + ".pmp"
            );

            // Act and Assert
            Assert.ThrowsException<ArgumentNullException>(() => storage.Save(path, null!));
        }
    }
}