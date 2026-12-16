using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TableDataProcessingTool
{
    public partial class FileConverter : Form
    {
        private bool SingleSelectionMode = false;
        private BackgroundWorker backgroundWorker = new BackgroundWorker();
        private bool isSyncingTheme = false;

        public FileConverter()
        {
            InitializeComponent();
            backgroundWorker.WorkerReportsProgress = true;
            backgroundWorker.WorkerSupportsCancellation = true;
            backgroundWorker.DoWork += backgroundWorker_DoWork;
            backgroundWorker.ProgressChanged += backgroundWorker_ProgressChanged;
            backgroundWorker.RunWorkerCompleted += backgroundWorker_RunWorkerCompleted;

            CSharpFiles.ThemeManager.RegisterForm(this, isDark =>
            {
                isSyncingTheme = true;
                try
                {
                    DarkModeCheckBox.Checked = isDark;
                }
                finally
                {
                    isSyncingTheme = false;
                }
            });
        }

        private void DarkModeCheckBox_CheckedChanged(object sender, EventArgs e)
        {
            if (!isSyncingTheme)
            {
                CSharpFiles.ThemeManager.SetDarkMode(DarkModeCheckBox.Checked);
            }
        }

        private void BrowseFileButton_Click(object sender, EventArgs e)
        {
            if (SingleSelectionMode == true)
            {
                string selected = SelectXLSXFile();
                if (!string.IsNullOrEmpty(selected))
                {
                    textBox1.Text = selected;
                }
            }
            else
            {
                foreach (var item in SelectMutipleXLSXFile())
                {
                    textBox1.AppendText("\"" + item + "\",");
                }
            }
        }

        private string SelectXLSXFile()
        {
            using (OpenFileDialog openFileDialog1 = new OpenFileDialog())
            {
                openFileDialog1.Title = "Browse Input File";
                openFileDialog1.Filter = "xls files (*.xls)|*.xls|xlsx files (*.xlsx*)|*.xlsx*";
                return openFileDialog1.ShowDialog() == DialogResult.OK ? openFileDialog1.FileName : string.Empty;
            }
        }

        private string[] SelectMutipleXLSXFile()
        {
            using (OpenFileDialog openFileDialog1 = new OpenFileDialog())
            {
                openFileDialog1.Title = "Browse Input File";
                List<string> FilterContents = new List<string> { "csv", "xls", "xlsx", "xlsm" };
                string FilterString = string.Join("|", FilterContents.Select(ext => ext + " files (*." + ext + ")|*." + ext));
                openFileDialog1.Filter = FilterString;
                openFileDialog1.Multiselect = true;
                return openFileDialog1.ShowDialog() == DialogResult.OK ? openFileDialog1.FileNames : Array.Empty<string>();
            }
        }

        private void ConvertButton_Click(object sender, EventArgs e)
        {
            if (backgroundWorker.IsBusy)
            {
                backgroundWorker.CancelAsync();
                ConvertButton.Enabled = false;
                ConvertButton.Text = "Cancelling...";
                return;
            }

            if (String.IsNullOrWhiteSpace(textBox1.Text))                    //    Without selecting file
            {
                MessageBox.Show("Please select file!");
                return;
            }

            List<string> validFiles = textBox1.Text
                .Split(',')
                .Select(item => item.Trim().Trim('"'))
                .Where(item => !string.IsNullOrWhiteSpace(item))
                .ToList();

            if (validFiles.Count == 0)
            {
                MessageBox.Show("Please select file!");
                return;
            }

            var jobs = new List<Tuple<string, string>>();
            if (checkBox1.Checked)
            {
                foreach (var eachFilename in validFiles)
                {
                    string outputFolder = new System.IO.FileInfo(eachFilename).DirectoryName;
                    if (!string.IsNullOrEmpty(outputFolder))
                    {
                        jobs.Add(new Tuple<string, string>(outputFolder, eachFilename));
                    }
                }
            }
            else
            {
                using (FolderBrowserDialog folderBrowserDialog1 = new FolderBrowserDialog())
                {
                    if (folderBrowserDialog1.ShowDialog() == DialogResult.OK &&
                        !String.IsNullOrEmpty(folderBrowserDialog1.SelectedPath))
                    {
                        string outputFolder = folderBrowserDialog1.SelectedPath;
                        foreach (var eachFilename in validFiles)
                        {
                            jobs.Add(new Tuple<string, string>(outputFolder, eachFilename));
                        }
                    }
                    else
                    {
                        return;
                    }
                }
            }

            if (jobs.Count == 0)
            {
                MessageBox.Show("No valid input files found.");
                return;
            }

            UpdateUIComponents(ConvertButton, BrowseFileButton, textBox1);
            this.progressBar1.Minimum = 0;
            this.progressBar1.Maximum = jobs.Count;
            this.progressBar1.Value = 0;
            backgroundWorker.RunWorkerAsync(jobs);
        }

        private void UpdateUIComponents(
            System.Windows.Forms.Button ConvertButton,
            System.Windows.Forms.Button BrowseFileButton,
            TextBox textBox1)
        {
            //    Update UI components
            ConvertButton.Text = "Cancel";
            BrowseFileButton.Enabled = false;
            textBox1.Enabled = false;
        }

        private void backgroundWorker_DoWork(object sender, DoWorkEventArgs e)
        {
            var jobs = e.Argument as List<Tuple<string, string>>;
            if (jobs == null)
            {
                return;
            }

            for (int index = 0; index < jobs.Count; index++)
            {
                if (backgroundWorker.CancellationPending)
                {
                    e.Cancel = true;
                    break;
                }

                string outputFolder = jobs[index].Item1;
                string nameOfFileForProcessing = jobs[index].Item2;
                if (String.IsNullOrEmpty(nameOfFileForProcessing))
                {
                    continue;
                }

                new CSharpFiles.FileConverter(nameOfFileForProcessing, outputFolder);

                //    Report progress
                backgroundWorker.ReportProgress(index + 1, nameOfFileForProcessing + '\t' + " file convertion finished." + System.Environment.NewLine);
            }
        }

        private void backgroundWorker_ProgressChanged(object sender, ProgressChangedEventArgs e)
        {
            int clamped = Math.Min(this.progressBar1.Maximum, Math.Max(this.progressBar1.Minimum, e.ProgressPercentage));
            this.progressBar1.Value = clamped;
            if (e.UserState != null)
            {
                this.ProcessingInfo.AppendText(e.UserState.ToString());
            }
        }

        private void backgroundWorker_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            if (e.Error != null)
            {
                this.ProcessingInfo.AppendText("Error: " + e.Error.Message + System.Environment.NewLine);
                MessageBox.Show("Conversion failed: " + e.Error.Message);
            }
            else if (e.Cancelled)
            {
                this.ProcessingInfo.AppendText("Conversion cancelled." + System.Environment.NewLine);
                MessageBox.Show("Conversion cancelled.");
            }
            else
            {
                this.ProcessingInfo.AppendText("All tasks finished." + System.Environment.NewLine);
                MessageBox.Show("All tasks finished.");
                textBox1.Text = "";
            }
            textBox1.Enabled = true;
            BrowseFileButton.Enabled = true;
            ConvertButton.Enabled = true;
            ConvertButton.Text = "Convert";
        }

    }
}
