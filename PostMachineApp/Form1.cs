using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PostMachineApp.Domain;
using PostMachineApp.Services;

namespace PostMachineApp
{
    public partial class Form1 : Form
    {
        private readonly PostMachine machine = new PostMachine();
        private readonly ProgramValidator validator = new ProgramValidator();
        private readonly ProgramParser programParser = new ProgramParser();
        private readonly TapeBufferService tapeBufferService = new TapeBufferService();
        private readonly TapeViewFormatter tapeViewFormatter = new TapeViewFormatter();
        private readonly IProjectStorage projectStorage = new JsonProjectStorage();
        private readonly ProjectMapper projectMapper = new ProjectMapper();
        private readonly HelpService helpService = new HelpService();
        private readonly CommandCatalog commandCatalog = new CommandCatalog();
        private readonly System.Windows.Forms.Timer executionTimer = new System.Windows.Forms.Timer();

        private MenuStrip menuStrip = null!;
        private TextBox taskTextBox = null!;
        private TableLayoutPanel tapePanel = null!;
        private DataGridView programGrid = null!;
        private NumericUpDown headPositionInput = null!;
        private Label statusLabel = null!;

        private ToolTip toolTip = null!;
        private HelpProvider helpProvider = null!;
        private ContextMenuStrip commandContextMenu = null!;

        private ToolStripMenuItem binaryAlphabetItem = null!;
        private ToolStripMenuItem ternaryAlphabetItem = null!;
        private ToolStripMenuItem dotsViewItem = null!;
        private ToolStripMenuItem checksViewItem = null!;
        private ToolStripMenuItem binaryCodeViewItem = null!;
        private ToolStripMenuItem slowSpeedItem = null!;
        private ToolStripMenuItem normalSpeedItem = null!;
        private ToolStripMenuItem fastSpeedItem = null!;

        private Dictionary<int, TapeSymbol> initialTape = new Dictionary<int, TapeSymbol>();

        private int initialHeadPosition;
        private int contextMenuRowIndex = -1;
        private int tapeViewStart = -10;

        private bool isProgramLoaded;
        private bool isLoadingGrid;
        private bool isErrorMessageShown;

        private MachineAlphabet alphabet = MachineAlphabet.Binary;
        private TapeViewMode viewMode = TapeViewMode.Dots;

        public Form1()
        {
            InitializeComponent();

            BuildInterface();
            ConfigureTimer();
            ConfigureHelpSystem();
            FillDefaultProgram();
            StoreTapeToBuffer(false);
            UpdateTapeView();
            UpdateStatus();
            UpdateMenuChecks();
        }

        private void BuildInterface()
        {
            Text = "Эмулятор Машины Поста";
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(1150, 780);
            Size = new Size(1250, 820);
            KeyPreview = true;

            Controls.Clear();

            TableLayoutPanel rootLayout = new TableLayoutPanel();
            rootLayout.Dock = DockStyle.Fill;
            rootLayout.ColumnCount = 1;
            rootLayout.RowCount = 2;
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            Controls.Add(rootLayout);

            BuildMenu();
            rootLayout.Controls.Add(menuStrip, 0, 0);

            TableLayoutPanel mainLayout = new TableLayoutPanel();
            mainLayout.Dock = DockStyle.Fill;
            mainLayout.ColumnCount = 1;
            mainLayout.RowCount = 6;
            mainLayout.Padding = new Padding(10);

            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 105));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 100));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 150));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 65));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));

            rootLayout.Controls.Add(mainLayout, 0, 1);

            GroupBox settingsGroup = new GroupBox();
            settingsGroup.Text = "Начальное состояние";
            settingsGroup.Dock = DockStyle.Fill;

            TableLayoutPanel settingsOuterLayout = new TableLayoutPanel();
            settingsOuterLayout.Dock = DockStyle.Fill;
            settingsOuterLayout.RowCount = 3;
            settingsOuterLayout.ColumnCount = 1;
            settingsOuterLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            settingsOuterLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 55));
            settingsOuterLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

            FlowLayoutPanel settingsPanel = new FlowLayoutPanel();
            settingsPanel.Dock = DockStyle.Fill;
            settingsPanel.WrapContents = false;
            settingsPanel.FlowDirection = FlowDirection.LeftToRight;
            settingsPanel.Padding = new Padding(10, 2, 10, 0);

            Label lblHead = new Label();
            lblHead.Text = "Позиция каретки:";
            lblHead.AutoSize = true;
            lblHead.Margin = new Padding(3, 10, 3, 3);

            headPositionInput = new NumericUpDown();
            headPositionInput.Minimum = -1000000;
            headPositionInput.Maximum = 1000000;
            headPositionInput.Value = 0;
            headPositionInput.Width = 90;
            headPositionInput.Margin = new Padding(3, 7, 3, 3);

            Button btnSetHead = CreateControlButton("Установить", BtnSetHead_Click);
            Button btnClearTape = CreateControlButton("Очистить ленту", BtnClearTape_Click);

            Label hint = new Label();
            hint.Text = "Метки на ленте изменяются щелчком по клетке.";
            hint.AutoSize = true;
            hint.Margin = new Padding(20, 10, 3, 3);

            settingsPanel.Controls.Add(lblHead);
            settingsPanel.Controls.Add(headPositionInput);
            settingsPanel.Controls.Add(btnSetHead);
            settingsPanel.Controls.Add(btnClearTape);
            settingsPanel.Controls.Add(hint);

            settingsOuterLayout.Controls.Add(settingsPanel, 0, 1);
            settingsGroup.Controls.Add(settingsOuterLayout);
            mainLayout.Controls.Add(settingsGroup, 0, 0);

            GroupBox taskGroup = new GroupBox();
            taskGroup.Text = "Условие задачи";
            taskGroup.Dock = DockStyle.Fill;

            taskTextBox = new TextBox();
            taskTextBox.Dock = DockStyle.Fill;
            taskTextBox.Multiline = true;
            taskTextBox.ScrollBars = ScrollBars.Vertical;
            taskTextBox.Text = "Введите условие задачи для Машины Поста.";

            taskGroup.Controls.Add(taskTextBox);
            mainLayout.Controls.Add(taskGroup, 0, 1);

            GroupBox tapeGroup = new GroupBox();
            tapeGroup.Text = "Лента Машины Поста";
            tapeGroup.Dock = DockStyle.Fill;

            tapePanel = new TableLayoutPanel();
            tapePanel.Dock = DockStyle.Fill;
            tapePanel.RowCount = 3;
            tapePanel.ColumnCount = 23;
            tapePanel.Padding = new Padding(10);
            tapePanel.AutoScroll = true;

            tapePanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 25));
            tapePanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 65));
            tapePanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 35));

            tapeGroup.Controls.Add(tapePanel);
            mainLayout.Controls.Add(tapeGroup, 0, 2);

            GroupBox programGroup = new GroupBox();
            programGroup.Text = "Программа Машины Поста";
            programGroup.Dock = DockStyle.Fill;

            TableLayoutPanel programLayout = new TableLayoutPanel();
            programLayout.Dock = DockStyle.Fill;
            programLayout.ColumnCount = 2;
            programLayout.RowCount = 1;
            programLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 45));
            programLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            FlowLayoutPanel rowButtonPanel = new FlowLayoutPanel();
            rowButtonPanel.Dock = DockStyle.Fill;
            rowButtonPanel.FlowDirection = FlowDirection.TopDown;
            rowButtonPanel.WrapContents = false;
            rowButtonPanel.Padding = new Padding(4, 25, 4, 4);

            Button btnAddRow = CreateProgramRowButton("+", BtnAddRow_Click);
            Button btnDeleteRow = CreateProgramRowButton("-", BtnDeleteRow_Click);

            rowButtonPanel.Controls.Add(btnAddRow);
            rowButtonPanel.Controls.Add(btnDeleteRow);

            programGrid = new DataGridView();
            programGrid.Dock = DockStyle.Fill;
            programGrid.AllowUserToAddRows = false;
            programGrid.AllowUserToDeleteRows = false;
            programGrid.RowHeadersVisible = false;
            programGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            programGrid.SelectionMode = DataGridViewSelectionMode.CellSelect;
            programGrid.Font = new Font("Consolas", 11);
            programGrid.MultiSelect = false;

            DataGridViewTextBoxColumn numberColumn = new DataGridViewTextBoxColumn();
            numberColumn.Name = "NumberColumn";
            numberColumn.HeaderText = "N";
            numberColumn.ReadOnly = true;
            numberColumn.FillWeight = 10;

            DataGridViewComboBoxColumn commandColumn = new DataGridViewComboBoxColumn();
            commandColumn.Name = "CommandColumn";
            commandColumn.HeaderText = "Команда";
            commandColumn.Items.AddRange(GetCommandsForCurrentAlphabet());
            commandColumn.FillWeight = 20;
            commandColumn.FlatStyle = FlatStyle.Popup;

            DataGridViewTextBoxColumn transitionColumn = new DataGridViewTextBoxColumn();
            transitionColumn.Name = "TransitionColumn";
            transitionColumn.HeaderText = "Переход";
            transitionColumn.FillWeight = 25;

            DataGridViewTextBoxColumn commentColumn = new DataGridViewTextBoxColumn();
            commentColumn.Name = "CommentColumn";
            commentColumn.HeaderText = "Комментарий";
            commentColumn.FillWeight = 55;

            programGrid.Columns.Add(numberColumn);
            programGrid.Columns.Add(commandColumn);
            programGrid.Columns.Add(transitionColumn);
            programGrid.Columns.Add(commentColumn);

            programGrid.CellValueChanged += ProgramGrid_CellValueChanged;
            programGrid.CurrentCellDirtyStateChanged += ProgramGrid_CurrentCellDirtyStateChanged;
            programGrid.CellMouseDown += ProgramGrid_CellMouseDown;
            programGrid.DataError += ProgramGrid_DataError;

            BuildCommandContextMenu();

            programLayout.Controls.Add(rowButtonPanel, 0, 0);
            programLayout.Controls.Add(programGrid, 1, 0);
            programGroup.Controls.Add(programLayout);

            mainLayout.Controls.Add(programGroup, 0, 3);

            FlowLayoutPanel buttonPanel = new FlowLayoutPanel();
            buttonPanel.Dock = DockStyle.Fill;
            buttonPanel.Padding = new Padding(5);
            buttonPanel.WrapContents = false;

            buttonPanel.Controls.Add(CreateControlButton("Проверить и загрузить", BtnPrepare_Click));
            buttonPanel.Controls.Add(CreateControlButton("Шаг F8", BtnStep_Click));
            buttonPanel.Controls.Add(CreateControlButton("Запуск F9", BtnRun_Click));
            buttonPanel.Controls.Add(CreateControlButton("Пауза Esc", BtnPause_Click));
            buttonPanel.Controls.Add(CreateControlButton("Сброс", BtnReset_Click));
            buttonPanel.Controls.Add(CreateControlButton("Справка F1", BtnHelp_Click));

            mainLayout.Controls.Add(buttonPanel, 0, 4);

            statusLabel = new Label();
            statusLabel.Dock = DockStyle.Fill;
            statusLabel.TextAlign = ContentAlignment.MiddleLeft;
            statusLabel.BorderStyle = BorderStyle.FixedSingle;
            statusLabel.Padding = new Padding(10, 0, 0, 0);

            mainLayout.Controls.Add(statusLabel, 0, 5);
        }

        private void BuildMenu()
        {
            menuStrip = new MenuStrip();
            menuStrip.Dock = DockStyle.Fill;

            ToolStripMenuItem fileMenu = new ToolStripMenuItem("Файл");
            fileMenu.DropDownItems.Add(CreateMenuItem("Открыть задачу", Keys.Control | Keys.O, OpenProject_Click));
            fileMenu.DropDownItems.Add(CreateMenuItem("Сохранить задачу", Keys.Control | Keys.S, SaveProject_Click));
            fileMenu.DropDownItems.Add(new ToolStripSeparator());
            fileMenu.DropDownItems.Add(CreateMenuItem("Выход", Keys.None, Exit_Click));

            ToolStripMenuItem tapeMenu = new ToolStripMenuItem("Лента");
            tapeMenu.DropDownItems.Add(CreateMenuItem("Запомнить состояние", Keys.None, StoreTape_Click));
            tapeMenu.DropDownItems.Add(CreateMenuItem("Восстановить из буфера", Keys.None, RestoreTape_Click));
            tapeMenu.DropDownItems.Add(new ToolStripSeparator());
            tapeMenu.DropDownItems.Add(CreateMenuItem("Очистить ленту", Keys.None, ClearTape_Click));

            ToolStripMenuItem alphabetMenu = new ToolStripMenuItem("Алфавит");
            binaryAlphabetItem = new ToolStripMenuItem("Двоичный", null, BinaryAlphabet_Click);
            ternaryAlphabetItem = new ToolStripMenuItem("Троичный", null, TernaryAlphabet_Click);
            alphabetMenu.DropDownItems.Add(binaryAlphabetItem);
            alphabetMenu.DropDownItems.Add(ternaryAlphabetItem);

            ToolStripMenuItem viewMenu = new ToolStripMenuItem("Вид");
            dotsViewItem = new ToolStripMenuItem("Точки", null, DotsView_Click);
            checksViewItem = new ToolStripMenuItem("Галочки", null, ChecksView_Click);
            binaryCodeViewItem = new ToolStripMenuItem("Двоичный код", null, BinaryCodeView_Click);
            viewMenu.DropDownItems.Add(dotsViewItem);
            viewMenu.DropDownItems.Add(checksViewItem);
            viewMenu.DropDownItems.Add(binaryCodeViewItem);

            ToolStripMenuItem executionMenu = new ToolStripMenuItem("Выполнение");
            executionMenu.DropDownItems.Add(CreateMenuItem("Проверить и загрузить", Keys.F5, BtnPrepare_Click));
            executionMenu.DropDownItems.Add(CreateMenuItem("Шаг", Keys.F8, BtnStep_Click));
            executionMenu.DropDownItems.Add(CreateMenuItem("Запуск", Keys.F9, BtnRun_Click));
            executionMenu.DropDownItems.Add(CreateMenuItem("Пауза", Keys.Escape, BtnPause_Click));
            executionMenu.DropDownItems.Add(CreateMenuItem("Сброс", Keys.Control | Keys.R, BtnReset_Click));

            ToolStripMenuItem speedMenu = new ToolStripMenuItem("Скорость");
            slowSpeedItem = new ToolStripMenuItem("Медленно", null, SlowSpeed_Click);
            normalSpeedItem = new ToolStripMenuItem("Нормально", null, NormalSpeed_Click);
            fastSpeedItem = new ToolStripMenuItem("Быстро", null, FastSpeed_Click);
            speedMenu.DropDownItems.Add(slowSpeedItem);
            speedMenu.DropDownItems.Add(normalSpeedItem);
            speedMenu.DropDownItems.Add(fastSpeedItem);

            ToolStripMenuItem helpMenu = new ToolStripMenuItem("Справка");
            helpMenu.DropDownItems.Add(CreateMenuItem("Содержание", Keys.F1, BtnHelp_Click));

            menuStrip.Items.Add(fileMenu);
            menuStrip.Items.Add(tapeMenu);
            menuStrip.Items.Add(alphabetMenu);
            menuStrip.Items.Add(viewMenu);
            menuStrip.Items.Add(executionMenu);
            menuStrip.Items.Add(speedMenu);
            menuStrip.Items.Add(helpMenu);

            MainMenuStrip = menuStrip;
        }

        private ToolStripMenuItem CreateMenuItem(string text, Keys shortcut, EventHandler handler)
        {
            ToolStripMenuItem item = new ToolStripMenuItem(text);
            item.Click += handler;

            if (shortcut != Keys.None && shortcut != Keys.Escape)
            {
                item.ShortcutKeys = shortcut;
            }

            if (shortcut == Keys.Escape)
            {
                item.ShortcutKeyDisplayString = "Esc";
            }

            return item;
        }

        private Button CreateControlButton(string text, EventHandler clickHandler)
        {
            Button button = new Button();
            button.Text = text;
            button.Width = 170;
            button.Height = 32;
            button.Margin = new Padding(4, 6, 4, 4);
            button.Click += clickHandler;

            return button;
        }

        private Button CreateProgramRowButton(string text, EventHandler clickHandler)
        {
            Button button = new Button();
            button.Text = text;
            button.Width = 32;
            button.Height = 32;
            button.Margin = new Padding(3);
            button.Click += clickHandler;

            return button;
        }

        private void ConfigureTimer()
        {
            executionTimer.Interval = 500;
            executionTimer.Tick += Timer_Tick;
        }

        private void ConfigureHelpSystem()
        {
            toolTip = new ToolTip();
            toolTip.Active = true;
            toolTip.AutomaticDelay = 500;

            helpProvider = new HelpProvider();
            helpProvider.HelpNamespace = helpService.GetHelpFilePath();

            KeyDown += Form1_KeyDown;

            toolTip.SetToolTip(headPositionInput, "Задает начальную позицию каретки на ленте.");
            toolTip.SetToolTip(tapePanel, "Щелкните по ячейке, чтобы изменить ее содержимое.");
            toolTip.SetToolTip(programGrid, "Введите команды Машины Поста.");
            toolTip.SetToolTip(statusLabel, "Здесь отображается текущее состояние выполнения программы.");

            headPositionInput.HelpRequested += NumHeadPosition_HelpRequested;
            tapePanel.HelpRequested += TapePanel_HelpRequested;
            programGrid.HelpRequested += ProgramGrid_HelpRequested;
        }

        private void FillDefaultProgram()
        {
            isLoadingGrid = true;

            programGrid.Rows.Clear();
            programGrid.Rows.Add("", "1", "", "ставим метку");
            programGrid.Rows.Add("", ">", "", "сдвиг вправо");
            programGrid.Rows.Add("", "1", "", "ставим метку");
            programGrid.Rows.Add("", ">", "", "сдвиг вправо");
            programGrid.Rows.Add("", "Stop", "", "остановка программы");

            isLoadingGrid = false;

            UpdateProgramNumbers();
        }

        private void BuildCommandContextMenu()
        {
            commandContextMenu = new ContextMenuStrip();
            UpdateCommandContextMenu();
        }

        private void UpdateCommandContextMenu()
        {
            if (commandContextMenu == null)
                return;

            commandContextMenu.Items.Clear();

            string[] commands = GetCommandsForCurrentAlphabet();

            foreach (string command in commands)
            {
                ToolStripMenuItem item = new ToolStripMenuItem(command);
                item.Click += CommandContextItem_Click;
                commandContextMenu.Items.Add(item);
            }
        }

        private void UpdateCommandColumnItems()
        {
            if (programGrid.Columns["CommandColumn"] is not DataGridViewComboBoxColumn commandColumn)
                return;

            foreach (DataGridViewRow row in programGrid.Rows)
            {
                string command = GetCellText(row, "CommandColumn");

                if (!commandCatalog.IsCommandAllowed(command, alphabet))
                {
                    row.Cells["CommandColumn"].Value = null;
                }
            }

            commandColumn.Items.Clear();
            commandColumn.Items.AddRange(commandCatalog.GetCommands(alphabet));

            isProgramLoaded = false;
        }

        private string[] GetCommandsForCurrentAlphabet()
        {
            return commandCatalog.GetCommands(alphabet);
        }

        private void CommandContextItem_Click(object? sender, EventArgs e)
        {
            if (sender is not ToolStripMenuItem item)
                return;

            if (contextMenuRowIndex < 0 || contextMenuRowIndex >= programGrid.Rows.Count)
                return;

            programGrid.Rows[contextMenuRowIndex].Cells["CommandColumn"].Value = item.Text;
            isProgramLoaded = false;
            UpdateProgramHighlight();
        }

        private void ProgramGrid_CellMouseDown(object? sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.Button != MouseButtons.Right)
                return;

            if (e.RowIndex < 0 || e.ColumnIndex < 0)
                return;

            if (programGrid.Columns[e.ColumnIndex].Name != "CommandColumn")
                return;

            programGrid.CurrentCell = programGrid.Rows[e.RowIndex].Cells[e.ColumnIndex];
            contextMenuRowIndex = e.RowIndex;

            UpdateCommandContextMenu();
            commandContextMenu.Show(Cursor.Position);
        }

        private void ProgramGrid_CurrentCellDirtyStateChanged(object? sender, EventArgs e)
        {
            if (programGrid.IsCurrentCellDirty)
                programGrid.CommitEdit(DataGridViewDataErrorContexts.Commit);
        }

        private void ProgramGrid_CellValueChanged(object? sender, DataGridViewCellEventArgs e)
        {
            if (isLoadingGrid)
                return;

            isProgramLoaded = false;
            UpdateProgramNumbers();
            UpdateProgramHighlight();
        }

        private int ReadHeadPositionFromInput()
        {
            string text = headPositionInput.Text.Trim();

            if (!int.TryParse(text, out int position))
            {
                position = (int)headPositionInput.Value;
            }

            if (position < headPositionInput.Minimum || position > headPositionInput.Maximum)
            {
                throw new InvalidOperationException("Позиция каретки выходит за допустимый диапазон.");
            }

            return position;
        }

        private void ProgramGrid_DataError(object? sender, DataGridViewDataErrorEventArgs e)
        {
            e.ThrowException = false;
        }

        private void BtnAddRow_Click(object? sender, EventArgs e)
        {
            int index = programGrid.CurrentCell?.RowIndex ?? programGrid.Rows.Count - 1;

            if (index < 0)
                index = programGrid.Rows.Count - 1;

            programGrid.Rows.Insert(index + 1, "", "", "", "");
            isProgramLoaded = false;

            UpdateProgramNumbers();
            UpdateProgramHighlight();
        }

        private void BtnDeleteRow_Click(object? sender, EventArgs e)
        {
            if (programGrid.Rows.Count == 0)
                return;

            int index = programGrid.CurrentCell?.RowIndex ?? programGrid.Rows.Count - 1;

            if (index < 0 || index >= programGrid.Rows.Count)
                return;

            programGrid.Rows.RemoveAt(index);
            isProgramLoaded = false;

            UpdateProgramNumbers();
            UpdateProgramHighlight();
        }

        private void UpdateProgramNumbers()
        {
            for (int i = 0; i < programGrid.Rows.Count; i++)
            {
                programGrid.Rows[i].Cells["NumberColumn"].Value = (i + 1).ToString();
            }
        }

        private void UpdateProgramHighlight()
        {
            for (int i = 0; i < programGrid.Rows.Count; i++)
            {
                DataGridViewRow row = programGrid.Rows[i];
                row.DefaultCellStyle.BackColor = Color.White;
                row.DefaultCellStyle.ForeColor = Color.Black;
            }

            if (!isProgramLoaded)
                return;

            int currentIndex = machine.CurrentLine - 1;

            if (currentIndex >= 0 && currentIndex < programGrid.Rows.Count)
            {
                programGrid.Rows[currentIndex].DefaultCellStyle.BackColor = Color.LightGreen;
            }
        }

        private void BtnSetHead_Click(object? sender, EventArgs e)
        {
            try
            {
                executionTimer.Stop();

                int position = ReadHeadPositionFromInput();

                machine.Tape.SetHeadPosition(position);
                CenterTapeOnHead();
                machine.Reset();

                isProgramLoaded = false;
                isErrorMessageShown = false;

                UpdateTapeView();
                UpdateStatus();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка ввода");
            }
        }

        private void BtnClearTape_Click(object? sender, EventArgs e)
        {
            ClearTape();
        }

        private void ClearTape_Click(object? sender, EventArgs e)
        {
            ClearTape();
        }

        private void ClearTape()
        {
            executionTimer.Stop();
            machine.Tape.Clear();
            CenterTapeOnHead();
            headPositionInput.Value = 0;
            machine.Reset();
            isProgramLoaded = false;
            isErrorMessageShown = false;

            UpdateTapeView();
            UpdateStatus();
        }

        private void BtnTapeViewLeft_Click(object? sender, EventArgs e)
        {
            tapeViewStart--;
            UpdateTapeView(false);
        }

        private void BtnTapeViewRight_Click(object? sender, EventArgs e)
        {
            tapeViewStart++;
            UpdateTapeView(false);
        }

        private void CenterTapeOnHead()
        {
            tapeViewStart = machine.Tape.HeadPosition - 10;
        }

        private void EnsureHeadVisible()
        {
            int head = machine.Tape.HeadPosition;

            if (head < tapeViewStart)
            {
                tapeViewStart = head;
            }
            else if (head > tapeViewStart + 20)
            {
                tapeViewStart = head - 20;
            }
        }

        private void BtnPrepare_Click(object? sender, EventArgs e)
        {
            PrepareExecution(true);
        }

        private void BtnStep_Click(object? sender, EventArgs e)
        {
            ExecuteStep();
        }

        private void BtnRun_Click(object? sender, EventArgs e)
        {
            if (!isProgramLoaded)
            {
                if (!PrepareExecution(false))
                    return;
            }

            executionTimer.Start();
            UpdateStatus();
        }

        private void BtnPause_Click(object? sender, EventArgs e)
        {
            executionTimer.Stop();
            UpdateStatus();
        }

        private void BtnReset_Click(object? sender, EventArgs e)
        {
            executionTimer.Stop();

            RestoreInitialState();
            machine.Reset();
            isProgramLoaded = true;

            UpdateTapeView();
            UpdateStatus();
        }

        private void Timer_Tick(object? sender, EventArgs e)
        {
            ExecuteStep();
        }

        private void ShowExecutionErrorOnce()
        {
            executionTimer.Stop();

            if (isErrorMessageShown)
                return;

            isErrorMessageShown = true;

            MessageBox.Show(machine.LastMessage, "Ошибка выполнения");
        }

        private void ExecuteStep()
        {
            if (machine.Status == ExecutionStatus.Error ||
                machine.Status == ExecutionStatus.Stopped)
            {
                executionTimer.Stop();
                return;
            }

            if (!isProgramLoaded)
            {
                if (!PrepareExecution(false))
                    return;
            }

            machine.Step();

            UpdateTapeView();
            UpdateStatus();

            if (machine.Status == ExecutionStatus.Error)
            {
                ShowExecutionErrorOnce();
                return;
            }

            if (machine.Status == ExecutionStatus.Stopped)
            {
                executionTimer.Stop();
            }
        }

        private bool PrepareExecution(bool showMessage)
        {
            try
            {
                List<Instruction> instructions = BuildProgramFromGrid();
                ValidationResult result = validator.Validate(instructions, alphabet);

                if (!result.IsValid)
                {
                    MessageBox.Show(result.GetMessage(), "Ошибки в программе");
                    return false;
                }

                machine.LoadProgram(instructions, alphabet);

                initialTape = machine.Tape.GetCellsCopy();
                initialHeadPosition = machine.Tape.HeadPosition;
                isProgramLoaded = true;
                isErrorMessageShown = false;

                UpdateStatus();

                if (showMessage)
                    MessageBox.Show("Программа проверена и загружена.", "Готово");

                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка подготовки");
                return false;
            }
        }

        private List<Instruction> BuildProgramFromGrid()
        {
            List<ProgramRowData> rows = BuildProgramRowsFromGrid();

            return programParser.ParseRows(rows, alphabet);
        }

        private List<ProgramRowData> BuildProgramRowsFromGrid()
        {
            List<ProgramRowData> rows = new List<ProgramRowData>();

            foreach (DataGridViewRow row in programGrid.Rows)
            {
                rows.Add(new ProgramRowData
                {
                    Command = GetCellText(row, "CommandColumn"),
                    Transition = GetCellText(row, "TransitionColumn"),
                    Comment = GetCellText(row, "CommentColumn")
                });
            }

            return rows;
        }

        private string GetCellText(DataGridViewRow row, string columnName)
        {
            object? value = row.Cells[columnName].Value;
            return value == null ? string.Empty : value.ToString()!.Trim();
        }

        private void RestoreInitialState()
        {
            machine.Tape.LoadCells(initialTape, initialHeadPosition);
            SetNumericHeadPosition(initialHeadPosition);
            CenterTapeOnHead();
        }

        private void StoreTape_Click(object? sender, EventArgs e)
        {
            StoreTapeToBuffer(true);
        }

        private void RestoreTape_Click(object? sender, EventArgs e)
        {
            try
            {
                executionTimer.Stop();

                tapeBufferService.Restore(machine.Tape);

                CenterTapeOnHead();
                SetNumericHeadPosition(machine.Tape.HeadPosition);

                machine.Reset();
                isProgramLoaded = false;
                isErrorMessageShown = false;

                UpdateTapeView();
                UpdateStatus();

                MessageBox.Show("Состояние ленты восстановлено из буфера.", "Лента");
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка восстановления ленты");
            }
        }

        private void StoreTapeToBuffer(bool showMessage)
        {
            tapeBufferService.Save(machine.Tape);

            if (showMessage)
                MessageBox.Show("Состояние ленты сохранено во внутренний буфер.", "Лента");
        }

        private void BinaryAlphabet_Click(object? sender, EventArgs e)
        {
            SetAlphabet(MachineAlphabet.Binary);
        }

        private void TernaryAlphabet_Click(object? sender, EventArgs e)
        {
            SetAlphabet(MachineAlphabet.Ternary);
        }

        private void SetAlphabet(MachineAlphabet newAlphabet)
        {
            executionTimer.Stop();
            alphabet = newAlphabet;

            if (alphabet == MachineAlphabet.Binary)
                RemoveZeroSymbolsFromTape();

            machine.Reset();
            isProgramLoaded = false;
            isErrorMessageShown = false;

            UpdateCommandColumnItems();
            UpdateCommandContextMenu();
            UpdateMenuChecks();
            UpdateTapeView();
            UpdateStatus();
        }

        private void RemoveZeroSymbolsFromTape()
        {
            Dictionary<int, TapeSymbol> cells = machine.Tape.GetCellsCopy();

            Dictionary<int, TapeSymbol> normalized = cells
                .Where(cell => cell.Value == TapeSymbol.One)
                .ToDictionary(cell => cell.Key, cell => cell.Value);

            machine.Tape.LoadCells(normalized, machine.Tape.HeadPosition);
        }

        private void DotsView_Click(object? sender, EventArgs e)
        {
            SetViewMode(TapeViewMode.Dots);
        }

        private void ChecksView_Click(object? sender, EventArgs e)
        {
            SetViewMode(TapeViewMode.Checks);
        }

        private void BinaryCodeView_Click(object? sender, EventArgs e)
        {
            SetViewMode(TapeViewMode.BinaryCode);
        }

        private void SetViewMode(TapeViewMode newViewMode)
        {
            viewMode = newViewMode;
            UpdateMenuChecks();
            UpdateTapeView();
        }

        private void SlowSpeed_Click(object? sender, EventArgs e)
        {
            SetSpeed(1000);
        }

        private void NormalSpeed_Click(object? sender, EventArgs e)
        {
            SetSpeed(500);
        }

        private void FastSpeed_Click(object? sender, EventArgs e)
        {
            SetSpeed(150);
        }

        private void SetSpeed(int interval)
        {
            executionTimer.Interval = interval;
            UpdateMenuChecks();
        }

        private void UpdateMenuChecks()
        {
            binaryAlphabetItem.Checked = alphabet == MachineAlphabet.Binary;
            ternaryAlphabetItem.Checked = alphabet == MachineAlphabet.Ternary;

            dotsViewItem.Checked = viewMode == TapeViewMode.Dots;
            checksViewItem.Checked = viewMode == TapeViewMode.Checks;
            binaryCodeViewItem.Checked = viewMode == TapeViewMode.BinaryCode;

            bool binaryMode = alphabet == MachineAlphabet.Binary;
            dotsViewItem.Enabled = binaryMode;
            checksViewItem.Enabled = binaryMode;
            binaryCodeViewItem.Enabled = binaryMode;

            slowSpeedItem.Checked = executionTimer.Interval == 1000;
            normalSpeedItem.Checked = executionTimer.Interval == 500;
            fastSpeedItem.Checked = executionTimer.Interval == 150;
        }

        private void UpdateTapeView(bool keepHeadVisible = true)
        {
            if (keepHeadVisible)
                EnsureHeadVisible();

            tapePanel.Controls.Clear();
            tapePanel.ColumnStyles.Clear();

            for (int i = 0; i < 23; i++)
            {
                if (i == 0 || i == 22)
                    tapePanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 45));
                else
                    tapePanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 50));
            }

            Button leftButton = new Button();
            leftButton.Text = "<";
            leftButton.Dock = DockStyle.Fill;
            leftButton.Margin = new Padding(2);
            leftButton.Click += BtnTapeViewLeft_Click;

            Button rightButton = new Button();
            rightButton.Text = ">";
            rightButton.Dock = DockStyle.Fill;
            rightButton.Margin = new Padding(2);
            rightButton.Click += BtnTapeViewRight_Click;

            tapePanel.Controls.Add(leftButton, 0, 1);
            tapePanel.Controls.Add(rightButton, 22, 1);

            int column = 1;
            int start = tapeViewStart;
            int end = tapeViewStart + 20;

            for (int position = start; position <= end; position++)
            {
                Label numberLabel = new Label();
                numberLabel.Text = tapeViewFormatter.FormatPosition(position);
                numberLabel.Dock = DockStyle.Fill;
                numberLabel.TextAlign = ContentAlignment.MiddleCenter;
                numberLabel.Font = new Font("Segoe UI", 9);

                Label cellLabel = new Label();
                cellLabel.Dock = DockStyle.Fill;
                cellLabel.TextAlign = ContentAlignment.MiddleCenter;
                cellLabel.BorderStyle = BorderStyle.FixedSingle;
                cellLabel.Font = new Font("Segoe UI", 24, FontStyle.Bold);
                cellLabel.Text = tapeViewFormatter.FormatSymbol(machine.Tape.GetCell(position), alphabet, viewMode);
                cellLabel.Tag = position;
                cellLabel.Cursor = Cursors.Hand;
                cellLabel.Click += CellLabel_Click;
                cellLabel.BackColor = position == machine.Tape.HeadPosition
                    ? Color.LightYellow
                    : Color.White;

                Label caretLabel = new Label();
                caretLabel.Dock = DockStyle.Fill;
                caretLabel.TextAlign = ContentAlignment.TopCenter;
                caretLabel.Font = new Font("Segoe UI", 18, FontStyle.Bold);
                caretLabel.Text = position == machine.Tape.HeadPosition ? "^" : "";

                tapePanel.Controls.Add(numberLabel, column, 0);
                tapePanel.Controls.Add(cellLabel, column, 1);
                tapePanel.Controls.Add(caretLabel, column, 2);

                column++;
            }

            SetNumericHeadPosition(machine.Tape.HeadPosition);
        }

        private void CellLabel_Click(object? sender, EventArgs e)
        {
            if (sender is not Label label || label.Tag is not int position)
                return;

            executionTimer.Stop();

            TapeSymbol current = machine.Tape.GetCell(position);
            TapeSymbol next = tapeViewFormatter.GetNextSymbol(current, alphabet);

            machine.Tape.SetCell(position, next);
            machine.Reset();
            isProgramLoaded = false;
            isErrorMessageShown = false;

            UpdateTapeView();
            UpdateStatus();
        }

        private void SetNumericHeadPosition(int position)
        {
            if (position < headPositionInput.Minimum || position > headPositionInput.Maximum)
                return;

            headPositionInput.Value = position;
        }

        private void SaveProject_Click(object? sender, EventArgs e)
        {
            SaveProject();
        }

        private void OpenProject_Click(object? sender, EventArgs e)
        {
            OpenProject();
        }

        private void SaveProject()
        {
            using SaveFileDialog dialog = new SaveFileDialog();
            dialog.Filter = "Задача Машины Поста (*.pmp)|*.pmp|JSON (*.json)|*.json|Все файлы (*.*)|*.*";
            dialog.FileName = "PostMachineTask.pmp";

            if (dialog.ShowDialog() != DialogResult.OK)
                return;

            try
            {
                PostMachineProject project = CreateProjectFromForm();
                projectStorage.Save(dialog.FileName, project);

                StoreTapeToBuffer(false);

                MessageBox.Show("Задача сохранена в файл.", "Сохранение");
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка сохранения");
            }
        }

        private void OpenProject()
        {
            using OpenFileDialog dialog = new OpenFileDialog();
            dialog.Filter = "Задача Машины Поста (*.pmp)|*.pmp|JSON (*.json)|*.json|Все файлы (*.*)|*.*";

            if (dialog.ShowDialog() != DialogResult.OK)
                return;

            try
            {
                PostMachineProject project = projectStorage.Load(dialog.FileName);
                LoadProjectToForm(project);

                StoreTapeToBuffer(false);

                MessageBox.Show("Задача загружена из файла.", "Открытие");
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка открытия");
            }
        }

        private PostMachineProject CreateProjectFromForm()
        {
            List<ProgramRowData> rows = BuildProgramRowsFromGrid();

            return projectMapper.CreateProject(
                taskTextBox.Text,
                alphabet,
                viewMode,
                machine.Tape,
                rows
            );
        }

        private void LoadProjectToForm(PostMachineProject project)
        {
            executionTimer.Stop();
            isLoadingGrid = true;

            taskTextBox.Text = project.TaskText;
            alphabet = project.Alphabet;
            viewMode = project.ViewMode;

            Dictionary<int, TapeSymbol> cells = projectMapper.CreateTapeCells(project);

            machine.Tape.LoadCells(cells, project.HeadPosition);
            CenterTapeOnHead();

            programGrid.Rows.Clear();

            foreach (ProgramRowData row in projectMapper.CreateProgramRows(project))
            {
                programGrid.Rows.Add("", row.Command, row.Transition, row.Comment);
            }

            isLoadingGrid = false;

            machine.Reset();
            isProgramLoaded = false;
            isErrorMessageShown = false;

            UpdateProgramNumbers();
            UpdateCommandContextMenu();
            UpdateMenuChecks();
            UpdateTapeView();
            UpdateStatus();
        }

        private void Exit_Click(object? sender, EventArgs e)
        {
            Close();
        }

        private void UpdateStatus()
        {
            string alphabetText = alphabet == MachineAlphabet.Binary ? "двоичный" : "троичный";

            statusLabel.Text =
                $"Алфавит: {alphabetText} | " +
                $"Статус: {machine.Status} | " +
                $"Текущая строка: {machine.CurrentLine} | " +
                $"Шаг: {machine.StepCount} | " +
                $"Позиция каретки: {machine.Tape.HeadPosition} | " +
                $"{machine.LastMessage}";

            UpdateProgramHighlight();
        }

        private void BtnHelp_Click(object? sender, EventArgs e)
        {
            helpService.OpenHelp(this, @"Help\index.html");
        }

        private void Form1_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F1)
            {
                helpService.OpenHelp(this, @"Help\index.html");
                e.Handled = true;
                return;
            }

            if (e.KeyCode == Keys.F8)
            {
                ExecuteStep();
                e.Handled = true;
                return;
            }

            if (e.KeyCode == Keys.F9)
            {
                BtnRun_Click(sender, e);
                e.Handled = true;
                return;
            }

            if (e.KeyCode == Keys.Escape)
            {
                BtnPause_Click(sender, e);
                e.Handled = true;
                return;
            }

            if (e.Control && e.KeyCode == Keys.R)
            {
                BtnReset_Click(sender, e);
                e.Handled = true;
                return;
            }

            if (e.Control && e.KeyCode == Keys.S)
            {
                SaveProject();
                e.Handled = true;
                return;
            }

            if (e.Control && e.KeyCode == Keys.O)
            {
                OpenProject();
                e.Handled = true;
            }
        }

        private void NumHeadPosition_HelpRequested(object? sender, HelpEventArgs hlpevent)
        {
            helpService.OpenHelp(this, @"Help\tape.html");
            hlpevent.Handled = true;
        }

        private void TapePanel_HelpRequested(object? sender, HelpEventArgs hlpevent)
        {
            helpService.OpenHelp(this, @"Help\tape.html");
            hlpevent.Handled = true;
        }

        private void ProgramGrid_HelpRequested(object? sender, HelpEventArgs hlpevent)
        {
            helpService.OpenHelp(this, @"Help\program.html");
            hlpevent.Handled = true;
        }
    }
}