using Microsoft.VisualStudio.TestTools.UnitTesting;
using PostMachineApp.Domain;
using PostMachineApp.Services;
using System.Collections.Generic;

namespace PostMachineTests
{
    [TestClass]
    public class ProjectMapperTests
    {
        [TestMethod]
        public void CreateProject_FromTapeAndRows_FillsMainProperties()
        {
            // Arrange
            Tape tape = new Tape();
            tape.SetCell(3, TapeSymbol.One);
            tape.SetCell(5, TapeSymbol.Zero);
            tape.SetHeadPosition(3);

            List<ProgramRowData> rows = new List<ProgramRowData>
            {
                new ProgramRowData
                {
                    Command = "1",
                    Transition = "2",
                    Comment = "Записать единицу"
                },
                new ProgramRowData
                {
                    Command = "Stop",
                    Transition = "",
                    Comment = "Остановить программу"
                }
            };

            ProjectMapper mapper = new ProjectMapper();

            // Act
            PostMachineProject project = mapper.CreateProject(
                "Тестовая задача",
                MachineAlphabet.Ternary,
                TapeViewMode.BinaryCode,
                tape,
                rows
            );

            // Assert
            Assert.AreEqual("Тестовая задача", project.TaskText);
            Assert.AreEqual(MachineAlphabet.Ternary, project.Alphabet);
            Assert.AreEqual(TapeViewMode.BinaryCode, project.ViewMode);
            Assert.AreEqual(3, project.HeadPosition);
            Assert.AreEqual(2, project.Cells.Count);
            Assert.AreEqual(2, project.ProgramRows.Count);
        }

        [TestMethod]
        public void CreateTapeCells_FromProject_ReturnsDictionary()
        {
            // Arrange
            PostMachineProject project = new PostMachineProject();

            project.Cells.Add(new TapeCellData
            {
                Position = 1,
                Symbol = TapeSymbol.One
            });

            project.Cells.Add(new TapeCellData
            {
                Position = 2,
                Symbol = TapeSymbol.Zero
            });

            ProjectMapper mapper = new ProjectMapper();

            // Act
            Dictionary<int, TapeSymbol> cells = mapper.CreateTapeCells(project);

            // Assert
            Assert.AreEqual(TapeSymbol.One, cells[1]);
            Assert.AreEqual(TapeSymbol.Zero, cells[2]);
        }

        [TestMethod]
        public void CreateProgramRows_FromProject_ReturnsRowsCopy()
        {
            // Arrange
            PostMachineProject project = new PostMachineProject();

            project.ProgramRows.Add(new ProgramRowData
            {
                Command = "?",
                Transition = "2, 3",
                Comment = "Проверка ячейки"
            });

            ProjectMapper mapper = new ProjectMapper();

            // Act
            List<ProgramRowData> rows = mapper.CreateProgramRows(project);

            // Assert
            Assert.AreEqual(1, rows.Count);
            Assert.AreEqual("?", rows[0].Command);
            Assert.AreEqual("2, 3", rows[0].Transition);
            Assert.AreEqual("Проверка ячейки", rows[0].Comment);
        }
    }
}