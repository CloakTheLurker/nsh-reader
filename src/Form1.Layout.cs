using System;
using System.Drawing;
using System.Windows.Forms;

namespace NshReader
{
    public partial class mainForm
    {
        private static readonly Color AppBackground = Color.FromArgb(237, 242, 248);
        private static readonly Color CardBackground = Color.White;
        private static readonly Color CardHeaderBackground = Color.FromArgb(232, 240, 252);
        private static readonly Color CardBorder = Color.FromArgb(207, 219, 234);
        private static readonly Color HeaderBackground = Color.FromArgb(23, 54, 93);
        private static readonly Color AccentBlue = Color.FromArgb(37, 99, 235);
        private static readonly Color AccentBlueLight = Color.FromArgb(59, 130, 246);
        private static readonly Color SecondaryButtonBackground = Color.FromArgb(232, 239, 249);
        private static readonly Color TextPrimary = Color.FromArgb(23, 34, 48);
        private static readonly Color TextMuted = Color.FromArgb(88, 104, 124);
        private static readonly Color FieldBackground = Color.FromArgb(247, 249, 252);
        private static readonly Color StatusSuccess = Color.FromArgb(21, 128, 61);
        private static readonly Color StatusWarning = Color.FromArgb(180, 83, 9);
        private static readonly Color StatusError = Color.FromArgb(185, 28, 28);

        private TableLayoutPanel rootLayout;
        private Panel headerPanel;
        private Panel statusPanel;
        private SplitContainer splitContainer;
        private TableLayoutPanel rightLayout;
        private Label appTitleLabel;
        private Label appSubtitleLabel;
        private Label summarySectionTitle;
        private Label detailsSectionTitle;
        private Label infoValueLabel;

        private void BuildRomVaultLayout()
        {
            this.SuspendLayout();
            this.DoubleBuffered = true;
            this.AutoScaleMode = AutoScaleMode.None;
            this.ClientSize = new Size(1300, 700);
            this.MinimumSize = new Size(1000, 640);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MaximizeBox = true;
            this.BackColor = AppBackground;
            this.Font = new Font("Segoe UI", 9F, FontStyle.Regular);

            // Detach the controls that are still parented to the original designer groups.
            menuStrip1.Dock = DockStyle.Fill;
            menuStrip1.BackColor = CardBackground;
            menuStrip1.ForeColor = TextPrimary;
            menuStrip1.Margin = new Padding(0);
            menuStrip1.Padding = new Padding(8, 2, 0, 2);

            // ------- Application header / quick actions -------
            headerPanel = new Panel();
            headerPanel.Dock = DockStyle.Fill;
            headerPanel.BackColor = HeaderBackground;
            headerPanel.Margin = new Padding(0);
            headerPanel.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (Pen pen = new Pen(AccentBlueLight, 3F))
                {
                    e.Graphics.DrawLine(pen, 0, headerPanel.Height - 2, headerPanel.Width, headerPanel.Height - 2);
                }
            };

            appTitleLabel = new Label();
            appTitleLabel.AutoSize = true;
            appTitleLabel.BackColor = HeaderBackground;
            appTitleLabel.ForeColor = Color.White;
            appTitleLabel.Font = new Font("Segoe UI", 16.5F, FontStyle.Bold);
            appTitleLabel.Location = new Point(20, 4);
            appTitleLabel.Text = "NSH READER";

            appSubtitleLabel = new Label();
            appSubtitleLabel.AutoSize = true;
            appSubtitleLabel.BackColor = HeaderBackground;
            appSubtitleLabel.ForeColor = Color.FromArgb(199, 216, 237);
            appSubtitleLabel.Font = new Font("Segoe UI", 8.75F, FontStyle.Regular);
            appSubtitleLabel.Location = new Point(22, 29);
            appSubtitleLabel.Text = "Version 0.9  |  NES / Famicom header inspector and EPROM prep";

            StyleButton(loadROMButton, true);
            loadROMButton.Text = "Load ROM";
            loadROMButton.Size = new Size(116, 34);
            loadROMButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;

            StyleButton(analyzeRomButton, false);
            analyzeRomButton.EnabledChanged += delegate(object sender, EventArgs e)
            {
                ApplySecondaryButtonState(analyzeRomButton);
            };
            analyzeRomButton.Text = "Re-analyze";
            analyzeRomButton.Size = new Size(116, 34);
            analyzeRomButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            ApplySecondaryButtonState(analyzeRomButton);

            headerPanel.Controls.Add(appTitleLabel);
            headerPanel.Controls.Add(appSubtitleLabel);
            headerPanel.Controls.Add(loadROMButton);
            headerPanel.Controls.Add(analyzeRomButton);
            headerPanel.Resize += delegate(object sender, EventArgs e)
            {
                SetHeaderButtonPositions();
            };

            // ------- Body split: controls on the left, readable info grids on the right -------
            splitContainer = new SplitContainer();
            splitContainer.Dock = DockStyle.Fill;
            splitContainer.Orientation = Orientation.Vertical;
            splitContainer.FixedPanel = FixedPanel.Panel1;
            splitContainer.IsSplitterFixed = true;
            splitContainer.SplitterWidth = 6;
            splitContainer.BackColor = AppBackground;
            splitContainer.Panel1.BackColor = AppBackground;
            splitContainer.Panel2.BackColor = AppBackground;
            splitContainer.Panel1.AutoScroll = true;
            splitContainer.Panel2.AutoScroll = true;

            BuildLeftSidebar();
            BuildRightPanel();

            // ------- Status footer -------
            statusPanel = new Panel();
            statusPanel.Dock = DockStyle.Fill;
            statusPanel.BackColor = Color.FromArgb(248, 250, 252);
            statusPanel.Margin = new Padding(0);
            statusPanel.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (Pen pen = new Pen(CardBorder))
                {
                    e.Graphics.DrawLine(pen, 0, 0, statusPanel.Width, 0);
                }
            };
            statusLabel.AutoSize = false;
            statusLabel.Dock = DockStyle.Fill;
            statusLabel.BackColor = statusPanel.BackColor;
            statusLabel.ForeColor = AccentBlue;
            statusLabel.Font = new Font("Segoe UI", 8.75F, FontStyle.Regular);
            statusLabel.TextAlign = ContentAlignment.MiddleLeft;
            statusLabel.Padding = new Padding(14, 0, 0, 0);
            statusLabel.Text = "Ready - load a ROM to inspect";
            statusPanel.Controls.Add(statusLabel);

            rootLayout = new TableLayoutPanel();
            rootLayout.Dock = DockStyle.Fill;
            rootLayout.ColumnCount = 1;
            rootLayout.RowCount = 4;
            rootLayout.BackColor = AppBackground;
            rootLayout.Margin = new Padding(0);
            rootLayout.Padding = new Padding(0);
            rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));
            rootLayout.Controls.Add(menuStrip1, 0, 0);
            rootLayout.Controls.Add(headerPanel, 0, 1);
            rootLayout.Controls.Add(splitContainer, 0, 2);
            rootLayout.Controls.Add(statusPanel, 0, 3);

            // Remove the original designer containers now that their controls live in the new layout.
            this.Controls.Clear();
            this.Controls.Add(rootLayout);

            splitContainer.SplitterDistance = 350;
            appTitleLabel.BringToFront();
            appSubtitleLabel.BringToFront();
            loadROMButton.BringToFront();
            analyzeRomButton.BringToFront();
            SetHeaderButtonPositions();
            this.Load += delegate(object sender, EventArgs e)
            {
                splitContainer.SplitterDistance = 350;
                SetHeaderButtonPositions();
            };
            this.Shown += delegate(object sender, EventArgs e)
            {
                splitContainer.SplitterDistance = 350;
                SetHeaderButtonPositions();
            };
            this.ResumeLayout(true);
        }

        private void BuildLeftSidebar()
        {
            Panel left = splitContainer.Panel1;
            left.Padding = new Padding(0);

            Label fileTitle;
            Panel fileBody;
            Panel fileCard = CreateCard("FILE", 124, out fileTitle, out fileBody);
            fileCard.Location = new Point(10, 8);
            fileCard.Size = new Size(316, 124);
            fileCard.Anchor = AnchorStyles.Top | AnchorStyles.Left;

            StyleSmallLabel(nesFileNameLabel);
            nesFileNameLabel.Text = "ROM PATH";
            nesFileNameLabel.Location = new Point(12, 4);
            nesFileNameLabel.Size = new Size(290, 15);
            fileBody.Controls.Add(nesFileNameLabel);

            StyleFieldTextBox(nesFileNameTextBox);
            nesFileNameTextBox.Location = new Point(12, 18);
            nesFileNameTextBox.Size = new Size(290, 20);
            fileBody.Controls.Add(nesFileNameTextBox);

            StyleSmallLabel(romNameLabel);
            romNameLabel.Text = "ROM NAME";
            romNameLabel.Location = new Point(12, 46);
            romNameLabel.Size = new Size(290, 15);
            fileBody.Controls.Add(romNameLabel);

            StyleFieldTextBox(romNameTextBox);
            romNameTextBox.Location = new Point(12, 60);
            romNameTextBox.Size = new Size(290, 20);
            fileBody.Controls.Add(romNameTextBox);
            left.Controls.Add(fileCard);

            Label headerTitle;
            Panel headerBody;
            Panel headerCard = CreateCard("ROM HEADER", 132, out headerTitle, out headerBody);
            headerCard.Location = new Point(10, 140);
            headerCard.Size = new Size(316, 132);
            headerCard.Anchor = AnchorStyles.Top | AnchorStyles.Left;

            StyleHexTextBox(hexTextBox);
            hexTextBox.Location = new Point(12, 4);
            hexTextBox.Size = new Size(290, 20);
            headerBody.Controls.Add(hexTextBox);

            StyleHexTextBox(asciiTextBox);
            asciiTextBox.Location = new Point(12, 29);
            asciiTextBox.Size = new Size(290, 20);
            headerBody.Controls.Add(asciiTextBox);

            StyleSmallLabel(cleanRomLabel);
            cleanRomLabel.BackColor = CardBackground;
            cleanRomLabel.Location = new Point(12, 52);
            cleanRomLabel.Size = new Size(180, 34);
            cleanRomLabel.Text = "Clean Rom Bytes 7 through 15:";
            cleanRomLabel.TextAlign = ContentAlignment.MiddleLeft;
            headerBody.Controls.Add(cleanRomLabel);

            StyleButton(cleanRomButton, false);
            cleanRomButton.EnabledChanged += delegate(object sender, EventArgs e)
            {
                ApplySecondaryButtonState(cleanRomButton);
            };
            cleanRomButton.Text = "Clean ROM";
            cleanRomButton.Location = new Point(202, 56);
            cleanRomButton.Size = new Size(100, 28);
            ApplySecondaryButtonState(cleanRomButton);
            headerBody.Controls.Add(cleanRomButton);
            left.Controls.Add(headerCard);

            Label prepTitle;
            Panel prepBody;
            Panel prepCard = CreateCard("PREP FOR EPROM BURNING", 276, out prepTitle, out prepBody);
            prepCard.Location = new Point(10, 280);
            prepCard.Size = new Size(316, 276);
            prepCard.Anchor = AnchorStyles.Top | AnchorStyles.Left;

            StyleCheckBox(remove16byteHeaderCheckBox);
            remove16byteHeaderCheckBox.Location = new Point(4, 4);
            remove16byteHeaderCheckBox.AutoSize = true;
            remove16byteHeaderCheckBox.Text = "Remove 16 Byte Nes Header";
            prepBody.Controls.Add(remove16byteHeaderCheckBox);

            StyleCheckBox(outputCHRPRGCheckBox);
            outputCHRPRGCheckBox.Location = new Point(22, 28);
            outputCHRPRGCheckBox.AutoSize = true;
            outputCHRPRGCheckBox.Text = "Output CHR / PRG";
            prepBody.Controls.Add(outputCHRPRGCheckBox);

            StyleRadio(autoSplitChrPrgRadioButton);
            autoSplitChrPrgRadioButton.Location = new Point(34, 54);
            autoSplitChrPrgRadioButton.AutoSize = true;
            autoSplitChrPrgRadioButton.Text = "Auto Split CHR / PRG";
            prepBody.Controls.Add(autoSplitChrPrgRadioButton);

            StyleRadio(manualSplitPrgChrRadioButton);
            manualSplitPrgChrRadioButton.Location = new Point(34, 80);
            manualSplitPrgChrRadioButton.AutoSize = true;
            manualSplitPrgChrRadioButton.Text = "Manual Split CHR / PRG";
            prepBody.Controls.Add(manualSplitPrgChrRadioButton);

            StyleRadio(eightKBSplitPrgChrRadioButton);
            eightKBSplitPrgChrRadioButton.Location = new Point(34, 106);
            eightKBSplitPrgChrRadioButton.AutoSize = true;
            eightKBSplitPrgChrRadioButton.Text = "8KB Chunks (Vs. Hardware)";
            prepBody.Controls.Add(eightKBSplitPrgChrRadioButton);

            StyleSmallLabel(prgSizeSplitLabel);
            prgSizeSplitLabel.Text = "PRG ROM:";
            prgSizeSplitLabel.Location = new Point(12, 137);
            prgSizeSplitLabel.Size = new Size(88, 20);
            prepBody.Controls.Add(prgSizeSplitLabel);

            StyleSplitTextBox(prgSizeSplitTextBox);
            prgSizeSplitTextBox.Location = new Point(202, 134);
            prgSizeSplitTextBox.Size = new Size(96, 22);
            prepBody.Controls.Add(prgSizeSplitTextBox);

            StyleSmallLabel(chrSizeSplitLabel);
            chrSizeSplitLabel.Text = "CHR ROM:";
            chrSizeSplitLabel.Location = new Point(12, 163);
            chrSizeSplitLabel.Size = new Size(88, 20);
            prepBody.Controls.Add(chrSizeSplitLabel);

            StyleSplitTextBox(chrSizeSplitTextBox);
            chrSizeSplitTextBox.Location = new Point(202, 160);
            chrSizeSplitTextBox.Size = new Size(96, 22);
            prepBody.Controls.Add(chrSizeSplitTextBox);

            StyleButton(prepRomButton, true);
            prepRomButton.EnabledChanged += delegate(object sender, EventArgs e)
            {
                ApplyPrimaryButtonState(prepRomButton);
            };
            prepRomButton.Text = "Prep ROM";
            prepRomButton.Location = new Point(12, 206);
            prepRomButton.Size = new Size(290, 32);
            ApplyPrimaryButtonState(prepRomButton);
            prepBody.Controls.Add(prepRomButton);
            left.Controls.Add(prepCard);
        }

        private void BuildRightPanel()
        {
            Panel right = splitContainer.Panel2;
            right.Padding = new Padding(0);

            rightLayout = new TableLayoutPanel();
            rightLayout.Dock = DockStyle.Top;
            rightLayout.AutoSize = false;
            rightLayout.ColumnCount = 1;
            rightLayout.RowCount = 3;
            rightLayout.BackColor = AppBackground;
            rightLayout.Margin = new Padding(0);
            rightLayout.Padding = new Padding(0);
            rightLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 200F));
            rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 200F));
            rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 184F));
            rightLayout.Height = 584;
            right.Controls.Add(rightLayout);

            Label romInfoTitle;
            Panel romInfoBody;
            Panel romInfoCard = CreateCard("ROM INFORMATION", 192, out romInfoTitle, out romInfoBody);
            romInfoCard.Dock = DockStyle.Fill;
            romInfoCard.Margin = new Padding(10, 6, 10, 8);
            romInfoBody.Padding = new Padding(12, 8, 12, 8);

            TableLayoutPanel romInfoGrid = CreateInfoGrid(6);
            AddInfoPair(romInfoGrid, 0, 0, mapperLabel, mapperTextBox, 3, CardBackground);
            AddInfoPair(romInfoGrid, 1, 0, mirroringLabel, mirroringTextBox, 3, FieldBackground);
            AddInfoPair(romInfoGrid, 2, 0, prgSizeLabel, prgSizeTextBox, 1, CardBackground);
            AddInfoPair(romInfoGrid, 2, 2, chrSizeLabel, chrSizeTextBox, 1, CardBackground);
            AddInfoPair(romInfoGrid, 3, 0, trainerLabel, trainerTextBox, 1, FieldBackground);
            AddInfoPair(romInfoGrid, 3, 2, batteryLabel, batteryTextBox, 1, FieldBackground);
            AddInfoPair(romInfoGrid, 4, 0, labelFourScreenMode, textBoxFourScreenMode, 1, CardBackground);
            AddInfoPair(romInfoGrid, 4, 2, labelVsUnisystem, textBoxVSUnisystem, 1, CardBackground);
            AddInfoPair(romInfoGrid, 5, 0, labelPlayChoice10, textBoxPlayChoice10, 1, FieldBackground);
            AddInfoPair(romInfoGrid, 5, 2, tvSystemLabel, tvSystemTextBox, 1, FieldBackground);
            romInfoBody.Controls.Add(romInfoGrid);
            rightLayout.Controls.Add(romInfoCard, 0, 0);

            Label detailsTitle;
            Panel detailsBody;
            Panel detailsCard = CreateCard("NES 2.0 / NSH HEADER DETAILS", 192, out detailsTitle, out detailsBody);
            detailsCard.Dock = DockStyle.Fill;
            detailsCard.Margin = new Padding(10, 0, 10, 8);
            detailsBody.Padding = new Padding(12, 8, 12, 8);
            detailsSectionTitle = detailsTitle;

            TableLayoutPanel detailsGrid = CreateInfoGrid(6);
            AddInfoPair(detailsGrid, 0, 0, subMapperLabel, submapperTextBox, 1, CardBackground);
            AddInfoPair(detailsGrid, 0, 2, planeLabel, planeTextBox, 1, CardBackground);

            infoValueLabel = new Label();
            infoValueLabel.Text = "Details:";
            AddInfoPair(detailsGrid, 1, 0, infoValueLabel, submapperInfoTextBox, 3, FieldBackground);

            AddInfoPair(detailsGrid, 2, 0, prgExtendedLabel, prgExtendedTextBox, 1, CardBackground);
            AddInfoPair(detailsGrid, 2, 2, chrExtendedLabel, chrExtendedTextBox, 1, CardBackground);
            AddInfoPair(detailsGrid, 3, 0, prgRAMLabel, prgRAMTextBox, 1, FieldBackground);
            AddInfoPair(detailsGrid, 3, 2, batteryBackedPRGRAMLabel, batteryBackedPRGRAMTextBox, 1, FieldBackground);
            AddInfoPair(detailsGrid, 4, 0, chrRAMLabel, chrRAMTextBox, 1, CardBackground);
            AddInfoPair(detailsGrid, 4, 2, batteryBackedCHRRAMLabel, batteryBackedCHRRAMTextBox, 1, CardBackground);
            AddInfoPair(detailsGrid, 5, 0, vsPPULabel, vsPPUTextBox, 1, FieldBackground);
            AddInfoPair(detailsGrid, 5, 2, vsModeLabel, vsModeTextBox, 1, FieldBackground);
            detailsBody.Controls.Add(detailsGrid);
            rightLayout.Controls.Add(detailsCard, 0, 1);

            Label summaryTitle;
            Panel summaryBody;
            Panel summaryCard = CreateCard("EXAMPLE ROMS / SUMMARY", 176, out summaryTitle, out summaryBody);
            summaryCard.Dock = DockStyle.Fill;
            summaryCard.Margin = new Padding(10, 0, 10, 8);
            summaryBody.Padding = new Padding(12, 8, 12, 8);
            summarySectionTitle = summaryTitle;

            Panel summaryHost = new Panel();
            summaryHost.Dock = DockStyle.Fill;
            summaryHost.BackColor = FieldBackground;
            summaryHost.Padding = new Padding(1);
            summaryHost.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (Pen pen = new Pen(CardBorder))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, summaryHost.Width - 1, summaryHost.Height - 1);
                }
            };
            StyleValueTextBox(exampleRomsTextBox);
            exampleRomsTextBox.Multiline = true;
            exampleRomsTextBox.ScrollBars = ScrollBars.Vertical;
            exampleRomsTextBox.Dock = DockStyle.Fill;
            exampleRomsTextBox.Margin = new Padding(0);
            exampleRomsTextBox.BackColor = FieldBackground;
            exampleRomsTextBox.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            exampleRomsTextBox.Text = "Load an iNES, NES 2.0 or NSH ROM to inspect its header.";
            summaryHost.Controls.Add(exampleRomsTextBox);
            summaryBody.Controls.Add(summaryHost);
            rightLayout.Controls.Add(summaryCard, 0, 2);
        }

        private Panel CreateCard(string title, int height, out Label titleLabel, out Panel body)
        {
            Panel card = new Panel();
            card.BackColor = CardBackground;
            card.Padding = new Padding(1);
            card.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (Pen pen = new Pen(CardBorder))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
                }
            };

            TableLayoutPanel shell = new TableLayoutPanel();
            shell.Dock = DockStyle.Fill;
            shell.ColumnCount = 1;
            shell.RowCount = 2;
            shell.BackColor = CardBackground;
            shell.Margin = new Padding(0);
            shell.Padding = new Padding(0);
            shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
            shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            titleLabel = new Label();
            titleLabel.AutoSize = false;
            titleLabel.Dock = DockStyle.Fill;
            titleLabel.BackColor = CardHeaderBackground;
            titleLabel.ForeColor = AccentBlue;
            titleLabel.Font = new Font("Segoe UI", 8.75F, FontStyle.Bold);
            titleLabel.TextAlign = ContentAlignment.MiddleLeft;
            titleLabel.Padding = new Padding(12, 0, 0, 0);
            titleLabel.Margin = new Padding(0);
            titleLabel.Text = title;

            body = new Panel();
            body.Dock = DockStyle.Fill;
            body.BackColor = CardBackground;
            body.Margin = new Padding(0);

            shell.Controls.Add(titleLabel, 0, 0);
            shell.Controls.Add(body, 0, 1);
            card.Controls.Add(shell);
            return card;
        }

        private TableLayoutPanel CreateInfoGrid(int rows)
        {
            TableLayoutPanel grid = new TableLayoutPanel();
            grid.Dock = DockStyle.Fill;
            grid.ColumnCount = 4;
            grid.RowCount = rows;
            grid.BackColor = CardBackground;
            grid.Margin = new Padding(0);
            grid.Padding = new Padding(0);
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 23F));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 27F));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 23F));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 27F));
            for (int row = 0; row < rows; row++)
            {
                grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
            }
            return grid;
        }

        private void AddInfoPair(TableLayoutPanel grid, int row, int labelColumn, Label label, TextBox value, int valueSpan, Color rowBack)
        {
            StyleSmallLabel(label);
            label.Dock = DockStyle.Fill;
            label.BackColor = rowBack;
            label.Margin = new Padding(6, 0, 4, 0);
            styleValueColumn(value, rowBack);
            grid.Controls.Add(label, labelColumn, row);
            grid.Controls.Add(value, labelColumn + 1, row);
            if (valueSpan > 1)
            {
                grid.SetColumnSpan(value, valueSpan);
            }
        }

        private void styleValueColumn(TextBox value, Color backColor)
        {
            value.BorderStyle = BorderStyle.None;
            value.ReadOnly = true;
            value.TabStop = false;
            value.BackColor = backColor;
            value.ForeColor = TextPrimary;
            value.Font = new Font("Segoe UI", 9.25F, FontStyle.Regular);
            value.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            value.Margin = new Padding(4, 2, 6, 2);
        }

        private void StyleValueTextBox(TextBox box)
        {
            box.BorderStyle = BorderStyle.None;
            box.ReadOnly = true;
            box.TabStop = false;
            box.BackColor = CardBackground;
            box.ForeColor = TextPrimary;
            box.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);
            box.Margin = new Padding(0);
        }

        private void StyleFieldTextBox(TextBox box)
        {
            box.BorderStyle = BorderStyle.FixedSingle;
            box.ReadOnly = true;
            box.TabStop = false;
            box.BackColor = FieldBackground;
            box.ForeColor = TextPrimary;
            box.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
        }

        private void StyleHexTextBox(TextBox box)
        {
            box.BorderStyle = BorderStyle.FixedSingle;
            box.ReadOnly = true;
            box.TabStop = false;
            box.BackColor = FieldBackground;
            box.ForeColor = TextPrimary;
            box.Font = new Font("Consolas", 8F, FontStyle.Regular);
        }

        private void StyleSplitTextBox(TextBox box)
        {
            box.BorderStyle = BorderStyle.FixedSingle;
            box.BackColor = Color.White;
            box.ForeColor = TextPrimary;
            box.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            box.TextAlign = HorizontalAlignment.Right;
        }

        private void StyleSmallLabel(Label label)
        {
            label.AutoSize = false;
            label.BackColor = CardBackground;
            label.ForeColor = TextMuted;
            label.Font = new Font("Segoe UI", 8.25F, FontStyle.Bold);
            label.TextAlign = ContentAlignment.MiddleLeft;
            label.Margin = new Padding(0);
        }

        private void StyleCheckBox(CheckBox box)
        {
            box.BackColor = CardBackground;
            box.ForeColor = TextPrimary;
            box.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
        }

        private void StyleRadio(RadioButton button)
        {
            button.BackColor = CardBackground;
            button.ForeColor = TextPrimary;
            button.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
        }

        private void StyleButton(Button button, bool primary)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.UseVisualStyleBackColor = false;
            button.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            button.Cursor = Cursors.Hand;
            button.FlatAppearance.BorderSize = 1;
            if (primary)
            {
                button.BackColor = AccentBlue;
                button.ForeColor = Color.White;
                button.FlatAppearance.BorderColor = AccentBlue;
                button.FlatAppearance.MouseOverBackColor = AccentBlueLight;
            }
            else
            {
                button.BackColor = SecondaryButtonBackground;
                button.ForeColor = TextPrimary;
                button.FlatAppearance.BorderColor = CardBorder;
                button.FlatAppearance.MouseOverBackColor = Color.FromArgb(217, 229, 246);
            }
        }

        private void ApplySecondaryButtonState(Button button)
        {
            if (button.Enabled)
            {
                button.BackColor = SecondaryButtonBackground;
                button.ForeColor = TextPrimary;
                button.FlatAppearance.BorderColor = CardBorder;
                button.FlatAppearance.MouseOverBackColor = Color.FromArgb(217, 229, 246);
            }
            else
            {
                button.BackColor = Color.FromArgb(239, 243, 248);
                button.ForeColor = Color.FromArgb(148, 163, 184);
                button.FlatAppearance.BorderColor = Color.FromArgb(220, 227, 236);
                button.FlatAppearance.MouseOverBackColor = Color.FromArgb(239, 243, 248);
            }
        }

        private void ApplyPrimaryButtonState(Button button)
        {
            if (button.Enabled)
            {
                button.BackColor = AccentBlue;
                button.ForeColor = Color.White;
                button.FlatAppearance.BorderColor = AccentBlue;
                button.FlatAppearance.MouseOverBackColor = AccentBlueLight;
            }
            else
            {
                button.BackColor = Color.FromArgb(203, 213, 225);
                button.ForeColor = Color.FromArgb(86, 101, 120);
                button.FlatAppearance.BorderColor = Color.FromArgb(186, 198, 214);
                button.FlatAppearance.MouseOverBackColor = Color.FromArgb(203, 213, 225);
            }
        }

        private void SetHeaderButtonPositions()
        {
            if (headerPanel == null || loadROMButton == null || analyzeRomButton == null)
            {
                return;
            }
            int right = headerPanel.ClientSize.Width - 20;
            loadROMButton.Location = new Point(right - loadROMButton.Width, 11);
            analyzeRomButton.Location = new Point(loadROMButton.Left - 8 - analyzeRomButton.Width, 11);
        }

        private void SetStatus(string text, Color color)
        {
            if (statusLabel == null)
            {
                return;
            }
            statusLabel.Text = text;
            statusLabel.ForeColor = color;
        }
    }
}
