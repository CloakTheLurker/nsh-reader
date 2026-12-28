using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace NshReader
{
    partial class AboutBox1 : Form
    {
        public AboutBox1()
        {
            InitializeComponent();
            this.Text = "About NSH Reader";
            this.labelProductName.Visible = false;
            this.labelVersion.Visible = false;
            this.labelCopyright.Visible = false;
            this.labelCompanyName.Visible = false;
            this.tableLayoutPanel.SetCellPosition(
                this.textBoxDescription,
                new TableLayoutPanelCellPosition(0, 0));
            this.tableLayoutPanel.SetRowSpan(this.textBoxDescription, 5);
            this.textBoxDescription.ScrollBars = ScrollBars.None;
            this.textBoxDescription.Text =
                "NSH Reader 0.9\r\n" +
                "a fork of NES Mapper Reader/nesmapperprogram\r\n" +
                "https://github.com/CloakTheLurker/nsh-reader\r\n" +
                "Licensed under the MIT License\r\n" +
                "\u00A9 2008-2019 Shawn M. Crawford";
        }

        #region Assembly Attribute Accessors

        public string AssemblyTitle
        {
            get
            {
                object[] attributes = Assembly.GetExecutingAssembly().GetCustomAttributes(typeof(AssemblyTitleAttribute), false);
                if (attributes.Length > 0)
                {
                    AssemblyTitleAttribute titleAttribute = (AssemblyTitleAttribute)attributes[0];
                    if (titleAttribute.Title != "")
                    {
                        return titleAttribute.Title;
                    }
                }
                return System.IO.Path.GetFileNameWithoutExtension(Assembly.GetExecutingAssembly().CodeBase);
            }
        }

        public string AssemblyVersion
        {
            get
            {
                return Assembly.GetExecutingAssembly().GetName().Version.ToString();
            }
        }

        public string AssemblyDescription
        {
            get
            {
                object[] attributes = Assembly.GetExecutingAssembly().GetCustomAttributes(typeof(AssemblyDescriptionAttribute), false);
                if (attributes.Length == 0)
                {
                    return "";
                }
                return ((AssemblyDescriptionAttribute)attributes[0]).Description;
            }
        }

        public string AssemblyProduct
        {
            get
            {
                object[] attributes = Assembly.GetExecutingAssembly().GetCustomAttributes(typeof(AssemblyProductAttribute), false);
                if (attributes.Length == 0)
                {
                    return "";
                }
                return ((AssemblyProductAttribute)attributes[0]).Product;
            }
        }

        public string AssemblyCopyright
        {
            get
            {
                object[] attributes = Assembly.GetExecutingAssembly().GetCustomAttributes(typeof(AssemblyCopyrightAttribute), false);
                if (attributes.Length == 0)
                {
                    return "";
                }
                return ((AssemblyCopyrightAttribute)attributes[0]).Copyright;
            }
        }

        public string AssemblyCompany
        {
            get
            {
                object[] attributes = Assembly.GetExecutingAssembly().GetCustomAttributes(typeof(AssemblyCompanyAttribute), false);
                if (attributes.Length == 0)
                {
                    return "";
                }
                return ((AssemblyCompanyAttribute)attributes[0]).Company;
            }
        }
        #endregion

        public void ApplyTheme(bool darkMode)
        {
            Color background = darkMode ? Color.FromArgb(22, 32, 50) : Color.White;
            Color text = darkMode ? Color.FromArgb(228, 236, 247) : Color.FromArgb(23, 34, 48);
            Color muted = darkMode ? Color.FromArgb(149, 166, 190) : Color.FromArgb(88, 104, 124);
            Color field = darkMode ? Color.FromArgb(25, 39, 61) : Color.FromArgb(247, 249, 252);
            Color border = darkMode ? Color.FromArgb(44, 61, 86) : Color.FromArgb(207, 219, 234);
            Color button = darkMode ? Color.FromArgb(30, 47, 73) : Color.FromArgb(232, 239, 249);

            this.BackColor = background;
            this.ForeColor = text;
            tableLayoutPanel.BackColor = background;
            Label[] labels = new Label[]
            {
                labelProductName,
                labelVersion,
                labelCopyright,
                labelCompanyName
            };
            for (int index = 0; index < labels.Length; index++)
            {
                labels[index].BackColor = background;
                labels[index].ForeColor = index >= 2 ? muted : text;
            }
            textBoxDescription.BackColor = field;
            textBoxDescription.ForeColor = text;
            okButton.FlatStyle = FlatStyle.Flat;
            okButton.UseVisualStyleBackColor = false;
            okButton.BackColor = button;
            okButton.ForeColor = text;
            okButton.FlatAppearance.BorderColor = border;
            okButton.FlatAppearance.MouseOverBackColor = darkMode
                ? Color.FromArgb(40, 62, 95)
                : Color.FromArgb(217, 229, 246);
        }

        private void okButton_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}
