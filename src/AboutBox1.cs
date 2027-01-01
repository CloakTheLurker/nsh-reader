using System;
using System.Drawing;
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
            this.aboutLabel.Text =
                "NSH Reader 0.9\r\n" +
                "a fork of NES Mapper Reader/nesmapperprogram\r\n" +
                "https://github.com/CloakTheLurker/nsh-reader\r\n" +
                "Licensed under the MIT License\r\n" +
                "\u00A9 2008-2019 Shawn M. Crawford\r\n" +
                "\u00A9 2026 CloakTheLurker and NSH project contributors";
        }

        public void ApplyTheme(bool darkMode)
        {
            Color background = darkMode ? Color.FromArgb(22, 32, 50) : Color.White;
            Color text = darkMode ? Color.FromArgb(228, 236, 247) : Color.FromArgb(23, 34, 48);
            Color border = darkMode ? Color.FromArgb(44, 61, 86) : Color.FromArgb(207, 219, 234);
            Color button = darkMode ? Color.FromArgb(30, 47, 73) : Color.FromArgb(232, 239, 249);

            this.BackColor = background;
            this.ForeColor = text;
            aboutLabel.BackColor = background;
            aboutLabel.ForeColor = text;
            okButton.FlatStyle = FlatStyle.Flat;
            okButton.UseVisualStyleBackColor = false;
            okButton.BackColor = button;
            okButton.ForeColor = text;
            okButton.FlatAppearance.BorderColor = border;
            okButton.FlatAppearance.MouseOverBackColor = darkMode
                ? Color.FromArgb(40, 62, 95)
                : Color.FromArgb(217, 229, 246);
        }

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

        private void okButton_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}
