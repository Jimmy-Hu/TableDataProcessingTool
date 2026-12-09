using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using TableDataProcessingTool.CSharpFiles;
using TableDataProcessingTool.CSharpFiles.SettingsItems;
using TableDataProcessingTool.WinForms.SelectedCellsInfo;

namespace TableDataProcessingTool
{
    public partial class Main: Form
    {
        private readonly List<CSharpFiles.SheetFileStructure> PreloadData = new List<SheetFileStructure>();
        private const int PreloadDataMaximunCount = 100;
        private TableDataProcessingTool.CSharpFiles.BlockStructure MainBlockStructure;
        private string ActiveSheetName = string.Empty;
        private ToolStripMenuItem titleItem_Theme_DarkMode;
        private bool isSyncingTheme = false;

        public Main()
        {
            InitializeComponent();
            var titleItem_File = new System.Windows.Forms.ToolStripMenuItem()
            {
                Name = "File",
                Text = "File",
            };
            menuStrip1.Items.Add(titleItem_File);
            var titleItem_File_Open = new System.Windows.Forms.ToolStripMenuItem()
            {
                Name = "Open",
                Text = "Open"
            };
            titleItem_File.DropDownItems.Add(titleItem_File_Open);
            titleItem_File_Open.Click += new EventHandler(delegate (Object o, EventArgs arg)        //  Open option
            {
                const bool EnableReadingXLSFile = false;
                const bool EnableReadingXLSXFile = false;

                foreach (string fileName in SelectMultipleSheetsFile())
                {
                    string ext = System.IO.Path.GetExtension(fileName);
                    if (
                        (
                            ext.Equals(".xls", StringComparison.OrdinalIgnoreCase) ||     //    Accept .xls file format
                            ext.Equals(".xlsx", StringComparison.OrdinalIgnoreCase) ||    //    Accept .xlsx file format
                            ext.Equals(".sheets", StringComparison.OrdinalIgnoreCase)     //    Accept .sheets file format
                        ).Equals(false) ||
                        fileName.Contains("~$") ||
                        PreloadData.Count >= PreloadDataMaximunCount
                        )
                    {
                        continue;
                    }

                    if (EnableReadingXLSFile.Equals(false) && ext.Equals(".xls", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    if (EnableReadingXLSXFile.Equals(false) && ext.Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }


                    //    Preload data
                    try
                    {
                        var loadedSheetFile = System.Threading.Tasks.Task.Run(() =>
                            new CSharpFiles.SheetFileStructure(fileName)).GetAwaiter().GetResult();
                        PreloadData.Add(loadedSheetFile);

                        //    Add items to listBox
                        listBox_FileList.Items.Add(fileName);
                    }
                    catch (Exception)
                    {

                    }
                }
            });

            var titleItem_Window = new System.Windows.Forms.ToolStripMenuItem()
            {
                Name = "Window",
                Text = "Window",
            };
            menuStrip1.Items.Add(titleItem_Window);

            var titleItem_Window_FileConverter = new System.Windows.Forms.ToolStripMenuItem()
            {
                Name = "FileConverter",
                Text = "File Converter"
            };
            titleItem_Window.DropDownItems.Add(titleItem_Window_FileConverter);
            titleItem_Window_FileConverter.Click += new EventHandler(delegate (Object o, EventArgs arg)
            {
                FileConverter fileConverterObject = new FileConverter();
                fileConverterObject.Show();
            });
            /// title list "Settings"
            var titleItem_Settings = new System.Windows.Forms.ToolStripMenuItem()
            {
                Name = "Settings",
                Text = "Settings",
            };
            menuStrip1.Items.Add(titleItem_Settings);
            titleItem_Settings.Click += new EventHandler(delegate (Object o, EventArgs arg)
            {
                WinForms.Settings.SettingWindow settings = new WinForms.Settings.SettingWindow(this);
                settings.Show();
            });

            var titleItem_Theme = new System.Windows.Forms.ToolStripMenuItem()
            {
                Name = "Theme",
                Text = "Theme",
            };
            menuStrip1.Items.Add(titleItem_Theme);
            titleItem_Theme_DarkMode = new System.Windows.Forms.ToolStripMenuItem()
            {
                Name = "DarkMode",
                Text = "Dark Mode",
                CheckOnClick = true,
                Checked = ThemeManager.IsDarkMode
            };
            titleItem_Theme_DarkMode.Click += new EventHandler(delegate (Object o, EventArgs arg)
            {
                if (!isSyncingTheme && titleItem_Theme_DarkMode != null)
                {
                    ThemeManager.SetDarkMode(titleItem_Theme_DarkMode.Checked);
                }
            });
            titleItem_Theme.DropDownItems.Add(titleItem_Theme_DarkMode);

            button_SelectedCellsInfo.Enabled = false;
            // Automatic arrange element size on window
            window_width = this.Width;
            window_height = this.Height;
            setTag(this);

            ThemeManager.RegisterForm(this, SyncThemeControls);
        }

        private void SyncThemeControls(bool isDark)
        {
            isSyncingTheme = true;
            try
            {
                checkBox_DarkMode.Checked = isDark;
                if (titleItem_Theme_DarkMode != null)
                {
                    titleItem_Theme_DarkMode.Checked = isDark;
                }
            }
            finally
            {
                isSyncingTheme = false;
            }
        }

        private void checkBox_DarkMode_CheckedChanged(object sender, EventArgs e)
        {
            if (!isSyncingTheme)
            {
                ThemeManager.SetDarkMode(checkBox_DarkMode.Checked);
            }
        }

        public void ApplySettings()
        {
            SettingsItems.HasCustomBackColor = true;
            ThemeManager.ApplyTheme(this);
            if (SettingsItems.backgroundImage != null)
            {
                this.BackgroundImage = SettingsItems.backgroundImage;
            }
            if (SettingsItems.font != null)                 //  Apply font
            {
                this.Font = SettingsItems.font;
                this.groupBox1.Font = this.Font;
            }
        }

        private string[] SelectMultipleSheetsFile()
        {
            using (OpenFileDialog openFileDialog1 = new OpenFileDialog())
            {
                openFileDialog1.Title = "Browse Input File";
                openFileDialog1.Filter = "sheets files (*.sheets)|*.sheets";
                openFileDialog1.Multiselect = true;
                return openFileDialog1.ShowDialog() == DialogResult.OK ? openFileDialog1.FileNames : Array.Empty<string>();
            }
        }

        #region -- Automatic arrange element size on window --
        private readonly float window_width;
        private readonly float window_height;

        private void setTag(System.Windows.Forms.Control cons)
        {
            foreach (System.Windows.Forms.Control con in cons.Controls)
            {
                con.Tag = con.Width + ";" + con.Height + ";" + con.Left + ";" + con.Top + ";" + con.Font.Size;
                if (con.Controls.Count > 0) setTag(con);
            }
        }

        private void setControls(float new_window_width_ratio, float new_window_height_ratio, System.Windows.Forms.Control cons)
        {
            foreach (System.Windows.Forms.Control con in cons.Controls)
            {
                if (con.Tag is string tagString)
                {
                    string[] mytag = tagString.Split(new char[] { ';' });
                    con.Width = Convert.ToInt32(System.Convert.ToSingle(mytag[0]) * new_window_width_ratio);  // width
                    con.Height = Convert.ToInt32(System.Convert.ToSingle(mytag[1]) * new_window_height_ratio);  // height
                    con.Left = Convert.ToInt32(System.Convert.ToSingle(mytag[2]) * new_window_width_ratio);  // left
                    con.Top = Convert.ToInt32(System.Convert.ToSingle(mytag[3]) * new_window_height_ratio);  // top
                    Single new_font_size = Math.Max(1.0f, System.Convert.ToSingle(mytag[4]) * new_window_height_ratio);  // font size
                    con.Font = new Font(con.Font.Name, new_font_size, con.Font.Style, con.Font.Unit);
                    if (con.Controls.Count > 0) setControls(new_window_width_ratio, new_window_height_ratio, con);
                }
            }
        }

        //  Form_Resize method implementation 
        private void Form_Resize(object sender, EventArgs e)
        {
            if (this.WindowState == FormWindowState.Minimized || window_width <= 0 || window_height <= 0 || this.Width <= 0 || this.Height <= 0)
            {
                return;
            }
            setControls((this.Width) / window_width, (this.Height) / window_height, this);
        }

        #endregion

        private void listBox_FileList_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (listBox_FileList.SelectedIndex < 0 ||
                listBox_FileList.SelectedIndex >= this.PreloadData.Count ||
                String.IsNullOrEmpty(listBox_FileList.GetItemText(listBox_FileList.SelectedItem)))
            {
                return;
            }
            this.SheetSelectorComboBox.Items.Clear();
            foreach (var EachSheet in this.PreloadData[listBox_FileList.SelectedIndex].GetSheetStructures())
            {
                this.SheetSelectorComboBox.Items.Add(EachSheet.GetSheetName());
            }
            this.ActiveSheetName = listBox_FileList.GetItemText(listBox_FileList.SelectedItem) ?? string.Empty;
            if (this.SheetSelectorComboBox.Items.Count > 0)
            {
                this.SheetSelectorComboBox.SelectedIndex = 0;
                button_SelectedCellsInfo.Enabled = true;
            }
            else
            {
                this.MainBlockStructure = null;
                this.dataGridView_Main.Rows.Clear();
                this.dataGridView_Main.Columns.Clear();
                button_SelectedCellsInfo.Enabled = false;
            }
        }

        private void SheetSelectorComboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (listBox_FileList.SelectedIndex < 0 || listBox_FileList.SelectedIndex >= this.PreloadData.Count)
            {
                return;
            }
            var selectedSheet = this.PreloadData[listBox_FileList.SelectedIndex].GetSheetStructureByName(this.SheetSelectorComboBox.Text);
            if (selectedSheet == null)
            {
                return;
            }
            this.MainBlockStructure = selectedSheet.GetBlockStructure();
            this.MainBlockStructure.ShowDataGridView(ref this.dataGridView_Main);
        }

        private void dataGridView_Summary(ref DataGridView dataGridView)
        {
            label_selectedCellCount.Text = dataGridView.SelectedCells.Count.ToString() + " cell selected";
            decimal sum = 0;
            if (MainBlockStructure != null)
            {
                int sizeX = MainBlockStructure.GetBlockSizeX();
                int sizeY = MainBlockStructure.GetBlockSizeY();
                foreach (DataGridViewCell cell in dataGridView.SelectedCells)
                {
                    if (cell.ColumnIndex >= 0 && cell.ColumnIndex < sizeX &&
                        cell.RowIndex >= 0 && cell.RowIndex < sizeY)
                    {
                        decimal? cellDecimal = MainBlockStructure.GetCell(cell.ColumnIndex, cell.RowIndex).GetDecimal();
                        if (cellDecimal.HasValue)
                        {
                            sum += cellDecimal.Value;
                        }
                    }
                }
            }
            label_cellSum.Text = "Sum: " + sum.ToString();
        }

        private void dataGridView_Main_CellMouseDown(object sender, DataGridViewCellMouseEventArgs e)
        {
            dataGridView_Summary(ref dataGridView_Main);
        }

        private void dataGridView_Main_CellEnter(object sender, DataGridViewCellEventArgs e)
        {
            dataGridView_Summary(ref dataGridView_Main);
        }

        private void dataGridView_Main_CellLeave(object sender, DataGridViewCellEventArgs e)
        {
            dataGridView_Summary(ref dataGridView_Main);
        }

        private void button_SelectedCellsInfo_Click(object sender, EventArgs e)
        {
            SelectedCellsInfo selectedCellsInfo = new SelectedCellsInfo(dataGridView_Main.SelectedCells);
            selectedCellsInfo.Show();
        }
    }
}
