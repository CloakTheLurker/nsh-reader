using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

namespace NshReader
{
    public partial class mainForm
    {
        private Panel libraryRootPanel;
        private TableLayoutPanel libraryLayout;
        private TableLayoutPanel libraryToolbarGrid;
        private TextBox libraryFolderTextBox;
        private ThemedButton libraryBrowseButton;
        private ThemedButton libraryScanButton;
        private ThemedButton libraryInspectButton;
        private ThemedCheckBox libraryRecursiveCheckBox;
        private Label libraryFolderLabel;
        private DataGridView libraryGrid;
        private Panel librarySelectionPanel;
        private Label librarySelectionLabel;
        private Font libraryHeaderFont;

        private const string LibraryHintText =
            "Select a folder and click Browse... to scan ROMs. Double-click a result to open it in the Inspector.";

        private void BuildLibraryPanel(Panel page)
        {
            libraryRootPanel = new Panel();
            libraryRootPanel.Dock = DockStyle.Fill;
            libraryRootPanel.BackColor = palette.AppBackground;
            libraryRootPanel.Padding = new Padding(10);

            libraryLayout = new TableLayoutPanel();
            libraryLayout.Dock = DockStyle.Fill;
            libraryLayout.ColumnCount = 1;
            libraryLayout.RowCount = 3;
            libraryLayout.BackColor = palette.AppBackground;
            libraryLayout.Margin = new Padding(0);
            libraryLayout.Padding = new Padding(0);
            libraryLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            libraryLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 82F));
            libraryLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            libraryLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));

            // ---- Toolbar card ----
            Label toolbarTitle;
            Panel toolbarBody;
            Panel toolbarCard = CreateCard("ROM LIBRARY", 74, out toolbarTitle, out toolbarBody);
            toolbarCard.Dock = DockStyle.Fill;
            toolbarCard.Margin = new Padding(0, 0, 0, 8);
            toolbarBody.Padding = new Padding(10, 5, 10, 5);
            toolbarBody.BackColor = palette.CardBackground;

            libraryToolbarGrid = new TableLayoutPanel();
            libraryToolbarGrid.Dock = DockStyle.Fill;
            libraryToolbarGrid.ColumnCount = 6;
            libraryToolbarGrid.RowCount = 1;
            libraryToolbarGrid.BackColor = palette.CardBackground;
            libraryToolbarGrid.Margin = new Padding(0);
            libraryToolbarGrid.Padding = new Padding(0);
            libraryToolbarGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 64F));
            libraryToolbarGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            libraryToolbarGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100F));
            libraryToolbarGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 82F));
            libraryToolbarGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 152F));
            libraryToolbarGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 156F));
            libraryToolbarGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));

            libraryFolderLabel = new Label();
            StyleSmallLabel(libraryFolderLabel);
            libraryFolderLabel.Text = "FOLDER:";
            libraryFolderLabel.Dock = DockStyle.Fill;
            libraryFolderLabel.TextAlign = ContentAlignment.MiddleLeft;
            libraryFolderLabel.Margin = new Padding(2, 0, 4, 0);

            libraryFolderTextBox = new TextBox();
            libraryFolderTextBox.BorderStyle = BorderStyle.FixedSingle;
            libraryFolderTextBox.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);
            libraryFolderTextBox.BackColor = palette.InputBackground;
            libraryFolderTextBox.ForeColor = palette.TextPrimary;
            libraryFolderTextBox.Dock = DockStyle.Fill;
            libraryFolderTextBox.Margin = new Padding(2, 4, 8, 2);
            libraryFolderTextBox.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    ScanLibraryFolder();
                }
            };

            libraryBrowseButton = new ThemedButton();
            StyleButton(libraryBrowseButton, true);
            libraryBrowseButton.Text = "Browse...";
            libraryBrowseButton.Dock = DockStyle.Fill;
            libraryBrowseButton.Margin = new Padding(0, 1, 6, 1);
            libraryBrowseButton.Click += delegate(object sender, EventArgs e)
            {
                BrowseLibraryFolder();
            };

            libraryScanButton = new ThemedButton();
            StyleButton(libraryScanButton, false);
            libraryScanButton.Text = "Scan";
            libraryScanButton.Dock = DockStyle.Fill;
            libraryScanButton.Margin = new Padding(0, 1, 8, 1);
            libraryScanButton.Click += delegate(object sender, EventArgs e)
            {
                ScanLibraryFolder();
            };

            libraryRecursiveCheckBox = new ThemedCheckBox();
            StyleCheckBox(libraryRecursiveCheckBox);
            libraryRecursiveCheckBox.Text = "Include subfolders";
            libraryRecursiveCheckBox.Checked = true;
            libraryRecursiveCheckBox.AutoSize = false;
            libraryRecursiveCheckBox.Dock = DockStyle.Fill;
            libraryRecursiveCheckBox.Margin = new Padding(4, 3, 6, 2);

            libraryInspectButton = new ThemedButton();
            StyleButton(libraryInspectButton, false);
            libraryInspectButton.Text = "Open in Inspector";
            libraryInspectButton.Enabled = false;
            libraryInspectButton.Dock = DockStyle.Fill;
            libraryInspectButton.Margin = new Padding(0, 1, 0, 1);
            libraryInspectButton.Click += delegate(object sender, EventArgs e)
            {
                InspectSelectedLibraryRom();
            };

            libraryToolbarGrid.Controls.Add(libraryFolderLabel, 0, 0);
            libraryToolbarGrid.Controls.Add(libraryFolderTextBox, 1, 0);
            libraryToolbarGrid.Controls.Add(libraryBrowseButton, 2, 0);
            libraryToolbarGrid.Controls.Add(libraryScanButton, 3, 0);
            libraryToolbarGrid.Controls.Add(libraryRecursiveCheckBox, 4, 0);
            libraryToolbarGrid.Controls.Add(libraryInspectButton, 5, 0);
            toolbarBody.Controls.Add(libraryToolbarGrid);

            // ---- ROM list card ----
            Label listTitle;
            Panel listBody;
            Panel listCard = CreateCard("ROM FILES", 340, out listTitle, out listBody);
            listCard.Dock = DockStyle.Fill;
            listCard.Margin = new Padding(0, 0, 0, 8);
            listBody.Padding = new Padding(6, 6, 6, 6);
            listBody.BackColor = palette.CardBackground;

            libraryGrid = new DataGridView();
            libraryGrid.Dock = DockStyle.Fill;
            libraryGrid.BackgroundColor = palette.CardBackground;
            libraryGrid.BorderStyle = BorderStyle.None;
            libraryGrid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            libraryGrid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            libraryGrid.EnableHeadersVisualStyles = false;
            libraryGrid.RowHeadersVisible = false;
            libraryGrid.AllowUserToAddRows = false;
            libraryGrid.AllowUserToDeleteRows = false;
            libraryGrid.AllowUserToResizeRows = false;
            libraryGrid.AllowUserToOrderColumns = false;
            libraryGrid.MultiSelect = false;
            libraryGrid.ReadOnly = true;
            libraryGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            libraryGrid.AutoGenerateColumns = false;
            libraryGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
            libraryGrid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            libraryGrid.ColumnHeadersHeight = 28;
            libraryGrid.RowTemplate.Height = 24;
            libraryGrid.ShowCellToolTips = true;
            libraryGrid.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            libraryGrid.GridColor = palette.CardBorder;

            libraryGrid.Columns.Add(CreateLibraryColumn("colFile", "File", 230));
            libraryGrid.Columns.Add(CreateLibraryColumn("colFormat", "Format", 76));
            libraryGrid.Columns.Add(CreateLibraryColumn("colStatus", "Status", 82));
            libraryGrid.Columns.Add(CreateLibraryColumn("colMapper", "Mapper / Board", 280));
            libraryGrid.Columns.Add(CreateLibraryColumn("colPrg", "PRG", 82));
            libraryGrid.Columns.Add(CreateLibraryColumn("colChr", "CHR", 82));
            libraryGrid.Columns.Add(CreateLibraryColumn("colHeader", "Header", 58));
            libraryGrid.Columns.Add(CreateLibraryColumn("colSize", "Size", 82));
            DataGridViewTextBoxColumn detailsColumn = CreateLibraryColumn("colDetails", "Details", 230);
            detailsColumn.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            detailsColumn.MinimumWidth = 200;
            libraryGrid.Columns.Add(detailsColumn);

            libraryGrid.CellFormatting += libraryGrid_CellFormatting;
            libraryGrid.SelectionChanged += delegate(object sender, EventArgs e)
            {
                UpdateLibrarySelection();
            };
            libraryGrid.CellDoubleClick += delegate(object sender, DataGridViewCellEventArgs e)
            {
                if (e.RowIndex >= 0)
                {
                    InspectSelectedLibraryRom();
                }
            };
            libraryGrid.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    InspectSelectedLibraryRom();
                }
            };
            listBody.Controls.Add(libraryGrid);

            // ---- Selection / details strip ----
            librarySelectionPanel = new Panel();
            librarySelectionPanel.Dock = DockStyle.Fill;
            librarySelectionPanel.BackColor = palette.CardBackground;
            librarySelectionPanel.Margin = new Padding(0);
            librarySelectionPanel.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (Pen pen = new Pen(palette.CardBorder))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, librarySelectionPanel.Width - 1, librarySelectionPanel.Height - 1);
                }
            };
            librarySelectionLabel = new Label();
            librarySelectionLabel.AutoSize = false;
            librarySelectionLabel.Dock = DockStyle.Fill;
            librarySelectionLabel.BackColor = palette.CardBackground;
            librarySelectionLabel.ForeColor = palette.TextMuted;
            librarySelectionLabel.Font = new Font("Segoe UI", 8.75F, FontStyle.Regular);
            librarySelectionLabel.TextAlign = ContentAlignment.MiddleLeft;
            librarySelectionLabel.Padding = new Padding(12, 0, 12, 0);
            librarySelectionLabel.Text = LibraryHintText;
            librarySelectionPanel.Controls.Add(librarySelectionLabel);

            libraryLayout.Controls.Add(toolbarCard, 0, 0);
            libraryLayout.Controls.Add(listCard, 0, 1);
            libraryLayout.Controls.Add(librarySelectionPanel, 0, 2);
            libraryRootPanel.Controls.Add(libraryLayout);
            libraryHeaderFont = new Font("Segoe UI", 8.25F, FontStyle.Bold);
            ApplyLibraryTheme();
            page.Controls.Add(libraryRootPanel);
        }

        private DataGridViewTextBoxColumn CreateLibraryColumn(string name, string header, int width)
        {
            DataGridViewTextBoxColumn column = new DataGridViewTextBoxColumn();
            column.Name = name;
            column.HeaderText = header;
            column.Width = width;
            column.SortMode = DataGridViewColumnSortMode.Automatic;
            column.Resizable = DataGridViewTriState.True;
            return column;
        }

        private void libraryGrid_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || libraryGrid == null)
            {
                return;
            }
            LibraryRomEntry entry = libraryGrid.Rows[e.RowIndex].Tag as LibraryRomEntry;
            if (entry == null)
            {
                return;
            }
            if (e.ColumnIndex == 2)
            {
                if (entry.Status == LibraryStatusLevel.Valid)
                {
                    e.CellStyle.ForeColor = palette.StatusSuccess;
                }
                else if (entry.Status == LibraryStatusLevel.Warning)
                {
                    e.CellStyle.ForeColor = palette.StatusWarning;
                }
                else
                {
                    e.CellStyle.ForeColor = palette.StatusError;
                }
            }
            else if (e.ColumnIndex == 8)
            {
                e.CellStyle.ForeColor = palette.TextMuted;
            }
        }

        private void ApplyLibraryTheme()
        {
            if (libraryRootPanel == null)
            {
                return;
            }
            libraryRootPanel.BackColor = palette.AppBackground;
            libraryLayout.BackColor = palette.AppBackground;
            if (libraryToolbarGrid != null)
            {
                libraryToolbarGrid.BackColor = palette.CardBackground;
            }
            if (libraryFolderTextBox != null)
            {
                libraryFolderTextBox.BackColor = palette.InputBackground;
                libraryFolderTextBox.ForeColor = palette.TextPrimary;
            }
            if (libraryGrid != null)
            {
                libraryGrid.BackgroundColor = palette.CardBackground;
                libraryGrid.GridColor = palette.CardBorder;
                libraryGrid.DefaultCellStyle.BackColor = palette.CardBackground;
                libraryGrid.DefaultCellStyle.ForeColor = palette.TextPrimary;
                libraryGrid.DefaultCellStyle.SelectionBackColor = palette.PrimaryButtonBackground;
                libraryGrid.DefaultCellStyle.SelectionForeColor = Color.White;
                libraryGrid.AlternatingRowsDefaultCellStyle.BackColor = palette.FieldBackground;
                libraryGrid.AlternatingRowsDefaultCellStyle.ForeColor = palette.TextPrimary;
                libraryGrid.AlternatingRowsDefaultCellStyle.SelectionBackColor = palette.PrimaryButtonBackground;
                libraryGrid.AlternatingRowsDefaultCellStyle.SelectionForeColor = Color.White;
                libraryGrid.ColumnHeadersDefaultCellStyle.BackColor = palette.CardHeaderBackground;
                libraryGrid.ColumnHeadersDefaultCellStyle.ForeColor = palette.AccentText;
                libraryGrid.ColumnHeadersDefaultCellStyle.SelectionBackColor = palette.CardHeaderBackground;
                libraryGrid.ColumnHeadersDefaultCellStyle.SelectionForeColor = palette.AccentText;
                libraryGrid.ColumnHeadersDefaultCellStyle.Font = libraryHeaderFont;
                libraryGrid.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
                libraryGrid.ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 0, 0, 0);
                libraryGrid.EnableHeadersVisualStyles = false;
                libraryGrid.ClearSelection();
                libraryGrid.Invalidate();
            }
            if (librarySelectionPanel != null)
            {
                librarySelectionPanel.BackColor = palette.CardBackground;
                librarySelectionPanel.Invalidate();
            }
            if (librarySelectionLabel != null)
            {
                librarySelectionLabel.BackColor = palette.CardBackground;
            }
            if (libraryBrowseButton != null)
            {
                ApplyPrimaryButtonState(libraryBrowseButton);
            }
            if (libraryScanButton != null)
            {
                ApplySecondaryButtonState(libraryScanButton);
            }
            if (libraryInspectButton != null)
            {
                ApplySecondaryButtonState(libraryInspectButton);
            }
            if (libraryRecursiveCheckBox != null)
            {
                libraryRecursiveCheckBox.BackColor = palette.CardBackground;
                libraryRecursiveCheckBox.ForeColor = palette.TextPrimary;
                ApplyChoiceTheme(libraryRecursiveCheckBox);
            }
            UpdateLibrarySelection();
        }

        private void BrowseLibraryFolder()
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = "Select a folder containing NES / NSH ROM files";
                dialog.ShowNewFolderButton = false;
                string current = libraryFolderTextBox.Text.Trim();
                if (current.Length > 0 && Directory.Exists(current))
                {
                    dialog.SelectedPath = current;
                }
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    libraryFolderTextBox.Text = dialog.SelectedPath;
                    ScanLibraryFolder();
                }
            }
        }

        private void ScanLibraryFolder()
        {
            string folder = libraryFolderTextBox.Text.Trim();
            if (folder.Length == 0 || !Directory.Exists(folder))
            {
                MessageBox.Show(
                    this,
                    "Select a valid folder to scan.",
                    "NSH Reader Library",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                SetStatus("Library: folder not found", StatusTone.Error);
                return;
            }

            Cursor previousCursor = this.Cursor;
            try
            {
                this.Cursor = Cursors.WaitCursor;
                SetStatus("Library: scanning " + folder + "...", StatusTone.Info);
                Application.DoEvents();
                LibraryScanResult result = RomLibraryScanner.Scan(folder, libraryRecursiveCheckBox.Checked);
                PopulateLibrary(result);
            }
            catch (Exception ex)
            {
                SetStatus("Library scan failed - " + ex.Message, StatusTone.Error);
                MessageBox.Show(
                    this,
                    "Unable to scan the selected folder:\r\n" + ex.Message,
                    "NSH Reader Library",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                this.Cursor = previousCursor;
            }
        }

        private void PopulateLibrary(LibraryScanResult result)
        {
            libraryGrid.Rows.Clear();
            for (int index = 0; index < result.Entries.Count; index++)
            {
                LibraryRomEntry entry = result.Entries[index];
                int rowIndex = libraryGrid.Rows.Add(
                    entry.RelativePath,
                    entry.Format,
                    entry.StatusText,
                    entry.MapperBoard,
                    entry.PrgSizeText,
                    entry.ChrSizeText,
                    entry.HeaderSizeText,
                    entry.FileSizeText,
                    entry.StatusDetail);
                DataGridViewRow row = libraryGrid.Rows[rowIndex];
                row.Tag = entry;
                if (entry.StatusDetail.Length > 0)
                {
                    row.Cells[8].ToolTipText = entry.FilePath + "\r\n" + entry.StatusDetail;
                }
                else
                {
                    row.Cells[8].ToolTipText = entry.FilePath;
                }
            }
            libraryGrid.ClearSelection();
            libraryGrid.Invalidate();

            if (result.Entries.Count == 0)
            {
                librarySelectionLabel.Text = "No .nes or .nsh files found in the selected folder.";
                librarySelectionLabel.ForeColor = palette.StatusWarning;
                SetStatus("Library: no .nes or .nsh files found", StatusTone.Warning);
                return;
            }

            librarySelectionLabel.Text = string.Format(
                CultureInfo.InvariantCulture,
                "Scanned {0} ROM(s): {1} valid, {2} warning(s), {3} invalid. Double-click a row to open it in the Inspector.",
                result.Entries.Count,
                result.ValidCount,
                result.WarningCount,
                result.InvalidCount);
            StatusTone tone = result.InvalidCount > 0
                ? StatusTone.Error
                : (result.WarningCount > 0 ? StatusTone.Warning : StatusTone.Success);
            librarySelectionLabel.ForeColor = tone == StatusTone.Error
                ? palette.StatusError
                : (tone == StatusTone.Warning ? palette.StatusWarning : palette.StatusSuccess);
            string summary = string.Format(
                CultureInfo.InvariantCulture,
                "Library: {0} ROM(s) - {1} valid, {2} warning(s), {3} invalid",
                result.Entries.Count,
                result.ValidCount,
                result.WarningCount,
                result.InvalidCount);
            if (result.SkippedDirectories.Count > 0)
            {
                summary += ", " + result.SkippedDirectories.Count.ToString(CultureInfo.InvariantCulture) + " folder(s) skipped";
            }
            SetStatus(summary, tone);
        }

        private void UpdateLibrarySelection()
        {
            if (libraryGrid == null || librarySelectionLabel == null || libraryInspectButton == null)
            {
                return;
            }
            if (libraryGrid.SelectedRows.Count == 0)
            {
                libraryInspectButton.Enabled = false;
                librarySelectionLabel.ForeColor = palette.TextMuted;
                if (libraryGrid.Rows.Count == 0)
                {
                    librarySelectionLabel.Text = LibraryHintText;
                }
                return;
            }
            LibraryRomEntry entry = libraryGrid.SelectedRows[0].Tag as LibraryRomEntry;
            if (entry == null)
            {
                libraryInspectButton.Enabled = false;
                return;
            }
            libraryInspectButton.Enabled = true;
            string text = entry.FilePath +
                "   |   " + entry.Format +
                "   |   " + entry.StatusText;
            if (!string.IsNullOrEmpty(entry.StatusDetail))
            {
                text += "   |   " + entry.StatusDetail;
            }
            librarySelectionLabel.Text = text;
            if (entry.Status == LibraryStatusLevel.Valid)
            {
                librarySelectionLabel.ForeColor = palette.StatusSuccess;
            }
            else if (entry.Status == LibraryStatusLevel.Warning)
            {
                librarySelectionLabel.ForeColor = palette.StatusWarning;
            }
            else
            {
                librarySelectionLabel.ForeColor = palette.StatusError;
            }
        }

        private void InspectSelectedLibraryRom()
        {
            if (libraryGrid == null || libraryGrid.SelectedRows.Count == 0)
            {
                return;
            }
            LibraryRomEntry entry = libraryGrid.SelectedRows[0].Tag as LibraryRomEntry;
            if (entry != null)
            {
                OpenRomInInspector(entry.FilePath);
            }
        }
    }
}
