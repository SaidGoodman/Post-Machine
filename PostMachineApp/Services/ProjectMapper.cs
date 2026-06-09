using System;
using System.Collections.Generic;
using System.Linq;
using PostMachineApp.Domain;

namespace PostMachineApp.Services
{
    public class ProjectMapper
    {
        public PostMachineProject CreateProject(
            string taskText,
            MachineAlphabet alphabet,
            TapeViewMode viewMode,
            Tape tape,
            IEnumerable<ProgramRowData> programRows)
        {
            if (tape == null)
                throw new ArgumentNullException(nameof(tape));

            if (programRows == null)
                throw new ArgumentNullException(nameof(programRows));

            PostMachineProject project = new PostMachineProject
            {
                TaskText = taskText ?? string.Empty,
                Alphabet = alphabet,
                ViewMode = viewMode,
                HeadPosition = tape.HeadPosition
            };

            foreach (var cell in tape.GetCellsCopy())
            {
                project.Cells.Add(new TapeCellData
                {
                    Position = cell.Key,
                    Symbol = cell.Value
                });
            }

            foreach (ProgramRowData row in programRows)
            {
                project.ProgramRows.Add(new ProgramRowData
                {
                    Command = row.Command,
                    Transition = row.Transition,
                    Comment = row.Comment
                });
            }

            return project;
        }

        public Dictionary<int, TapeSymbol> CreateTapeCells(PostMachineProject project)
        {
            if (project == null)
                throw new ArgumentNullException(nameof(project));

            return project.Cells
                .GroupBy(cell => cell.Position)
                .ToDictionary(
                    group => group.Key,
                    group => group.Last().Symbol
                );
        }

        public List<ProgramRowData> CreateProgramRows(PostMachineProject project)
        {
            if (project == null)
                throw new ArgumentNullException(nameof(project));

            return project.ProgramRows
                .Select(row => new ProgramRowData
                {
                    Command = row.Command,
                    Transition = row.Transition,
                    Comment = row.Comment
                })
                .ToList();
        }
    }
}