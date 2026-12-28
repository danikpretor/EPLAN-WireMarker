using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using WireMarker.Core.Diagnostics;
using WireMarker.Eplan.Diagnostics;
using WireMarker.Eplan.MasterData;

namespace WireMarker.Eplan.Ui
{
    /// <summary>
    /// Локальная диагностическая форма WireMarker: сведения о проекте, таблица соединений,
    /// раздельные списки мест установки, ограниченный поиск провода и экспорт CSV.
    /// </summary>
    internal sealed class DiagnosticsForm : Form
    {
        private readonly Label _versionLabel;
        private readonly Label _projectLabel;
        private readonly Label _statusLabel;
        private readonly Button _refreshButton;
        private readonly Button _exportButton;
        private readonly Button _closeButton;
        private readonly DataGridView _connectionsGrid;
        private readonly ListBox _scList;
        private readonly ListBox _ccList;
        private readonly ListBox _otherList;
        private readonly ListBox _unclassifiedList;
        private readonly ListBox _sitesList;
        private readonly ListBox _diagnosticsList;
        private readonly TextBox _partQuery;
        private readonly NumericUpDown _partLimit;
        private readonly Button _searchButton;
        private readonly Label _partsStatus;
        private readonly DataGridView _partsGrid;

        private DiagnosticReport _report;

        public DiagnosticsForm(DiagnosticReport report)
        {
            _report = report;

            Text = "WireMarker — Диагностика";
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(1000, 650);
            Size = new Size(1250, 780);
            MinimizeBox = false;

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(8)
            };
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            var header = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 1,
                RowCount = 4
            };
            var title = new Label
            {
                AutoSize = true,
                Font = new Font(Font, FontStyle.Bold),
                Text = "WireMarker — Диагностика (режим только чтения, проект и база не изменяются)"
            };
            _versionLabel = new Label { AutoSize = true };
            _projectLabel = new Label { AutoSize = true };
            _statusLabel = new Label { AutoSize = true };
            header.Controls.Add(title, 0, 0);
            header.Controls.Add(_versionLabel, 0, 1);
            header.Controls.Add(_projectLabel, 0, 2);
            header.Controls.Add(_statusLabel, 0, 3);

            var buttons = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                WrapContents = false
            };
            _refreshButton = new Button { Text = "Обновить", AutoSize = true };
            _exportButton = new Button { Text = "Экспорт CSV...", AutoSize = true };
            _closeButton = new Button { Text = "Закрыть", AutoSize = true };
            _refreshButton.Click += OnRefreshClick;
            _exportButton.Click += OnExportClick;
            _closeButton.Click += delegate { Close(); };
            buttons.Controls.Add(_refreshButton);
            buttons.Controls.Add(_exportButton);
            buttons.Controls.Add(_closeButton);

            var tabs = new TabControl { Dock = DockStyle.Fill };

            var connectionsTab = new TabPage("Соединения");
            _connectionsGrid = CreateConnectionsGrid();
            connectionsTab.Controls.Add(_connectionsGrid);

            var placesTab = new TabPage("Места установки и диагностика");
            var placesLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 3
            };
            placesLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            placesLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            placesLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 33.3F));
            placesLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 33.3F));
            placesLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 33.4F));
            _scList = AddListGroup(placesLayout, "Шкафы SC (MountingLocation +, NR-01)", 0, 0);
            _ccList = AddListGroup(placesLayout, "Шкафы CC (MountingLocation +, NR-01)", 1, 0);
            _otherList = AddListGroup(placesLayout, "Прочие места установки — узлы (NR-01)", 0, 1);
            _unclassifiedList = AddListGroup(placesLayout, "Не классифицировано (пусто/составное)", 1, 1);
            _sitesList = AddListGroup(placesLayout, "Места установки InstallationSite (#1440, ++) отдельно", 0, 2);
            _diagnosticsList = AddListGroup(placesLayout, "Диагностика чтения", 1, 2);
            placesTab.Controls.Add(placesLayout);

            var partsTab = new TabPage("База изделий");
            var partsLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2
            };
            partsLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            partsLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var searchPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                WrapContents = true
            };
            searchPanel.Controls.Add(new Label { Text = "Поиск монтажного провода (ProductSubGroup ElectricalWire):", AutoSize = true, Padding = new Padding(0, 7, 0, 0) });
            _partQuery = new TextBox { Width = 260 };
            searchPanel.Controls.Add(_partQuery);
            searchPanel.Controls.Add(new Label { Text = "Лимит:", AutoSize = true, Padding = new Padding(8, 7, 0, 0) });
            _partLimit = new NumericUpDown { Minimum = 1, Maximum = WirePartsSearchService.MaxLimit, Value = WirePartsSearchService.DefaultLimit, Width = 65 };
            searchPanel.Controls.Add(_partLimit);
            _searchButton = new Button { Text = "Найти", AutoSize = true };
            _searchButton.Click += OnSearchClick;
            searchPanel.Controls.Add(_searchButton);
            _partsStatus = new Label { AutoSize = true, Padding = new Padding(8, 7, 0, 0) };
            searchPanel.Controls.Add(_partsStatus);
            _partsGrid = CreatePartsGrid();
            partsLayout.Controls.Add(searchPanel, 0, 0);
            partsLayout.Controls.Add(_partsGrid, 0, 1);
            partsTab.Controls.Add(partsLayout);

            tabs.TabPages.Add(connectionsTab);
            tabs.TabPages.Add(placesTab);
            tabs.TabPages.Add(partsTab);

            root.Controls.Add(header, 0, 0);
            root.Controls.Add(buttons, 0, 1);
            root.Controls.Add(tabs, 0, 2);
            Controls.Add(root);

            BindReport(report);
        }

        private static DataGridView CreateConnectionsGrid()
        {
            var grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoGenerateColumns = false,
                AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.DisplayedCells,
                ClipboardCopyMode = DataGridViewClipboardCopyMode.EnableWithAutoHeaderText
            };
            AddColumn(grid, "ID", "ConnectionId", 70);
            AddColumn(grid, "Тип представления", "RepresentationType", 110);
            AddColumn(grid, "Лист", "PageName", 60);
            AddColumn(grid, "Откуда: лист", "StartPageName", 90);
            AddColumn(grid, "Куда: лист", "EndPageName", 90);
            AddColumn(grid, "Откуда: устройство", "StartDevice", 120);
            AddColumn(grid, "Откуда: вывод", "StartPin", 70);
            AddColumn(grid, "Откуда: потенциал", "StartPotential", 80);
            AddColumn(grid, "Откуда: монтажное место", "StartMountingLocation", 130);
            AddColumn(grid, "Откуда: место установки", "StartInstallationSite", 130);
            AddColumn(grid, "Откуда: вид NR-01", "StartPlaceKind", 80);
            AddColumn(grid, "Куда: устройство", "EndDevice", 120);
            AddColumn(grid, "Куда: вывод", "EndPin", 70);
            AddColumn(grid, "Куда: потенциал", "EndPotential", 80);
            AddColumn(grid, "Куда: монтажное место", "EndMountingLocation", 130);
            AddColumn(grid, "Куда: место установки", "EndInstallationSite", 130);
            AddColumn(grid, "Куда: вид NR-01", "EndPlaceKind", 80);
            AddColumn(grid, "Точек определения", "DefinitionPointCount", 80);
            AddColumn(grid, "Обозначения в точках определения", "DefinitionPointDesignations", 180);
            AddColumn(grid, "Ручной ввод в точках определения", "DefinitionPointManualFlags", 150);
            AddColumn(grid, "Защита от записи в точках", "DefinitionPointWriteProtected", 150);
            AddColumn(grid, "Действующее обозначение", "Designation", 120);
            AddColumn(grid, "Цвет/номер провода", "WireColorNumber", 110);
            AddColumn(grid, "Графический цвет линии", "GraphicalLineColor", 110);
            AddColumn(grid, "Сечение", "CrossSection", 90);
            AddColumn(grid, "Артикул", "Articles", 200);
            AddColumn(grid, "Защита соединения от записи", "IsWriteProtected", 110);
            AddColumn(grid, "Диагностика", "Diagnostics", 250);
            return grid;
        }

        private static DataGridView CreatePartsGrid()
        {
            var grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoGenerateColumns = false,
                ClipboardCopyMode = DataGridViewClipboardCopyMode.EnableWithAutoHeaderText
            };
            AddColumn(grid, "Номер изделия", "PartNumber", 160);
            AddColumn(grid, "Вариант", "Variant", 70);
            AddColumn(grid, "Производитель", "Manufacturer", 160);
            AddColumn(grid, "Номер заказа", "OrderNumber", 120);
            AddColumn(grid, "Типовой номер", "TypeNumber", 120);
            AddColumn(grid, "Цвет", "Color", 90);
            AddColumn(grid, "Сечение", "CrossSection", 100);
            AddColumn(grid, "Тип провода", "WireType", 120);
            AddColumn(grid, "Описание", "Description", 320);
            return grid;
        }

        private static void AddColumn(DataGridView grid, string header, string propertyName, int width)
        {
            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = header,
                DataPropertyName = propertyName,
                Width = width,
                ReadOnly = true,
                SortMode = DataGridViewColumnSortMode.NotSortable
            });
        }

        private static ListBox AddListGroup(TableLayoutPanel layout, string title, int column, int row)
        {
            var group = new GroupBox
            {
                Text = title,
                Dock = DockStyle.Fill
            };
            var list = new ListBox
            {
                Dock = DockStyle.Fill,
                HorizontalScrollbar = true
            };
            group.Controls.Add(list);
            layout.Controls.Add(group, column, row);
            return list;
        }

        private void BindReport(DiagnosticReport report)
        {
            _report = report;
            _versionLabel.Text = "Платформа EPLAN: " + EmptyAsNotAvailable(report.PlatformVersion)
                + "   |   WireMarker.Eplan: " + EmptyAsNotAvailable(report.AddInVersion);
            _projectLabel.Text = "Проект: " + (string.IsNullOrEmpty(report.ProjectName) ? "не открыт" : report.ProjectName)
                + (string.IsNullOrEmpty(report.ProjectFullName) ? string.Empty : " (" + report.ProjectFullName + ")");
            _statusLabel.Text = "Статус чтения: " + report.StatusText;
            if (!report.HasSnapshot)
            {
                _statusLabel.ForeColor = Color.DarkRed;
            }
            else if (report.ReadStatus == SnapshotReadStatus.Partial)
            {
                _statusLabel.ForeColor = Color.DarkOrange;
            }
            else if (report.ReadStatus == SnapshotReadStatus.Failed)
            {
                _statusLabel.ForeColor = Color.DarkRed;
            }
            else
            {
                _statusLabel.ForeColor = Color.DarkGreen;
            }

            _connectionsGrid.DataSource = new BindingList<DiagnosticTableRow>(report.Rows.ToList());
            BindList(_scList, report.CabinetsSc);
            BindList(_ccList, report.CabinetsCc);
            BindList(_otherList, report.OtherPlaces);
            BindList(_unclassifiedList, report.UnclassifiedPlaces);
            BindList(_sitesList, report.InstallationSites);

            var diagnostics = new List<string>();
            if (!string.IsNullOrEmpty(report.Error))
            {
                diagnostics.Add("Ошибка: " + report.Error);
            }

            foreach (SnapshotDiagnostic diagnostic in report.Diagnostics)
            {
                if (diagnostic != null)
                {
                    diagnostics.Add(diagnostic.ToString());
                }
            }

            BindList(_diagnosticsList, diagnostics);
            _exportButton.Enabled = report.HasSnapshot;
        }

        private static void BindList(ListBox list, IReadOnlyList<string> values)
        {
            list.BeginUpdate();
            try
            {
                list.Items.Clear();
                if (values == null || values.Count == 0)
                {
                    list.Items.Add("(нет)");
                    return;
                }

                foreach (string value in values)
                {
                    list.Items.Add(value);
                }
            }
            finally
            {
                list.EndUpdate();
            }
        }

        private static string EmptyAsNotAvailable(string value)
        {
            return string.IsNullOrEmpty(value) ? "н/д" : value;
        }

        private void OnRefreshClick(object sender, EventArgs e)
        {
            try
            {
                Cursor = Cursors.WaitCursor;
                BindReport(DiagnosticReportLoader.Load());
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void OnExportClick(object sender, EventArgs e)
        {
            if (_report == null || !_report.HasSnapshot)
            {
                MessageBox.Show(this, "Нет прочитанного снимка проекта для выгрузки.", "WireMarker — Диагностика", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var dialog = new SaveFileDialog())
            {
                dialog.Title = "Выгрузка диагностической таблицы WireMarker";
                dialog.Filter = "CSV UTF-8 (*.csv)|*.csv|Все файлы (*.*)|*.*";
                dialog.DefaultExt = "csv";
                dialog.AddExtension = true;
                dialog.OverwritePrompt = true;
                dialog.FileName = "WireMarker-diagnostics-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".csv";
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                try
                {
                    DiagnosticCsvWriter.WriteToFile(dialog.FileName, _report);
                    MessageBox.Show(this, "Файл сохранён локально:\n" + dialog.FileName, "WireMarker — Диагностика", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "Не удалось сохранить CSV: " + ex.Message, "WireMarker — Диагностика", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void OnSearchClick(object sender, EventArgs e)
        {
            try
            {
                Cursor = Cursors.WaitCursor;
                PartsSearchResult result = WirePartsSearchService.Search(_partQuery.Text, (int)_partLimit.Value);
                _partsStatus.Text = result.Message ?? string.Empty;
                _partsGrid.DataSource = result.Success
                    ? new BindingList<PartSearchRow>(result.Rows.ToList())
                    : null;
            }
            catch (Exception ex)
            {
                _partsStatus.Text = "Ошибка поиска в базе изделий: " + ex.Message;
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }
    }
}
