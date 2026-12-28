using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace NshReader
{
    public partial class mainForm
    {
        private enum StatusTone
        {
            Info,
            Success,
            Warning,
            Error
        }

        private sealed class UiPalette
        {
            public Color AppBackground;
            public Color CardBackground;
            public Color CardHeaderBackground;
            public Color CardBorder;
            public Color HeaderBackground;
            public Color HeaderAccent;
            public Color HeaderTitle;
            public Color HeaderSubtitle;
            public Color AccentText;
            public Color PrimaryButtonBackground;
            public Color PrimaryButtonHover;
            public Color SecondaryButtonBackground;
            public Color SecondaryButtonHover;
            public Color SecondaryButtonDisabledBackground;
            public Color SecondaryButtonDisabledForeground;
            public Color SecondaryButtonDisabledBorder;
            public Color PrimaryDisabledBackground;
            public Color PrimaryDisabledForeground;
            public Color PrimaryDisabledBorder;
            public Color TextPrimary;
            public Color TextMuted;
            public Color FieldBackground;
            public Color InputBackground;
            public Color StatusBackground;
            public Color StatusInfo;
            public Color StatusSuccess;
            public Color StatusWarning;
            public Color StatusError;
            public Color MenuBackground;
            public Color MenuForeground;
            public Color MenuDisabledForeground;
            public Color MenuSelectedBackground;
            public Color MenuBorder;
            public Color MenuImageMargin;
            public Color ChoiceDisabledForeground;
        }

        private static readonly UiPalette LightPalette = CreateLightPalette();
        private static readonly UiPalette DarkPalette = CreateDarkPalette();

        private UiPalette palette = LightPalette;
        private bool darkMode;

        private readonly List<Panel> themedCards = new List<Panel>();
        private readonly List<TableLayoutPanel> cardShells = new List<TableLayoutPanel>();
        private readonly List<Label> sectionTitleLabels = new List<Label>();
        private readonly List<Panel> cardBodies = new List<Panel>();
        private readonly List<TableLayoutPanel> infoGrids = new List<TableLayoutPanel>();
        private readonly List<Label> smallLabels = new List<Label>();
        private readonly List<KeyValuePair<Control, bool>> infoGridControls = new List<KeyValuePair<Control, bool>>();
        private readonly List<TextBox> fieldTextBoxes = new List<TextBox>();
        private readonly List<TextBox> hexTextBoxes = new List<TextBox>();
        private readonly List<TextBox> splitTextBoxes = new List<TextBox>();
        private readonly List<Control> choiceControls = new List<Control>();
        private Panel summaryHost;

        private TableLayoutPanel rootLayout;
        private Panel headerPanel;
        private Panel statusPanel;
        private SplitContainer splitContainer;
        private TableLayoutPanel rightLayout;
        private TableLayoutPanel tabsRoot;
        private Panel tabStrip;
        private Panel tabContentHost;
        private ThemedTabButton inspectorTabButton;
        private ThemedTabButton libraryTabButton;
        private ThemedTabButton epromTabButton;
        private Panel inspectorTabPage;
        private Panel libraryTabPage;
        private Panel epromTabPage;
        private int selectedTabIndex;
        private Label appTitleLabel;
        private Label summarySectionTitle;
        private Label detailsSectionTitle;
        private Label infoValueLabel;
        private ToolStripMenuItem viewToolStripMenuItem;
        private ToolStripMenuItem darkModeToolStripMenuItem;
        private StatusTone currentStatusTone = StatusTone.Info;

        private static UiPalette CreateLightPalette()
        {
            UiPalette p = new UiPalette();
            p.AppBackground = Color.FromArgb(237, 242, 248);
            p.CardBackground = Color.White;
            p.CardHeaderBackground = Color.FromArgb(232, 240, 252);
            p.CardBorder = Color.FromArgb(207, 219, 234);
            p.HeaderBackground = Color.FromArgb(23, 54, 93);
            p.HeaderAccent = Color.FromArgb(59, 130, 246);
            p.HeaderTitle = Color.White;
            p.HeaderSubtitle = Color.FromArgb(199, 216, 237);
            p.AccentText = Color.FromArgb(37, 99, 235);
            p.PrimaryButtonBackground = Color.FromArgb(37, 99, 235);
            p.PrimaryButtonHover = Color.FromArgb(59, 130, 246);
            p.SecondaryButtonBackground = Color.FromArgb(232, 239, 249);
            p.SecondaryButtonHover = Color.FromArgb(217, 229, 246);
            p.SecondaryButtonDisabledBackground = Color.FromArgb(239, 243, 248);
            p.SecondaryButtonDisabledForeground = Color.FromArgb(120, 134, 153);
            p.SecondaryButtonDisabledBorder = Color.FromArgb(220, 227, 236);
            p.PrimaryDisabledBackground = Color.FromArgb(203, 213, 225);
            p.PrimaryDisabledForeground = Color.FromArgb(88, 104, 124);
            p.PrimaryDisabledBorder = Color.FromArgb(186, 198, 214);
            p.TextPrimary = Color.FromArgb(23, 34, 48);
            p.TextMuted = Color.FromArgb(88, 104, 124);
            p.FieldBackground = Color.FromArgb(247, 249, 252);
            p.InputBackground = Color.White;
            p.StatusBackground = Color.FromArgb(248, 250, 252);
            p.StatusInfo = Color.FromArgb(37, 99, 235);
            p.StatusSuccess = Color.FromArgb(21, 128, 61);
            p.StatusWarning = Color.FromArgb(180, 83, 9);
            p.StatusError = Color.FromArgb(185, 28, 28);
            p.MenuBackground = Color.White;
            p.MenuForeground = Color.FromArgb(23, 34, 48);
            p.MenuDisabledForeground = Color.FromArgb(148, 163, 184);
            p.MenuSelectedBackground = Color.FromArgb(232, 239, 249);
            p.MenuBorder = Color.FromArgb(207, 219, 234);
            p.MenuImageMargin = Color.FromArgb(245, 248, 252);
            p.ChoiceDisabledForeground = Color.FromArgb(130, 142, 158);
            return p;
        }

        private static UiPalette CreateDarkPalette()
        {
            UiPalette p = new UiPalette();
            p.AppBackground = Color.FromArgb(15, 23, 42);
            p.CardBackground = Color.FromArgb(22, 32, 50);
            p.CardHeaderBackground = Color.FromArgb(26, 43, 67);
            p.CardBorder = Color.FromArgb(44, 61, 86);
            p.HeaderBackground = Color.FromArgb(10, 24, 46);
            p.HeaderAccent = Color.FromArgb(59, 130, 246);
            p.HeaderTitle = Color.FromArgb(244, 248, 255);
            p.HeaderSubtitle = Color.FromArgb(166, 190, 220);
            p.AccentText = Color.FromArgb(125, 179, 255);
            p.PrimaryButtonBackground = Color.FromArgb(37, 99, 235);
            p.PrimaryButtonHover = Color.FromArgb(59, 130, 246);
            p.SecondaryButtonBackground = Color.FromArgb(30, 47, 73);
            p.SecondaryButtonHover = Color.FromArgb(40, 62, 95);
            p.SecondaryButtonDisabledBackground = Color.FromArgb(24, 36, 56);
            p.SecondaryButtonDisabledForeground = Color.FromArgb(160, 176, 198);
            p.SecondaryButtonDisabledBorder = Color.FromArgb(43, 61, 86);
            p.PrimaryDisabledBackground = Color.FromArgb(38, 54, 78);
            p.PrimaryDisabledForeground = Color.FromArgb(172, 188, 210);
            p.PrimaryDisabledBorder = Color.FromArgb(52, 71, 98);
            p.TextPrimary = Color.FromArgb(228, 236, 247);
            p.TextMuted = Color.FromArgb(149, 166, 190);
            p.FieldBackground = Color.FromArgb(25, 39, 61);
            p.InputBackground = Color.FromArgb(15, 28, 47);
            p.StatusBackground = Color.FromArgb(13, 24, 41);
            p.StatusInfo = Color.FromArgb(125, 179, 255);
            p.StatusSuccess = Color.FromArgb(74, 222, 128);
            p.StatusWarning = Color.FromArgb(251, 191, 36);
            p.StatusError = Color.FromArgb(248, 113, 113);
            p.MenuBackground = Color.FromArgb(22, 32, 50);
            p.MenuForeground = Color.FromArgb(228, 236, 247);
            p.MenuDisabledForeground = Color.FromArgb(118, 136, 160);
            p.MenuSelectedBackground = Color.FromArgb(37, 56, 86);
            p.MenuBorder = Color.FromArgb(44, 61, 86);
            p.MenuImageMargin = Color.FromArgb(18, 29, 46);
            p.ChoiceDisabledForeground = Color.FromArgb(137, 156, 181);
            return p;
        }

        private sealed class ThemeColorTable : ProfessionalColorTable
        {
            private readonly UiPalette colors;

            public ThemeColorTable(UiPalette colors)
            {
                this.colors = colors;
            }

            public override Color ToolStripDropDownBackground { get { return colors.MenuBackground; } }
            public override Color MenuBorder { get { return colors.MenuBorder; } }
            public override Color MenuItemBorder { get { return colors.MenuSelectedBackground; } }
            public override Color MenuItemSelected { get { return colors.MenuSelectedBackground; } }
            public override Color MenuItemSelectedGradientBegin { get { return colors.MenuSelectedBackground; } }
            public override Color MenuItemSelectedGradientEnd { get { return colors.MenuSelectedBackground; } }
            public override Color MenuItemPressedGradientBegin { get { return colors.MenuBackground; } }
            public override Color MenuItemPressedGradientEnd { get { return colors.MenuBackground; } }
            public override Color ImageMarginGradientBegin { get { return colors.MenuImageMargin; } }
            public override Color ImageMarginGradientMiddle { get { return colors.MenuImageMargin; } }
            public override Color ImageMarginGradientEnd { get { return colors.MenuImageMargin; } }
            public override Color ToolStripBorder { get { return colors.MenuBorder; } }
            public override Color SeparatorDark { get { return colors.MenuBorder; } }
            public override Color SeparatorLight { get { return colors.MenuBorder; } }
            public override Color CheckBackground { get { return colors.MenuSelectedBackground; } }
            public override Color CheckSelectedBackground { get { return colors.MenuSelectedBackground; } }
            public override Color CheckPressedBackground { get { return colors.MenuSelectedBackground; } }
        }

        private sealed class ThemedMenuRenderer : ToolStripProfessionalRenderer
        {
            private readonly UiPalette colors;

            public ThemedMenuRenderer(ThemeColorTable table, UiPalette colors)
                : base(table)
            {
                this.colors = colors;
            }

            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                e.TextColor = e.Item.Enabled ? colors.MenuForeground : colors.MenuDisabledForeground;
                base.OnRenderItemText(e);
            }

            protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
            {
                e.ArrowColor = e.Item.Enabled ? colors.MenuForeground : colors.MenuDisabledForeground;
                base.OnRenderArrow(e);
            }

            protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
            {
                Rectangle bounds = e.ImageRectangle;
                if (bounds.Width <= 0 || bounds.Height <= 0)
                {
                    bounds = new Rectangle(4, 4, 16, 16);
                }
                int width = bounds.Width;
                int height = bounds.Height;
                Point[] points = new Point[]
                {
                    new Point(bounds.Left + width / 4, bounds.Top + height / 2),
                    new Point(bounds.Left + width * 5 / 12, bounds.Top + height * 3 / 4),
                    new Point(bounds.Left + width * 4 / 5, bounds.Top + height / 4)
                };
                using (Pen check = new Pen(colors.AccentText, 2F))
                {
                    check.LineJoin = LineJoin.Round;
                    check.StartCap = LineCap.Round;
                    check.EndCap = LineCap.Round;
                    e.Graphics.DrawLines(check, points);
                }
            }
        }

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
            this.BackColor = palette.AppBackground;
            this.Font = new Font("Segoe UI", 9F, FontStyle.Regular);

            // Detach the controls that are still parented to the original designer groups.
            menuStrip1.Dock = DockStyle.Fill;
            menuStrip1.BackColor = palette.MenuBackground;
            menuStrip1.ForeColor = palette.MenuForeground;
            menuStrip1.Margin = new Padding(0);
            menuStrip1.Padding = new Padding(8, 2, 0, 2);
            BuildViewMenu();

            // ------- Application header / quick actions -------
            headerPanel = new Panel();
            headerPanel.Dock = DockStyle.Fill;
            headerPanel.BackColor = palette.HeaderBackground;
            headerPanel.Margin = new Padding(0);
            headerPanel.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (Pen pen = new Pen(palette.HeaderAccent, 3F))
                {
                    e.Graphics.DrawLine(pen, 0, headerPanel.Height - 2, headerPanel.Width, headerPanel.Height - 2);
                }
            };

            appTitleLabel = new Label();
            appTitleLabel.AutoSize = true;
            appTitleLabel.BackColor = palette.HeaderBackground;
            appTitleLabel.ForeColor = palette.HeaderTitle;
            appTitleLabel.Font = new Font("Segoe UI", 17F, FontStyle.Bold);
            appTitleLabel.Location = new Point(20, 13);
            appTitleLabel.Text = "NSH READER";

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
            splitContainer.BackColor = palette.AppBackground;
            splitContainer.Panel1.BackColor = palette.AppBackground;
            splitContainer.Panel2.BackColor = palette.AppBackground;
            splitContainer.Panel1.AutoScroll = true;
            splitContainer.Panel2.AutoScroll = true;

            BuildLeftSidebar();
            BuildRightPanel();
            BuildMainTabs();

            // ------- Status footer -------
            statusPanel = new Panel();
            statusPanel.Dock = DockStyle.Fill;
            statusPanel.BackColor = palette.StatusBackground;
            statusPanel.Margin = new Padding(0);
            statusPanel.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (Pen pen = new Pen(palette.CardBorder))
                {
                    e.Graphics.DrawLine(pen, 0, 0, statusPanel.Width, 0);
                }
            };
            statusLabel.AutoSize = false;
            statusLabel.Dock = DockStyle.Fill;
            statusLabel.BackColor = palette.StatusBackground;
            statusLabel.ForeColor = palette.StatusInfo;
            statusLabel.Font = new Font("Segoe UI", 8.75F, FontStyle.Regular);
            statusLabel.TextAlign = ContentAlignment.MiddleLeft;
            statusLabel.Padding = new Padding(14, 0, 0, 0);
            statusLabel.Text = "Ready - load a ROM to inspect";
            statusPanel.Controls.Add(statusLabel);

            rootLayout = new TableLayoutPanel();
            rootLayout.Dock = DockStyle.Fill;
            rootLayout.ColumnCount = 1;
            rootLayout.RowCount = 4;
            rootLayout.BackColor = palette.AppBackground;
            rootLayout.Margin = new Padding(0);
            rootLayout.Padding = new Padding(0);
            rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));
            rootLayout.Controls.Add(menuStrip1, 0, 0);
            rootLayout.Controls.Add(headerPanel, 0, 1);
            rootLayout.Controls.Add(tabsRoot, 0, 2);
            rootLayout.Controls.Add(statusPanel, 0, 3);

            // Remove the original designer containers now that their controls live in the new layout.
            this.Controls.Clear();
            this.Controls.Add(rootLayout);

            splitContainer.SplitterDistance = 350;
            appTitleLabel.BringToFront();
            loadROMButton.BringToFront();
            analyzeRomButton.BringToFront();
            SetHeaderButtonPositions();
            this.Load += delegate(object sender, EventArgs e)
            {
                if (selectedTabIndex == 1 && splitContainer != null)
                {
                    try { splitContainer.SplitterDistance = 350; }
                    catch { }
                }
                SetHeaderButtonPositions();
            };
            this.Shown += delegate(object sender, EventArgs e)
            {
                if (selectedTabIndex == 1 && splitContainer != null)
                {
                    try { splitContainer.SplitterDistance = 350; }
                    catch { }
                }
                SetHeaderButtonPositions();
            };
            ApplyTheme();
            this.ResumeLayout(true);
        }

        private void BuildMainTabs()
        {
            tabsRoot = new TableLayoutPanel();
            tabsRoot.Dock = DockStyle.Fill;
            tabsRoot.ColumnCount = 1;
            tabsRoot.RowCount = 2;
            tabsRoot.BackColor = palette.AppBackground;
            tabsRoot.Margin = new Padding(0);
            tabsRoot.Padding = new Padding(0);
            tabsRoot.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tabsRoot.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            tabsRoot.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            tabStrip = new Panel();
            tabStrip.Dock = DockStyle.Fill;
            tabStrip.BackColor = palette.AppBackground;
            tabStrip.Margin = new Padding(0);
            tabStrip.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (Pen border = new Pen(palette.CardBorder))
                {
                    e.Graphics.DrawLine(border, 0, tabStrip.Height - 1, tabStrip.Width, tabStrip.Height - 1);
                }
            };

            inspectorTabButton = new ThemedTabButton();
            inspectorTabButton.Text = "Inspector";
            inspectorTabButton.Location = new Point(154, 4);
            inspectorTabButton.Size = new Size(142, 32);
            inspectorTabButton.Click += delegate(object sender, EventArgs e)
            {
                SelectMainTab(1);
            };

            libraryTabButton = new ThemedTabButton();
            libraryTabButton.Text = "Library";
            libraryTabButton.Location = new Point(10, 4);
            libraryTabButton.Size = new Size(142, 32);
            libraryTabButton.Click += delegate(object sender, EventArgs e)
            {
                SelectMainTab(0);
            };

            epromTabButton = new ThemedTabButton();
            epromTabButton.Text = "EPROM Burning";
            epromTabButton.Location = new Point(298, 4);
            epromTabButton.Size = new Size(160, 32);
            epromTabButton.Click += delegate(object sender, EventArgs e)
            {
                SelectMainTab(2);
            };

            tabStrip.Controls.Add(libraryTabButton);
            tabStrip.Controls.Add(inspectorTabButton);
            tabStrip.Controls.Add(epromTabButton);

            tabContentHost = new Panel();
            tabContentHost.Dock = DockStyle.Fill;
            tabContentHost.BackColor = palette.AppBackground;
            tabContentHost.Margin = new Padding(0);
            tabContentHost.Padding = new Padding(0);

            inspectorTabPage = new Panel();
            inspectorTabPage.Dock = DockStyle.Fill;
            inspectorTabPage.BackColor = palette.AppBackground;
            inspectorTabPage.Padding = new Padding(0);
            inspectorTabPage.Controls.Add(splitContainer);

            libraryTabPage = new Panel();
            libraryTabPage.Dock = DockStyle.Fill;
            libraryTabPage.BackColor = palette.AppBackground;
            libraryTabPage.Padding = new Padding(0);
            BuildLibraryPanel(libraryTabPage);

            epromTabPage = new Panel();
            epromTabPage.Dock = DockStyle.Fill;
            epromTabPage.BackColor = palette.AppBackground;
            epromTabPage.Padding = new Padding(0);
            BuildEpromTab(epromTabPage);

            tabContentHost.Controls.Add(epromTabPage);
            tabContentHost.Controls.Add(inspectorTabPage);
            tabContentHost.Controls.Add(libraryTabPage);
            tabsRoot.Controls.Add(tabStrip, 0, 0);
            tabsRoot.Controls.Add(tabContentHost, 0, 1);
            SelectMainTab(0);
        }

        private void SelectMainTab(int tabIndex)
        {
            selectedTabIndex = tabIndex;
            if (libraryTabPage != null)
            {
                libraryTabPage.Visible = tabIndex == 0;
            }
            if (inspectorTabPage != null)
            {
                inspectorTabPage.Visible = tabIndex == 1;
            }
            if (epromTabPage != null)
            {
                epromTabPage.Visible = tabIndex == 2;
            }
            if (tabIndex == 1 && splitContainer != null)
            {
                splitContainer.PerformLayout();
                try
                {
                    splitContainer.SplitterDistance = 350;
                }
                catch
                {
                    // The splitter may not have its final size until it is shown.
                }
            }
            ApplyTabStripTheme();
        }

        private void SelectInspectorTab()
        {
            SelectMainTab(1);
        }

        private void ApplyTabStripTheme()
        {
            if (tabsRoot != null)
            {
                tabsRoot.BackColor = palette.AppBackground;
            }
            if (tabStrip != null)
            {
                tabStrip.BackColor = palette.AppBackground;
                tabStrip.Invalidate();
            }
            if (tabContentHost != null)
            {
                tabContentHost.BackColor = palette.AppBackground;
            }
            if (inspectorTabPage != null)
            {
                inspectorTabPage.BackColor = palette.AppBackground;
            }
            if (libraryTabPage != null)
            {
                libraryTabPage.BackColor = palette.AppBackground;
            }
            if (epromTabPage != null)
            {
                epromTabPage.BackColor = palette.AppBackground;
            }
            ApplyTabButtonTheme(inspectorTabButton, selectedTabIndex == 1);
            ApplyTabButtonTheme(libraryTabButton, selectedTabIndex == 0);
            ApplyTabButtonTheme(epromTabButton, selectedTabIndex == 2);
        }

        private void ApplyTabButtonTheme(ThemedTabButton button, bool selected)
        {
            if (button == null)
            {
                return;
            }
            button.SelectedTab = selected;
            button.NormalBackColor = selected ? palette.CardBackground : palette.AppBackground;
            button.HoverBackColor = selected ? palette.CardBackground : palette.FieldBackground;
            button.TextColor = selected ? palette.AccentText : palette.TextMuted;
            button.BorderColor = palette.CardBorder;
            button.AccentColor = palette.AccentText;
            button.Invalidate();
        }

        private void BuildViewMenu()
        {
            viewToolStripMenuItem = new ToolStripMenuItem();
            viewToolStripMenuItem.Name = "viewToolStripMenuItem";
            viewToolStripMenuItem.Text = "&View";

            darkModeToolStripMenuItem = new ToolStripMenuItem();
            darkModeToolStripMenuItem.Name = "darkModeToolStripMenuItem";
            darkModeToolStripMenuItem.Text = "&Dark Mode";
            darkModeToolStripMenuItem.CheckOnClick = true;
            darkModeToolStripMenuItem.ShortcutKeys = Keys.Control | Keys.Shift | Keys.D;
            darkModeToolStripMenuItem.Click += delegate(object sender, EventArgs e)
            {
                SetDarkMode(darkModeToolStripMenuItem.Checked, true);
            };
            viewToolStripMenuItem.DropDownItems.Add(darkModeToolStripMenuItem);

            int insertIndex = menuStrip1.Items.IndexOf(helpToolStripMenuItem);
            if (insertIndex < 0)
            {
                insertIndex = menuStrip1.Items.Count;
            }
            menuStrip1.Items.Insert(insertIndex, viewToolStripMenuItem);
        }

        private void BuildLeftSidebar()
        {
            Panel left = splitContainer.Panel1;
            left.Padding = new Padding(0);

            Label fileTitle;
            Panel fileBody;
            Panel fileCard = CreateCard("FILE", 122, out fileTitle, out fileBody);
            fileCard.Location = new Point(10, 8);
            fileCard.Size = new Size(316, 122);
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
            Panel headerCard = CreateCard("ROM HEADER", 130, out headerTitle, out headerBody);
            headerCard.Location = new Point(10, 138);
            headerCard.Size = new Size(316, 130);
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
            cleanRomLabel.BackColor = palette.CardBackground;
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
        }

        private void BuildEpromTab(Panel page)
        {
            Label prepTitle;
            Panel prepBody;
            Panel prepCard = CreateCard("PREP FOR EPROM BURNING", 280, out prepTitle, out prepBody);
            prepCard.Location = new Point(10, 10);
            prepCard.Size = new Size(380, 280);
            prepCard.Anchor = AnchorStyles.Top | AnchorStyles.Left;

            StyleCheckBox(remove16byteHeaderCheckBox);
            remove16byteHeaderCheckBox.Location = new Point(14, 6);
            remove16byteHeaderCheckBox.AutoSize = false;
            remove16byteHeaderCheckBox.Size = new Size(330, 20);
            remove16byteHeaderCheckBox.Text = "Remove 16 Byte Nes Header";
            prepBody.Controls.Add(remove16byteHeaderCheckBox);

            StyleCheckBox(outputCHRPRGCheckBox);
            outputCHRPRGCheckBox.Location = new Point(32, 30);
            outputCHRPRGCheckBox.AutoSize = false;
            outputCHRPRGCheckBox.Size = new Size(304, 20);
            outputCHRPRGCheckBox.Text = "Output CHR / PRG";
            prepBody.Controls.Add(outputCHRPRGCheckBox);

            StyleRadio(autoSplitChrPrgRadioButton);
            autoSplitChrPrgRadioButton.Location = new Point(46, 56);
            autoSplitChrPrgRadioButton.AutoSize = false;
            autoSplitChrPrgRadioButton.Size = new Size(296, 20);
            autoSplitChrPrgRadioButton.Text = "Auto Split CHR / PRG";
            prepBody.Controls.Add(autoSplitChrPrgRadioButton);

            StyleRadio(manualSplitPrgChrRadioButton);
            manualSplitPrgChrRadioButton.Location = new Point(46, 82);
            manualSplitPrgChrRadioButton.AutoSize = false;
            manualSplitPrgChrRadioButton.Size = new Size(296, 20);
            manualSplitPrgChrRadioButton.Text = "Manual Split CHR / PRG";
            prepBody.Controls.Add(manualSplitPrgChrRadioButton);

            StyleRadio(eightKBSplitPrgChrRadioButton);
            eightKBSplitPrgChrRadioButton.Location = new Point(46, 108);
            eightKBSplitPrgChrRadioButton.AutoSize = false;
            eightKBSplitPrgChrRadioButton.Size = new Size(296, 20);
            eightKBSplitPrgChrRadioButton.Text = "8KB Chunks (Vs. Hardware)";
            prepBody.Controls.Add(eightKBSplitPrgChrRadioButton);

            StyleSmallLabel(prgSizeSplitLabel);
            prgSizeSplitLabel.Text = "PRG ROM:";
            prgSizeSplitLabel.Location = new Point(14, 143);
            prgSizeSplitLabel.Size = new Size(88, 20);
            prepBody.Controls.Add(prgSizeSplitLabel);

            StyleSplitTextBox(prgSizeSplitTextBox);
            prgSizeSplitTextBox.Location = new Point(266, 140);
            prgSizeSplitTextBox.Size = new Size(96, 22);
            prepBody.Controls.Add(prgSizeSplitTextBox);

            StyleSmallLabel(chrSizeSplitLabel);
            chrSizeSplitLabel.Text = "CHR ROM:";
            chrSizeSplitLabel.Location = new Point(14, 169);
            chrSizeSplitLabel.Size = new Size(88, 20);
            prepBody.Controls.Add(chrSizeSplitLabel);

            StyleSplitTextBox(chrSizeSplitTextBox);
            chrSizeSplitTextBox.Location = new Point(266, 166);
            chrSizeSplitTextBox.Size = new Size(96, 22);
            prepBody.Controls.Add(chrSizeSplitTextBox);

            StyleButton(prepRomButton, true);
            prepRomButton.EnabledChanged += delegate(object sender, EventArgs e)
            {
                ApplyPrimaryButtonState(prepRomButton);
            };
            prepRomButton.Text = "Prep ROM";
            prepRomButton.Location = new Point(14, 212);
            prepRomButton.Size = new Size(348, 36);
            ApplyPrimaryButtonState(prepRomButton);
            prepBody.Controls.Add(prepRomButton);
            page.Controls.Add(prepCard);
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
            rightLayout.BackColor = palette.AppBackground;
            rightLayout.Margin = new Padding(0);
            rightLayout.Padding = new Padding(0);
            rightLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 190F));
            rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 190F));
            rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 168F));
            rightLayout.Padding = new Padding(0, 6, 0, 0);
            rightLayout.Height = 554;
            right.Controls.Add(rightLayout);

            Label romInfoTitle;
            Panel romInfoBody;
            Panel romInfoCard = CreateCard("ROM INFORMATION", 184, out romInfoTitle, out romInfoBody);
            romInfoCard.Dock = DockStyle.Fill;
            romInfoCard.Margin = new Padding(10, 0, 10, 6);
            romInfoBody.Padding = new Padding(12, 5, 12, 5);

            TableLayoutPanel romInfoGrid = CreateInfoGrid(6);
            AddInfoPair(romInfoGrid, 0, 0, mapperLabel, mapperTextBox, 3, false);
            AddInfoPair(romInfoGrid, 1, 0, mirroringLabel, mirroringTextBox, 3, true);
            AddInfoPair(romInfoGrid, 2, 0, prgSizeLabel, prgSizeTextBox, 1, false);
            AddInfoPair(romInfoGrid, 2, 2, chrSizeLabel, chrSizeTextBox, 1, false);
            AddInfoPair(romInfoGrid, 3, 0, trainerLabel, trainerTextBox, 1, true);
            AddInfoPair(romInfoGrid, 3, 2, batteryLabel, batteryTextBox, 1, true);
            AddInfoPair(romInfoGrid, 4, 0, labelFourScreenMode, textBoxFourScreenMode, 1, false);
            AddInfoPair(romInfoGrid, 4, 2, labelVsUnisystem, textBoxVSUnisystem, 1, false);
            AddInfoPair(romInfoGrid, 5, 0, labelPlayChoice10, textBoxPlayChoice10, 1, true);
            AddInfoPair(romInfoGrid, 5, 2, tvSystemLabel, tvSystemTextBox, 1, true);
            romInfoBody.Controls.Add(romInfoGrid);
            rightLayout.Controls.Add(romInfoCard, 0, 0);

            Label detailsTitle;
            Panel detailsBody;
            Panel detailsCard = CreateCard("NES 2.0 / NSH HEADER DETAILS", 184, out detailsTitle, out detailsBody);
            detailsCard.Dock = DockStyle.Fill;
            detailsCard.Margin = new Padding(10, 0, 10, 6);
            detailsBody.Padding = new Padding(12, 5, 12, 5);
            detailsSectionTitle = detailsTitle;

            TableLayoutPanel detailsGrid = CreateInfoGrid(6);
            AddInfoPair(detailsGrid, 0, 0, subMapperLabel, submapperTextBox, 1, false);
            AddInfoPair(detailsGrid, 0, 2, planeLabel, planeTextBox, 1, false);

            infoValueLabel = new Label();
            infoValueLabel.Text = "Details:";
            AddInfoPair(detailsGrid, 1, 0, infoValueLabel, submapperInfoTextBox, 3, true);

            AddInfoPair(detailsGrid, 2, 0, prgExtendedLabel, prgExtendedTextBox, 1, false);
            AddInfoPair(detailsGrid, 2, 2, chrExtendedLabel, chrExtendedTextBox, 1, false);
            AddInfoPair(detailsGrid, 3, 0, prgRAMLabel, prgRAMTextBox, 1, true);
            AddInfoPair(detailsGrid, 3, 2, batteryBackedPRGRAMLabel, batteryBackedPRGRAMTextBox, 1, true);
            AddInfoPair(detailsGrid, 4, 0, chrRAMLabel, chrRAMTextBox, 1, false);
            AddInfoPair(detailsGrid, 4, 2, batteryBackedCHRRAMLabel, batteryBackedCHRRAMTextBox, 1, false);
            AddInfoPair(detailsGrid, 5, 0, vsPPULabel, vsPPUTextBox, 1, true);
            AddInfoPair(detailsGrid, 5, 2, vsModeLabel, vsModeTextBox, 1, true);
            detailsBody.Controls.Add(detailsGrid);
            rightLayout.Controls.Add(detailsCard, 0, 1);

            Label summaryTitle;
            Panel summaryBody;
            Panel summaryCard = CreateCard("EXAMPLE ROMS / SUMMARY", 162, out summaryTitle, out summaryBody);
            summaryCard.Dock = DockStyle.Fill;
            summaryCard.Margin = new Padding(10, 0, 10, 6);
            summaryBody.Padding = new Padding(12, 5, 12, 5);
            summarySectionTitle = summaryTitle;

            summaryHost = new Panel();
            summaryHost.Dock = DockStyle.Fill;
            summaryHost.BackColor = palette.FieldBackground;
            summaryHost.Padding = new Padding(1);
            summaryHost.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (Pen pen = new Pen(palette.CardBorder))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, summaryHost.Width - 1, summaryHost.Height - 1);
                }
            };
            StyleValueTextBox(exampleRomsTextBox);
            exampleRomsTextBox.Multiline = true;
            exampleRomsTextBox.ScrollBars = ScrollBars.Vertical;
            exampleRomsTextBox.Dock = DockStyle.Fill;
            exampleRomsTextBox.Margin = new Padding(0);
            exampleRomsTextBox.BackColor = palette.FieldBackground;
            exampleRomsTextBox.Font = new Font("Segoe UI", 10.5F, FontStyle.Regular);
            exampleRomsTextBox.Text = "Load an iNES, NES 2.0 or NSH ROM to inspect its header.";
            summaryHost.Controls.Add(exampleRomsTextBox);
            summaryBody.Controls.Add(summaryHost);
            rightLayout.Controls.Add(summaryCard, 0, 2);
        }

        private Panel CreateCard(string title, int height, out Label titleLabel, out Panel body)
        {
            Panel card = new Panel();
            card.BackColor = palette.CardBackground;
            card.Padding = new Padding(1);
            themedCards.Add(card);
            card.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (Pen pen = new Pen(palette.CardBorder))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
                }
            };

            TableLayoutPanel shell = new TableLayoutPanel();
            shell.Dock = DockStyle.Fill;
            shell.ColumnCount = 1;
            shell.RowCount = 2;
            shell.BackColor = palette.CardBackground;
            shell.Margin = new Padding(0);
            shell.Padding = new Padding(0);
            shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
            shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            cardShells.Add(shell);

            titleLabel = new Label();
            titleLabel.AutoSize = false;
            titleLabel.Dock = DockStyle.Fill;
            titleLabel.BackColor = palette.CardHeaderBackground;
            titleLabel.ForeColor = palette.AccentText;
            titleLabel.Font = new Font("Segoe UI", 8.75F, FontStyle.Bold);
            titleLabel.TextAlign = ContentAlignment.MiddleLeft;
            titleLabel.Padding = new Padding(12, 0, 0, 0);
            titleLabel.Margin = new Padding(0);
            titleLabel.Text = title;
            sectionTitleLabels.Add(titleLabel);

            body = new Panel();
            body.Dock = DockStyle.Fill;
            body.BackColor = palette.CardBackground;
            body.Margin = new Padding(0);
            cardBodies.Add(body);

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
            grid.BackColor = palette.CardBackground;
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
            infoGrids.Add(grid);
            return grid;
        }

        private void AddInfoPair(TableLayoutPanel grid, int row, int labelColumn, Label label, TextBox value, int valueSpan, bool alternate)
        {
            Color rowBack = alternate ? palette.FieldBackground : palette.CardBackground;
            StyleSmallLabel(label);
            label.Dock = DockStyle.Fill;
            label.BackColor = rowBack;
            label.ForeColor = palette.TextMuted;
            label.Margin = new Padding(6, 0, 4, 0);
            styleValueColumn(value, rowBack);
            infoGridControls.Add(new KeyValuePair<Control, bool>(label, alternate));
            infoGridControls.Add(new KeyValuePair<Control, bool>(value, alternate));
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
            value.ForeColor = palette.TextPrimary;
            value.Font = new Font("Segoe UI", 9.25F, FontStyle.Regular);
            value.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            value.Margin = new Padding(4, 2, 6, 2);
        }

        private void StyleValueTextBox(TextBox box)
        {
            box.BorderStyle = BorderStyle.None;
            box.ReadOnly = true;
            box.TabStop = false;
            box.BackColor = palette.FieldBackground;
            box.ForeColor = palette.TextPrimary;
            box.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);
            box.Margin = new Padding(0);
        }

        private void StyleFieldTextBox(TextBox box)
        {
            box.BorderStyle = BorderStyle.FixedSingle;
            box.ReadOnly = true;
            box.TabStop = false;
            box.BackColor = palette.FieldBackground;
            box.ForeColor = palette.TextPrimary;
            box.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            fieldTextBoxes.Add(box);
        }

        private void StyleHexTextBox(TextBox box)
        {
            box.BorderStyle = BorderStyle.FixedSingle;
            box.ReadOnly = true;
            box.TabStop = false;
            box.BackColor = palette.FieldBackground;
            box.ForeColor = palette.TextPrimary;
            box.Font = new Font("Consolas", 8F, FontStyle.Regular);
            hexTextBoxes.Add(box);
        }

        private void StyleSplitTextBox(TextBox box)
        {
            box.BorderStyle = BorderStyle.FixedSingle;
            box.BackColor = palette.InputBackground;
            box.ForeColor = palette.TextPrimary;
            box.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            box.TextAlign = HorizontalAlignment.Right;
            splitTextBoxes.Add(box);
        }

        private void StyleSmallLabel(Label label)
        {
            label.AutoSize = false;
            label.BackColor = palette.CardBackground;
            label.ForeColor = palette.TextMuted;
            label.Font = new Font("Segoe UI", 8.25F, FontStyle.Bold);
            label.TextAlign = ContentAlignment.MiddleLeft;
            label.Margin = new Padding(0);
            smallLabels.Add(label);
        }

        private void StyleCheckBox(CheckBox box)
        {
            box.BackColor = palette.CardBackground;
            box.ForeColor = palette.TextPrimary;
            box.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            ApplyChoiceTheme(box);
            choiceControls.Add(box);
        }

        private void StyleRadio(RadioButton button)
        {
            button.BackColor = palette.CardBackground;
            button.ForeColor = palette.TextPrimary;
            button.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            ApplyChoiceTheme(button);
            choiceControls.Add(button);
        }

        private void ApplyChoiceTheme(Control control)
        {
            ThemedCheckBox checkBox = control as ThemedCheckBox;
            if (checkBox != null)
            {
                checkBox.DisabledTextColor = palette.ChoiceDisabledForeground;
                checkBox.AccentColor = palette.AccentText;
                checkBox.GlyphBackgroundColor = palette.InputBackground;
                checkBox.GlyphBorderColor = palette.TextMuted;
                checkBox.Invalidate();
            }
            ThemedRadioButton radioButton = control as ThemedRadioButton;
            if (radioButton != null)
            {
                radioButton.DisabledTextColor = palette.ChoiceDisabledForeground;
                radioButton.AccentColor = palette.AccentText;
                radioButton.GlyphBackgroundColor = palette.InputBackground;
                radioButton.GlyphBorderColor = palette.TextMuted;
                radioButton.Invalidate();
            }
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
                ApplyPrimaryButtonState(button);
            }
            else
            {
                ApplySecondaryButtonState(button);
            }
        }

        private void ApplySecondaryButtonState(Button button)
        {
            ThemedButton themed = button as ThemedButton;
            if (themed != null)
            {
                themed.NormalBackColor = palette.SecondaryButtonBackground;
                themed.HoverBackColor = palette.SecondaryButtonHover;
                themed.PressedBackColor = palette.SecondaryButtonHover;
                themed.BorderColor = palette.CardBorder;
                themed.TextColor = palette.TextPrimary;
                themed.DisabledBackColor = palette.SecondaryButtonDisabledBackground;
                themed.DisabledTextColor = palette.SecondaryButtonDisabledForeground;
                themed.DisabledBorderColor = palette.SecondaryButtonDisabledBorder;
                themed.Invalidate();
                return;
            }
            if (button.Enabled)
            {
                button.BackColor = palette.SecondaryButtonBackground;
                button.ForeColor = palette.TextPrimary;
                button.FlatAppearance.BorderColor = palette.CardBorder;
                button.FlatAppearance.MouseOverBackColor = palette.SecondaryButtonHover;
            }
            else
            {
                button.BackColor = palette.SecondaryButtonDisabledBackground;
                button.ForeColor = palette.SecondaryButtonDisabledForeground;
                button.FlatAppearance.BorderColor = palette.SecondaryButtonDisabledBorder;
                button.FlatAppearance.MouseOverBackColor = palette.SecondaryButtonDisabledBackground;
            }
        }

        private void ApplyPrimaryButtonState(Button button)
        {
            ThemedButton themed = button as ThemedButton;
            if (themed != null)
            {
                themed.NormalBackColor = palette.PrimaryButtonBackground;
                themed.HoverBackColor = palette.PrimaryButtonHover;
                themed.PressedBackColor = palette.PrimaryButtonHover;
                themed.BorderColor = palette.PrimaryButtonBackground;
                themed.TextColor = Color.White;
                themed.DisabledBackColor = palette.PrimaryDisabledBackground;
                themed.DisabledTextColor = palette.PrimaryDisabledForeground;
                themed.DisabledBorderColor = palette.PrimaryDisabledBorder;
                themed.Invalidate();
                return;
            }
            if (button.Enabled)
            {
                button.BackColor = palette.PrimaryButtonBackground;
                button.ForeColor = Color.White;
                button.FlatAppearance.BorderColor = palette.PrimaryButtonBackground;
                button.FlatAppearance.MouseOverBackColor = palette.PrimaryButtonHover;
            }
            else
            {
                button.BackColor = palette.PrimaryDisabledBackground;
                button.ForeColor = palette.PrimaryDisabledForeground;
                button.FlatAppearance.BorderColor = palette.PrimaryDisabledBorder;
                button.FlatAppearance.MouseOverBackColor = palette.PrimaryDisabledBackground;
            }
        }

        private void ApplyTheme()
        {
            if (palette == null)
            {
                return;
            }
            this.BackColor = palette.AppBackground;
            this.ForeColor = palette.TextPrimary;
            if (rootLayout != null)
            {
                rootLayout.BackColor = palette.AppBackground;
            }
            if (splitContainer != null)
            {
                splitContainer.BackColor = palette.AppBackground;
                splitContainer.Panel1.BackColor = palette.AppBackground;
                splitContainer.Panel2.BackColor = palette.AppBackground;
            }
            if (rightLayout != null)
            {
                rightLayout.BackColor = palette.AppBackground;
            }
            if (headerPanel != null)
            {
                headerPanel.BackColor = palette.HeaderBackground;
                headerPanel.Invalidate();
            }
            if (appTitleLabel != null)
            {
                appTitleLabel.BackColor = palette.HeaderBackground;
                appTitleLabel.ForeColor = palette.HeaderTitle;
            }
            ApplyTabStripTheme();

            ApplyMenuTheme();

            ApplyPrimaryButtonState(loadROMButton);
            ApplyPrimaryButtonState(prepRomButton);
            ApplySecondaryButtonState(analyzeRomButton);
            ApplySecondaryButtonState(cleanRomButton);

            for (int index = 0; index < themedCards.Count; index++)
            {
                themedCards[index].BackColor = palette.CardBackground;
                themedCards[index].Invalidate();
            }
            for (int index = 0; index < cardShells.Count; index++)
            {
                cardShells[index].BackColor = palette.CardBackground;
            }
            for (int index = 0; index < sectionTitleLabels.Count; index++)
            {
                sectionTitleLabels[index].BackColor = palette.CardHeaderBackground;
                sectionTitleLabels[index].ForeColor = palette.AccentText;
            }
            for (int index = 0; index < cardBodies.Count; index++)
            {
                cardBodies[index].BackColor = palette.CardBackground;
            }
            for (int index = 0; index < infoGrids.Count; index++)
            {
                infoGrids[index].BackColor = palette.CardBackground;
            }
            for (int index = 0; index < smallLabels.Count; index++)
            {
                smallLabels[index].BackColor = palette.CardBackground;
                smallLabels[index].ForeColor = palette.TextMuted;
            }
            for (int index = 0; index < infoGridControls.Count; index++)
            {
                Control control = infoGridControls[index].Key;
                bool alternate = infoGridControls[index].Value;
                control.BackColor = alternate ? palette.FieldBackground : palette.CardBackground;
                if (control is Label)
                {
                    control.ForeColor = palette.TextMuted;
                }
                else if (control is TextBox)
                {
                    control.ForeColor = palette.TextPrimary;
                }
            }
            for (int index = 0; index < fieldTextBoxes.Count; index++)
            {
                fieldTextBoxes[index].BackColor = palette.FieldBackground;
                fieldTextBoxes[index].ForeColor = palette.TextPrimary;
            }
            for (int index = 0; index < hexTextBoxes.Count; index++)
            {
                hexTextBoxes[index].BackColor = palette.FieldBackground;
                hexTextBoxes[index].ForeColor = palette.TextPrimary;
            }
            for (int index = 0; index < splitTextBoxes.Count; index++)
            {
                splitTextBoxes[index].BackColor = palette.InputBackground;
                splitTextBoxes[index].ForeColor = palette.TextPrimary;
            }
            for (int index = 0; index < choiceControls.Count; index++)
            {
                choiceControls[index].BackColor = palette.CardBackground;
                choiceControls[index].ForeColor = palette.TextPrimary;
                ApplyChoiceTheme(choiceControls[index]);
            }
            if (exampleRomsTextBox != null)
            {
                exampleRomsTextBox.BackColor = palette.FieldBackground;
                exampleRomsTextBox.ForeColor = palette.TextPrimary;
            }
            if (summaryHost != null)
            {
                summaryHost.BackColor = palette.FieldBackground;
                summaryHost.Invalidate();
            }
            if (statusPanel != null)
            {
                statusPanel.BackColor = palette.StatusBackground;
                statusPanel.Invalidate();
            }
            if (statusLabel != null)
            {
                statusLabel.BackColor = palette.StatusBackground;
            }
            ApplyLibraryTheme();
            ApplyStatusTone();
            this.Invalidate(true);
        }

        private void ApplyMenuTheme()
        {
            if (menuStrip1 == null)
            {
                return;
            }
            menuStrip1.BackColor = palette.MenuBackground;
            menuStrip1.ForeColor = palette.MenuForeground;
            menuStrip1.Renderer = new ThemedMenuRenderer(new ThemeColorTable(palette), palette);
            ApplyMenuItems(menuStrip1.Items);
        }

        private void ApplyMenuItems(ToolStripItemCollection items)
        {
            for (int index = 0; index < items.Count; index++)
            {
                ToolStripItem item = items[index];
                item.BackColor = palette.MenuBackground;
                item.ForeColor = palette.MenuForeground;
                ToolStripMenuItem menuItem = item as ToolStripMenuItem;
                if (menuItem != null && menuItem.HasDropDownItems)
                {
                    menuItem.DropDown.BackColor = palette.MenuBackground;
                    menuItem.DropDown.ForeColor = palette.MenuForeground;
                    ApplyMenuItems(menuItem.DropDownItems);
                }
            }
        }

        private void LoadThemePreference()
        {
            bool savedDarkMode = false;
            try
            {
                savedDarkMode = Properties.Settings.Default.DarkMode;
            }
            catch
            {
                savedDarkMode = false;
            }
            SetDarkMode(savedDarkMode, false);
        }

        private void SaveThemePreference(bool enabled)
        {
            try
            {
                Properties.Settings.Default.DarkMode = enabled;
                Properties.Settings.Default.Save();
            }
            catch
            {
                // Theme still works for this session if the user settings file cannot be written.
            }
        }

        public void SetDarkMode(bool enabled, bool savePreference)
        {
            darkMode = enabled;
            palette = enabled ? DarkPalette : LightPalette;
            if (darkModeToolStripMenuItem != null)
            {
                darkModeToolStripMenuItem.Checked = enabled;
            }
            ApplyTheme();
            if (savePreference)
            {
                SaveThemePreference(enabled);
            }
        }

        public bool IsDarkMode
        {
            get { return darkMode; }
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

        private void SetStatus(string text, StatusTone tone)
        {
            currentStatusTone = tone;
            if (statusLabel == null)
            {
                return;
            }
            statusLabel.Text = text;
            ApplyStatusTone();
        }

        private void ApplyStatusTone()
        {
            if (statusLabel == null)
            {
                return;
            }
            switch (currentStatusTone)
            {
                case StatusTone.Success:
                    statusLabel.ForeColor = palette.StatusSuccess;
                    break;
                case StatusTone.Warning:
                    statusLabel.ForeColor = palette.StatusWarning;
                    break;
                case StatusTone.Error:
                    statusLabel.ForeColor = palette.StatusError;
                    break;
                default:
                    statusLabel.ForeColor = palette.StatusInfo;
                    break;
            }
        }
    }
}
