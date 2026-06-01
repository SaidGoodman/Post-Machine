using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using PostMachineApp.Domain;
using PostMachineApp.Services;

namespace PostMachineApp
{
    public partial class Form1 : Form
    {
        private readonly PostMachine _machine = new PostMachine();
        private readonly ProgramValidator _validator = new ProgramValidator();
        private readonly System.Windows.Forms.Timer _timer = new System.Windows.Forms.Timer();

        private MenuStrip _menuStrip = null!;
        private TextBox _txtTask = null!;
        private TableLayoutPanel _tapePanel = null!;
        private DataGridView _programGrid = null!;
        private NumericUpDown _numHeadPosition = null!;
        private Label _lblStatus = null!;

        private ToolTip _toolTip = null!;
        private HelpProvider _helpProvider = null!;
        private ContextMenuStrip _commandContextMenu = null!;

        private ToolStripMenuItem _binaryAlphabetItem = null!;
        private ToolStripMenuItem _ternaryAlphabetItem = null!;
        private ToolStripMenuItem _dotsViewItem = null!;
        private ToolStripMenuItem _checksViewItem = null!;
        private ToolStripMenuItem _binaryCodeViewItem = null!;
        private ToolStripMenuItem _slowSpeedItem = null!;
        private ToolStripMenuItem _normalSpeedItem = null!;
        private ToolStripMenuItem _fastSpeedItem = null!;

        private Dictionary<int, TapeSymbol> _initialTape = new Dictionary<int, TapeSymbol>();
        private Dictionary<int, TapeSymbol> _tapeBuffer = new Dictionary<int, TapeSymbol>();

        private int _initialHeadPosition;
        private int _tapeBufferHeadPosition;
        private int _contextMenuRowIndex = -1;
        private int _tapeViewStart = -10;

        private bool _programLoaded;
        private bool _isLoadingGrid;
        private bool _errorMessageShown;

        private MachineAlphabet _alphabet = MachineAlphabet.Binary;
        private TapeViewMode _viewMode = TapeViewMode.Dots;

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
            rootLayout.Controls.Add(_menuStrip, 0, 0);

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

            _numHeadPosition = new NumericUpDown();
            _numHeadPosition.Minimum = -1000000;
            _numHeadPosition.Maximum = 1000000;
            _numHeadPosition.Value = 0;
            _numHeadPosition.Width = 90;
            _numHeadPosition.Margin = new Padding(3, 7, 3, 3);

            Button btnSetHead = CreateControlButton("Установить", BtnSetHead_Click);
            Button btnClearTape = CreateControlButton("Очистить ленту", BtnClearTape_Click);

            Label hint = new Label();
            hint.Text = "Метки на ленте изменяются щелчком по клетке.";
            hint.AutoSize = true;
            hint.Margin = new Padding(20, 10, 3, 3);

            settingsPanel.Controls.Add(lblHead);
            settingsPanel.Controls.Add(_numHeadPosition);
            settingsPanel.Controls.Add(btnSetHead);
            settingsPanel.Controls.Add(btnClearTape);
            settingsPanel.Controls.Add(hint);

            settingsOuterLayout.Controls.Add(settingsPanel, 0, 1);
            settingsGroup.Controls.Add(settingsOuterLayout);
            mainLayout.Controls.Add(settingsGroup, 0, 0);

            GroupBox taskGroup = new GroupBox();
            taskGroup.Text = "Условие задачи";
            taskGroup.Dock = DockStyle.Fill;

            _txtTask = new TextBox();
            _txtTask.Dock = DockStyle.Fill;
            _txtTask.Multiline = true;
            _txtTask.ScrollBars = ScrollBars.Vertical;
            _txtTask.Text = "Введите условие задачи для Машины Поста.";

            taskGroup.Controls.Add(_txtTask);
            mainLayout.Controls.Add(taskGroup, 0, 1);

            GroupBox tapeGroup = new GroupBox();
            tapeGroup.Text = "Лента Машины Поста";
            tapeGroup.Dock = DockStyle.Fill;

            _tapePanel = new TableLayoutPanel();
            _tapePanel.Dock = DockStyle.Fill;
            _tapePanel.RowCount = 3;
            _tapePanel.ColumnCount = 23;
            _tapePanel.Padding = new Padding(10);
            _tapePanel.AutoScroll = true;

            _tapePanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 25));
            _tapePanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 65));
            _tapePanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 35));

            tapeGroup.Controls.Add(_tapePanel);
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

            _programGrid = new DataGridView();
            _programGrid.Dock = DockStyle.Fill;
            _programGrid.AllowUserToAddRows = false;
            _programGrid.AllowUserToDeleteRows = false;
            _programGrid.RowHeadersVisible = false;
            _programGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            _programGrid.SelectionMode = DataGridViewSelectionMode.CellSelect;
            _programGrid.Font = new Font("Consolas", 11);
            _programGrid.MultiSelect = false;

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

            _programGrid.Columns.Add(numberColumn);
            _programGrid.Columns.Add(commandColumn);
            _programGrid.Columns.Add(transitionColumn);
            _programGrid.Columns.Add(commentColumn);

            _programGrid.CellValueChanged += ProgramGrid_CellValueChanged;
            _programGrid.CurrentCellDirtyStateChanged += ProgramGrid_CurrentCellDirtyStateChanged;
            _programGrid.CellMouseDown += ProgramGrid_CellMouseDown;
            _programGrid.DataError += ProgramGrid_DataError;

            BuildCommandContextMenu();

            programLayout.Controls.Add(rowButtonPanel, 0, 0);
            programLayout.Controls.Add(_programGrid, 1, 0);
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

            _lblStatus = new Label();
            _lblStatus.Dock = DockStyle.Fill;
            _lblStatus.TextAlign = ContentAlignment.MiddleLeft;
            _lblStatus.BorderStyle = BorderStyle.FixedSingle;
            _lblStatus.Padding = new Padding(10, 0, 0, 0);

            mainLayout.Controls.Add(_lblStatus, 0, 5);
        }

        private void BuildMenu()
        {
            _menuStrip = new MenuStrip();
            _menuStrip.Dock = DockStyle.Fill;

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
            _binaryAlphabetItem = new ToolStripMenuItem("Двоичный", null, BinaryAlphabet_Click);
            _ternaryAlphabetItem = new ToolStripMenuItem("Троичный", null, TernaryAlphabet_Click);
            alphabetMenu.DropDownItems.Add(_binaryAlphabetItem);
            alphabetMenu.DropDownItems.Add(_ternaryAlphabetItem);

            ToolStripMenuItem viewMenu = new ToolStripMenuItem("Вид");
            _dotsViewItem = new ToolStripMenuItem("Точки", null, DotsView_Click);
            _checksViewItem = new ToolStripMenuItem("Галочки", null, ChecksView_Click);
            _binaryCodeViewItem = new ToolStripMenuItem("Двоичный код", null, BinaryCodeView_Click);
            viewMenu.DropDownItems.Add(_dotsViewItem);
            viewMenu.DropDownItems.Add(_checksViewItem);
            viewMenu.DropDownItems.Add(_binaryCodeViewItem);

            ToolStripMenuItem executionMenu = new ToolStripMenuItem("Выполнение");
            executionMenu.DropDownItems.Add(CreateMenuItem("Проверить и загрузить", Keys.F5, BtnPrepare_Click));
            executionMenu.DropDownItems.Add(CreateMenuItem("Шаг", Keys.F8, BtnStep_Click));
            executionMenu.DropDownItems.Add(CreateMenuItem("Запуск", Keys.F9, BtnRun_Click));
            executionMenu.DropDownItems.Add(CreateMenuItem("Пауза", Keys.Escape, BtnPause_Click));
            executionMenu.DropDownItems.Add(CreateMenuItem("Сброс", Keys.Control | Keys.R, BtnReset_Click));

            ToolStripMenuItem speedMenu = new ToolStripMenuItem("Скорость");
            _slowSpeedItem = new ToolStripMenuItem("Медленно", null, SlowSpeed_Click);
            _normalSpeedItem = new ToolStripMenuItem("Нормально", null, NormalSpeed_Click);
            _fastSpeedItem = new ToolStripMenuItem("Быстро", null, FastSpeed_Click);
            speedMenu.DropDownItems.Add(_slowSpeedItem);
            speedMenu.DropDownItems.Add(_normalSpeedItem);
            speedMenu.DropDownItems.Add(_fastSpeedItem);

            ToolStripMenuItem helpMenu = new ToolStripMenuItem("Справка");
            helpMenu.DropDownItems.Add(CreateMenuItem("Содержание", Keys.F1, BtnHelp_Click));

            _menuStrip.Items.Add(fileMenu);
            _menuStrip.Items.Add(tapeMenu);
            _menuStrip.Items.Add(alphabetMenu);
            _menuStrip.Items.Add(viewMenu);
            _menuStrip.Items.Add(executionMenu);
            _menuStrip.Items.Add(speedMenu);
            _menuStrip.Items.Add(helpMenu);

            MainMenuStrip = _menuStrip;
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
            _timer.Interval = 500;
            _timer.Tick += Timer_Tick;
        }

        private void ConfigureHelpSystem()
        {
            _toolTip = new ToolTip();
            _toolTip.Active = true;
            _toolTip.AutomaticDelay = 500;

            _helpProvider = new HelpProvider();
            _helpProvider.HelpNamespace = GetHelpFilePath();

            KeyDown += Form1_KeyDown;

            _toolTip.SetToolTip(_numHeadPosition, "Задает начальную позицию каретки на ленте.");
            _toolTip.SetToolTip(_tapePanel, "Щелкните по ячейке, чтобы изменить ее содержимое.");
            _toolTip.SetToolTip(_programGrid, "Введите команды Машины Поста.");
            _toolTip.SetToolTip(_lblStatus, "Здесь отображается текущее состояние выполнения программы.");

            _numHeadPosition.HelpRequested += NumHeadPosition_HelpRequested;
            _tapePanel.HelpRequested += TapePanel_HelpRequested;
            _programGrid.HelpRequested += ProgramGrid_HelpRequested;
        }

        private void FillDefaultProgram()
        {
            _isLoadingGrid = true;

            _programGrid.Rows.Clear();
            _programGrid.Rows.Add("", "1", "", "ставим метку");
            _programGrid.Rows.Add("", ">", "", "сдвиг вправо");
            _programGrid.Rows.Add("", "1", "", "ставим метку");
            _programGrid.Rows.Add("", ">", "", "сдвиг вправо");
            _programGrid.Rows.Add("", "Stop", "", "остановка программы");

            _isLoadingGrid = false;

            UpdateProgramNumbers();
        }

        private void BuildCommandContextMenu()
        {
            _commandContextMenu = new ContextMenuStrip();
            UpdateCommandContextMenu();
        }

        private void UpdateCommandContextMenu()
        {
            if (_commandContextMenu == null)
                return;

            _commandContextMenu.Items.Clear();

            string[] commands = GetCommandsForCurrentAlphabet();

            foreach (string command in commands)
            {
                ToolStripMenuItem item = new ToolStripMenuItem(command);
                item.Click += CommandContextItem_Click;
                _commandContextMenu.Items.Add(item);
            }
        }

        private void UpdateCommandColumnItems()
        {
            if (_programGrid.Columns["CommandColumn"] is not DataGridViewComboBoxColumn commandColumn)
                return;

            if (_alphabet == MachineAlphabet.Binary)
            {
                foreach (DataGridViewRow row in _programGrid.Rows)
                {
                    string command = GetCellText(row, "CommandColumn");

                    if (command == "X")
                    {
                        row.Cells["CommandColumn"].Value = null;
                    }
                }
            }

            commandColumn.Items.Clear();
            commandColumn.Items.AddRange(GetCommandsForCurrentAlphabet());

            _programLoaded = false;
        }

        private string[] GetCommandsForCurrentAlphabet()
        {
            if (_alphabet == MachineAlphabet.Binary)
                return new[] { "0", "1", ">", "<", "?", "Stop" };

            return new[] { "X", "0", "1", ">", "<", "?", "Stop" };
        }

        private void CommandContextItem_Click(object? sender, EventArgs e)
        {
            if (sender is not ToolStripMenuItem item)
                return;

            if (_contextMenuRowIndex < 0 || _contextMenuRowIndex >= _programGrid.Rows.Count)
                return;

            _programGrid.Rows[_contextMenuRowIndex].Cells["CommandColumn"].Value = item.Text;
            _programLoaded = false;
            UpdateProgramHighlight();
        }

        private void ProgramGrid_CellMouseDown(object? sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.Button != MouseButtons.Right)
                return;

            if (e.RowIndex < 0 || e.ColumnIndex < 0)
                return;

            if (_programGrid.Columns[e.ColumnIndex].Name != "CommandColumn")
                return;

            _programGrid.CurrentCell = _programGrid.Rows[e.RowIndex].Cells[e.ColumnIndex];
            _contextMenuRowIndex = e.RowIndex;

            UpdateCommandContextMenu();
            _commandContextMenu.Show(Cursor.Position);
        }

        private void ProgramGrid_CurrentCellDirtyStateChanged(object? sender, EventArgs e)
        {
            if (_programGrid.IsCurrentCellDirty)
                _programGrid.CommitEdit(DataGridViewDataErrorContexts.Commit);
        }

        private void ProgramGrid_CellValueChanged(object? sender, DataGridViewCellEventArgs e)
        {
            if (_isLoadingGrid)
                return;

            _programLoaded = false;
            UpdateProgramNumbers();
            UpdateProgramHighlight();
        }

        private int ReadHeadPositionFromInput()
        {
            string text = _numHeadPosition.Text.Trim();

            if (!int.TryParse(text, out int position))
            {
                position = (int)_numHeadPosition.Value;
            }

            if (position < _numHeadPosition.Minimum || position > _numHeadPosition.Maximum)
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
            int index = _programGrid.CurrentCell?.RowIndex ?? _programGrid.Rows.Count - 1;

            if (index < 0)
                index = _programGrid.Rows.Count - 1;

            _programGrid.Rows.Insert(index + 1, "", "", "", "");
            _programLoaded = false;

            UpdateProgramNumbers();
            UpdateProgramHighlight();
        }

        private void BtnDeleteRow_Click(object? sender, EventArgs e)
        {
            if (_programGrid.Rows.Count == 0)
                return;

            int index = _programGrid.CurrentCell?.RowIndex ?? _programGrid.Rows.Count - 1;

            if (index < 0 || index >= _programGrid.Rows.Count)
                return;

            _programGrid.Rows.RemoveAt(index);
            _programLoaded = false;

            UpdateProgramNumbers();
            UpdateProgramHighlight();
        }

        private void UpdateProgramNumbers()
        {
            for (int i = 0; i < _programGrid.Rows.Count; i++)
            {
                _programGrid.Rows[i].Cells["NumberColumn"].Value = (i + 1).ToString();
            }
        }

        private void UpdateProgramHighlight()
        {
            for (int i = 0; i < _programGrid.Rows.Count; i++)
            {
                DataGridViewRow row = _programGrid.Rows[i];
                row.DefaultCellStyle.BackColor = Color.White;
                row.DefaultCellStyle.ForeColor = Color.Black;
            }

            if (!_programLoaded)
                return;

            int currentIndex = _machine.CurrentLine - 1;

            if (currentIndex >= 0 && currentIndex < _programGrid.Rows.Count)
            {
                _programGrid.Rows[currentIndex].DefaultCellStyle.BackColor = Color.LightGreen;
            }
        }

        private void BtnSetHead_Click(object? sender, EventArgs e)
        {
            try
            {
                _timer.Stop();

                int position = ReadHeadPositionFromInput();

                _machine.Tape.SetHeadPosition(position);
                CenterTapeOnHead();
                _machine.Reset();

                _programLoaded = false;
                _errorMessageShown = false;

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
            _timer.Stop();
            _machine.Tape.Clear();
            CenterTapeOnHead();
            _numHeadPosition.Value = 0;
            _machine.Reset();
            _programLoaded = false;
            _errorMessageShown = false;

            UpdateTapeView();
            UpdateStatus();
        }

        private void BtnTapeViewLeft_Click(object? sender, EventArgs e)
        {
            _tapeViewStart--;
            UpdateTapeView(false);
        }

        private void BtnTapeViewRight_Click(object? sender, EventArgs e)
        {
            _tapeViewStart++;
            UpdateTapeView(false);
        }

        private void CenterTapeOnHead()
        {
            _tapeViewStart = _machine.Tape.HeadPosition - 10;
        }

        private void EnsureHeadVisible()
        {
            int head = _machine.Tape.HeadPosition;

            if (head < _tapeViewStart)
            {
                _tapeViewStart = head;
            }
            else if (head > _tapeViewStart + 20)
            {
                _tapeViewStart = head - 20;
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
            if (!_programLoaded)
            {
                if (!PrepareExecution(false))
                    return;
            }

            _timer.Start();
            UpdateStatus();
        }

        private void BtnPause_Click(object? sender, EventArgs e)
        {
            _timer.Stop();
            UpdateStatus();
        }

        private void BtnReset_Click(object? sender, EventArgs e)
        {
            _timer.Stop();

            RestoreInitialState();
            _machine.Reset();
            _programLoaded = true;

            UpdateTapeView();
            UpdateStatus();
        }

        private void Timer_Tick(object? sender, EventArgs e)
        {
            ExecuteStep();
        }

        private void ShowExecutionErrorOnce()
        {
            _timer.Stop();

            if (_errorMessageShown)
                return;

            _errorMessageShown = true;

            MessageBox.Show(_machine.LastMessage, "Ошибка выполнения");
        }

        private void ExecuteStep()
        {
            if (_machine.Status == ExecutionStatus.Error ||
                _machine.Status == ExecutionStatus.Stopped)
            {
                _timer.Stop();
                return;
            }

            if (!_programLoaded)
            {
                if (!PrepareExecution(false))
                    return;
            }

            _machine.Step();

            UpdateTapeView();
            UpdateStatus();

            if (_machine.Status == ExecutionStatus.Error)
            {
                ShowExecutionErrorOnce();
                return;
            }

            if (_machine.Status == ExecutionStatus.Stopped)
            {
                _timer.Stop();
            }
        }

        private bool PrepareExecution(bool showMessage)
        {
            try
            {
                List<Instruction> instructions = BuildProgramFromGrid();
                ValidationResult result = _validator.Validate(instructions, _alphabet);

                if (!result.IsValid)
                {
                    MessageBox.Show(result.GetMessage(), "Ошибки в программе");
                    return false;
                }

                _machine.LoadProgram(instructions, _alphabet);

                _initialTape = _machine.Tape.GetCellsCopy();
                _initialHeadPosition = _machine.Tape.HeadPosition;
                _programLoaded = true;
                _errorMessageShown = false;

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
            List<Instruction> instructions = new List<Instruction>();

            for (int i = 0; i < _programGrid.Rows.Count; i++)
            {
                DataGridViewRow row = _programGrid.Rows[i];

                string command = GetCellText(row, "CommandColumn");
                string transition = GetCellText(row, "TransitionColumn");
                string comment = GetCellText(row, "CommentColumn");

                if (string.IsNullOrWhiteSpace(command) &&
                    string.IsNullOrWhiteSpace(transition) &&
                    string.IsNullOrWhiteSpace(comment))
                {
                    continue;
                }

                int number = i + 1;
                Instruction instruction = CreateInstruction(number, command, transition);
                instruction.Comment = comment;

                instructions.Add(instruction);
            }

            return instructions;
        }

        private string GetCellText(DataGridViewRow row, string columnName)
        {
            object? value = row.Cells[columnName].Value;
            return value == null ? string.Empty : value.ToString()!.Trim();
        }

        private Instruction CreateInstruction(int number, string command, string transition)
        {
            command = command.Trim();

            if (string.IsNullOrWhiteSpace(command))
                throw new FormatException($"В строке {number} не указана команда.");

            if (command.Equals("Stop", StringComparison.OrdinalIgnoreCase) ||
                command == ".")
            {
                return new Instruction(number, InstructionType.Stop);
            }

            return command switch
            {
                ">" => CreateSimpleInstruction(number, InstructionType.MoveRight, transition),
                "<" => CreateSimpleInstruction(number, InstructionType.MoveLeft, transition),
                "1" => CreateSimpleInstruction(number, InstructionType.WriteMark, transition),
                "0" => CreateZeroInstruction(number, transition),
                "X" => CreateBlankInstruction(number, transition),
                "?" => CreateBranchInstruction(number, transition),
                _ => throw new FormatException($"В строке {number} указана неизвестная команда: {command}.")
            };
        }

        private Instruction CreateZeroInstruction(int number, string transition)
        {
            if (_alphabet == MachineAlphabet.Binary)
                return CreateSimpleInstruction(number, InstructionType.EraseMark, transition);

            return CreateSimpleInstruction(number, InstructionType.WriteZero, transition);
        }

        private Instruction CreateBlankInstruction(int number, string transition)
        {
            if (_alphabet == MachineAlphabet.Binary)
                throw new FormatException($"В строке {number} команда X используется только в троичном алфавите.");

            return CreateSimpleInstruction(number, InstructionType.EraseToBlank, transition);
        }

        private Instruction CreateSimpleInstruction(int number, InstructionType type, string transition)
        {
            Instruction instruction = new Instruction(number, type);

            if (!string.IsNullOrWhiteSpace(transition))
                instruction.NextLine = ParseLineNumber(transition, number);

            return instruction;
        }

        private Instruction CreateBranchInstruction(int number, string transition)
        {
            if (string.IsNullOrWhiteSpace(transition))
                throw new FormatException($"В строке {number} для команды ? нужно указать переходы.");

            string[] parts = transition.Split(
                new[] { ',', ' ' },
                StringSplitOptions.RemoveEmptyEntries
            );

            if (_alphabet == MachineAlphabet.Binary)
            {
                if (parts.Length != 2)
                    throw new FormatException($"В строке {number} команда ? должна иметь переходы вида: 5, 4.");

                return new Instruction(number, InstructionType.Branch)
                {
                    NextLineIfMarked = ParseLineNumber(parts[0], number),
                    NextLineIfEmpty = ParseLineNumber(parts[1], number)
                };
            }

            if (parts.Length != 3)
                throw new FormatException($"В строке {number} троичная команда ? должна иметь переходы вида: 3, 4, 5.");

            return new Instruction(number, InstructionType.Branch)
            {
                NextLineIfBlank = ParseLineNumber(parts[0], number),
                NextLineIfZero = ParseLineNumber(parts[1], number),
                NextLineIfOne = ParseLineNumber(parts[2], number)
            };
        }

        private int ParseLineNumber(string value, int currentLine)
        {
            value = value.Trim();

            if (!int.TryParse(value, out int lineNumber))
                throw new FormatException($"В строке {currentLine} неверно указан переход: {value}.");

            if (lineNumber < 0)
                throw new FormatException($"В строке {currentLine} номер перехода не может быть отрицательным.");

            return lineNumber;
        }

        private void RestoreInitialState()
        {
            _machine.Tape.LoadCells(_initialTape, _initialHeadPosition);
            SetNumericHeadPosition(_initialHeadPosition);
            CenterTapeOnHead();
        }

        private void StoreTape_Click(object? sender, EventArgs e)
        {
            StoreTapeToBuffer(true);
        }

        private void RestoreTape_Click(object? sender, EventArgs e)
        {
            _timer.Stop();

            _machine.Tape.LoadCells(_tapeBuffer, _tapeBufferHeadPosition);
            CenterTapeOnHead();
            SetNumericHeadPosition(_tapeBufferHeadPosition);
            _machine.Reset();
            _programLoaded = false;
            _errorMessageShown = false;

            UpdateTapeView();
            UpdateStatus();

            MessageBox.Show("Состояние ленты восстановлено из буфера.", "Лента");
        }

        private void StoreTapeToBuffer(bool showMessage)
        {
            _tapeBuffer = _machine.Tape.GetCellsCopy();
            _tapeBufferHeadPosition = _machine.Tape.HeadPosition;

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

        private void SetAlphabet(MachineAlphabet alphabet)
        {
            _timer.Stop();
            _alphabet = alphabet;

            if (_alphabet == MachineAlphabet.Binary)
                RemoveZeroSymbolsFromTape();

            _machine.Reset();
            _programLoaded = false;
            _errorMessageShown = false;

            UpdateCommandColumnItems();
            UpdateCommandContextMenu();
            UpdateMenuChecks();
            UpdateTapeView();
            UpdateStatus();
        }

        private void RemoveZeroSymbolsFromTape()
        {
            Dictionary<int, TapeSymbol> cells = _machine.Tape.GetCellsCopy();

            Dictionary<int, TapeSymbol> normalized = cells
                .Where(cell => cell.Value == TapeSymbol.One)
                .ToDictionary(cell => cell.Key, cell => cell.Value);

            _machine.Tape.LoadCells(normalized, _machine.Tape.HeadPosition);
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

        private void SetViewMode(TapeViewMode viewMode)
        {
            _viewMode = viewMode;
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
            _timer.Interval = interval;
            UpdateMenuChecks();
        }

        private void UpdateMenuChecks()
        {
            _binaryAlphabetItem.Checked = _alphabet == MachineAlphabet.Binary;
            _ternaryAlphabetItem.Checked = _alphabet == MachineAlphabet.Ternary;

            _dotsViewItem.Checked = _viewMode == TapeViewMode.Dots;
            _checksViewItem.Checked = _viewMode == TapeViewMode.Checks;
            _binaryCodeViewItem.Checked = _viewMode == TapeViewMode.BinaryCode;

            bool binaryMode = _alphabet == MachineAlphabet.Binary;
            _dotsViewItem.Enabled = binaryMode;
            _checksViewItem.Enabled = binaryMode;
            _binaryCodeViewItem.Enabled = binaryMode;

            _slowSpeedItem.Checked = _timer.Interval == 1000;
            _normalSpeedItem.Checked = _timer.Interval == 500;
            _fastSpeedItem.Checked = _timer.Interval == 150;
        }

        private void UpdateTapeView(bool keepHeadVisible = true)
        {
            if (keepHeadVisible)
                EnsureHeadVisible();

            _tapePanel.Controls.Clear();
            _tapePanel.ColumnStyles.Clear();

            for (int i = 0; i < 23; i++)
            {
                if (i == 0 || i == 22)
                    _tapePanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 45));
                else
                    _tapePanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 50));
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

            _tapePanel.Controls.Add(leftButton, 0, 1);
            _tapePanel.Controls.Add(rightButton, 22, 1);

            int column = 1;
            int start = _tapeViewStart;
            int end = _tapeViewStart + 20;

            for (int position = start; position <= end; position++)
            {
                Label numberLabel = new Label();
                numberLabel.Text = FormatPosition(position);
                numberLabel.Dock = DockStyle.Fill;
                numberLabel.TextAlign = ContentAlignment.MiddleCenter;
                numberLabel.Font = new Font("Segoe UI", 9);

                Label cellLabel = new Label();
                cellLabel.Dock = DockStyle.Fill;
                cellLabel.TextAlign = ContentAlignment.MiddleCenter;
                cellLabel.BorderStyle = BorderStyle.FixedSingle;
                cellLabel.Font = new Font("Segoe UI", 24, FontStyle.Bold);
                cellLabel.Text = GetCellDisplay(_machine.Tape.GetCell(position));
                cellLabel.Tag = position;
                cellLabel.Cursor = Cursors.Hand;
                cellLabel.Click += CellLabel_Click;
                cellLabel.BackColor = position == _machine.Tape.HeadPosition
                    ? Color.LightYellow
                    : Color.White;

                Label caretLabel = new Label();
                caretLabel.Dock = DockStyle.Fill;
                caretLabel.TextAlign = ContentAlignment.TopCenter;
                caretLabel.Font = new Font("Segoe UI", 18, FontStyle.Bold);
                caretLabel.Text = position == _machine.Tape.HeadPosition ? "^" : "";

                _tapePanel.Controls.Add(numberLabel, column, 0);
                _tapePanel.Controls.Add(cellLabel, column, 1);
                _tapePanel.Controls.Add(caretLabel, column, 2);

                column++;
            }

            SetNumericHeadPosition(_machine.Tape.HeadPosition);
        }

        private string GetCellDisplay(TapeSymbol symbol)
        {
            if (_alphabet == MachineAlphabet.Ternary)
            {
                return symbol switch
                {
                    TapeSymbol.Empty => "",
                    TapeSymbol.Zero => "0",
                    TapeSymbol.One => "1",
                    _ => ""
                };
            }

            if (_viewMode == TapeViewMode.BinaryCode)
                return symbol == TapeSymbol.One ? "1" : "0";

            if (_viewMode == TapeViewMode.Checks)
                return symbol == TapeSymbol.One ? "v" : "";

            return symbol == TapeSymbol.One ? "*" : "";
        }

        private string FormatPosition(int position)
        {
            if (position > 0)
                return "+" + position;

            return position.ToString();
        }

        private void CellLabel_Click(object? sender, EventArgs e)
        {
            if (sender is not Label label || label.Tag is not int position)
                return;

            _timer.Stop();

            TapeSymbol current = _machine.Tape.GetCell(position);
            TapeSymbol next = GetNextSymbol(current);

            _machine.Tape.SetCell(position, next);
            _machine.Reset();
            _programLoaded = false;
            _errorMessageShown = false;

            UpdateTapeView();
            UpdateStatus();
        }

        private TapeSymbol GetNextSymbol(TapeSymbol current)
        {
            if (_alphabet == MachineAlphabet.Binary)
                return current == TapeSymbol.One ? TapeSymbol.Empty : TapeSymbol.One;

            return current switch
            {
                TapeSymbol.Empty => TapeSymbol.Zero,
                TapeSymbol.Zero => TapeSymbol.One,
                TapeSymbol.One => TapeSymbol.Empty,
                _ => TapeSymbol.Empty
            };
        }

        private void SetNumericHeadPosition(int position)
        {
            if (position < _numHeadPosition.Minimum || position > _numHeadPosition.Maximum)
                return;

            _numHeadPosition.Value = position;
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
                ProjectStorage.Save(dialog.FileName, project);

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
                PostMachineProject project = ProjectStorage.Load(dialog.FileName);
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
            PostMachineProject project = new PostMachineProject();
            project.TaskText = _txtTask.Text;
            project.Alphabet = _alphabet;
            project.ViewMode = _viewMode;
            project.HeadPosition = _machine.Tape.HeadPosition;

            foreach (var cell in _machine.Tape.GetCellsCopy())
            {
                project.Cells.Add(new TapeCellData
                {
                    Position = cell.Key,
                    Symbol = cell.Value
                });
            }

            foreach (DataGridViewRow row in _programGrid.Rows)
            {
                string command = GetCellText(row, "CommandColumn");
                string transition = GetCellText(row, "TransitionColumn");
                string comment = GetCellText(row, "CommentColumn");

                project.ProgramRows.Add(new ProgramRowData
                {
                    Command = command,
                    Transition = transition,
                    Comment = comment
                });
            }

            return project;
        }

        private void LoadProjectToForm(PostMachineProject project)
        {
            _timer.Stop();
            _isLoadingGrid = true;

            _txtTask.Text = project.TaskText;
            _alphabet = project.Alphabet;
            _viewMode = project.ViewMode;

            Dictionary<int, TapeSymbol> cells = project.Cells
                .ToDictionary(cell => cell.Position, cell => cell.Symbol);

            _machine.Tape.LoadCells(cells, project.HeadPosition);
            CenterTapeOnHead();

            _programGrid.Rows.Clear();

            foreach (ProgramRowData row in project.ProgramRows)
            {
                _programGrid.Rows.Add("", row.Command, row.Transition, row.Comment);
            }

            _isLoadingGrid = false;

            _machine.Reset();
            _programLoaded = false;
            _errorMessageShown = false;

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
            string alphabetText = _alphabet == MachineAlphabet.Binary ? "двоичный" : "троичный";

            _lblStatus.Text =
                $"Алфавит: {alphabetText} | " +
                $"Статус: {_machine.Status} | " +
                $"Текущая строка: {_machine.CurrentLine} | " +
                $"Шаг: {_machine.StepCount} | " +
                $"Позиция каретки: {_machine.Tape.HeadPosition} | " +
                $"{_machine.LastMessage}";

            UpdateProgramHighlight();
        }

        private string GetHelpFilePath()
        {
            return Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                "Help",
                "PostMachineHelp.chm"
            );
        }

        private void OpenHelp(string topic)
        {
            string path = GetHelpFilePath();

            if (!File.Exists(path))
            {
                MessageBox.Show(
                    "Файл справки не найден: " + path,
                    "Ошибка справочной системы"
                );

                return;
            }

            Help.ShowHelp(this, path, HelpNavigator.Topic, topic);
        }

        private void BtnHelp_Click(object? sender, EventArgs e)
        {
            OpenHelp(@"Help\index.html");
        }

        private void Form1_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F1)
            {
                OpenHelp(@"Help\index.html");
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
            OpenHelp(@"Help\tape.html");
            hlpevent.Handled = true;
        }

        private void TapePanel_HelpRequested(object? sender, HelpEventArgs hlpevent)
        {
            OpenHelp(@"Help\tape.html");
            hlpevent.Handled = true;
        }

        private void ProgramGrid_HelpRequested(object? sender, HelpEventArgs hlpevent)
        {
            OpenHelp(@"Help\program.html");
            hlpevent.Handled = true;
        }
    }
}
