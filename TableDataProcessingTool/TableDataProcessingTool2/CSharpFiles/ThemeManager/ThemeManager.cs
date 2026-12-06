using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace TableDataProcessingTool2.CSharpFiles
{
    public static class ThemeManager
    {
        public static readonly Color DarkFormBack = Color.FromArgb(30, 30, 30);
        public static readonly Color DarkSurfaceBack = Color.FromArgb(37, 37, 38);
        public static readonly Color DarkInputBack = Color.FromArgb(45, 45, 48);
        public static readonly Color DarkReadOnlyBack = Color.FromArgb(33, 33, 36);
        public static readonly Color DarkButtonBack = Color.FromArgb(55, 55, 60);
        public static readonly Color DarkButtonHover = Color.FromArgb(72, 72, 80);
        public static readonly Color DarkHeaderBack = Color.FromArgb(45, 45, 48);
        public static readonly Color DarkBorder = Color.FromArgb(68, 68, 74);
        public static readonly Color DarkSelectionBack = Color.FromArgb(38, 79, 120);
        public static readonly Color DarkAccent = Color.FromArgb(0, 122, 204);
        public static readonly Color DarkFore = Color.FromArgb(241, 241, 241);
        public static readonly Color DarkMutedFore = Color.FromArgb(150, 150, 155);

        private static readonly ToolStripProfessionalRenderer DarkMenuRenderer =
            new ToolStripProfessionalRenderer(new DarkMenuColorTable()) { RoundedEdges = false };
        private static readonly ToolStripProfessionalRenderer LightMenuRenderer =
            new ToolStripProfessionalRenderer() { RoundedEdges = false };

        public static event EventHandler? ThemeChanged;

        public static bool IsDarkMode
        {
            get => SettingsItems.IsDarkMode;
            set => SetDarkMode(value);
        }

        public static void ToggleDarkMode()
        {
            SetDarkMode(!SettingsItems.IsDarkMode);
        }

        public static void SetDarkMode(bool isDark)
        {
            if (SettingsItems.IsDarkMode == isDark)
            {
                return;
            }
            SettingsItems.IsDarkMode = isDark;
            ThemeChanged?.Invoke(null, EventArgs.Empty);
        }

        public static void RegisterForm(Form form, Action<bool>? onThemeApplied = null)
        {
            void ApplyCurrent()
            {
                if (form.IsDisposed)
                {
                    return;
                }
                ApplyTheme(form);
                onThemeApplied?.Invoke(SettingsItems.IsDarkMode);
            }

            EventHandler themeChangedHandler = (_, _) =>
            {
                if (form.IsDisposed)
                {
                    return;
                }
                if (form.InvokeRequired)
                {
                    form.BeginInvoke((MethodInvoker)ApplyCurrent);
                }
                else
                {
                    ApplyCurrent();
                }
            };

            EventHandler handleCreatedHandler = (_, _) =>
            {
                ApplyNativeWindowTheme(form, SettingsItems.IsDarkMode);
                ApplyNativeControlScrollbarsRecursive(form, SettingsItems.IsDarkMode);
            };

            ThemeChanged += themeChangedHandler;
            form.HandleCreated += handleCreatedHandler;
            form.FormClosed += (_, _) =>
            {
                ThemeChanged -= themeChangedHandler;
                form.HandleCreated -= handleCreatedHandler;
            };

            ApplyCurrent();
        }

        public static void ApplyTheme(Form form)
        {
            bool isDark = SettingsItems.IsDarkMode;
            form.SuspendLayout();
            try
            {
                form.BackColor = isDark
                    ? DarkFormBack
                    : (SettingsItems.HasCustomBackColor ? SettingsItems.backcolor : SystemColors.Control);
                form.ForeColor = isDark ? DarkFore : SystemColors.ControlText;

                ApplyNativeWindowTheme(form, isDark);

                foreach (Control child in form.Controls)
                {
                    ApplyControlTheme(child, isDark);
                }
            }
            finally
            {
                form.ResumeLayout(true);
                form.Invalidate(true);
            }
        }

        public static void ApplyControlTheme(Control control, bool isDark)
        {
            switch (control)
            {
                case MenuStrip menuStrip:
                    menuStrip.Renderer = isDark ? DarkMenuRenderer : LightMenuRenderer;
                    menuStrip.BackColor = isDark ? DarkSurfaceBack : SystemColors.Control;
                    menuStrip.ForeColor = isDark ? DarkFore : SystemColors.ControlText;
                    foreach (ToolStripItem item in menuStrip.Items)
                    {
                        ApplyToolStripItemTheme(item, isDark);
                    }
                    break;

                case DataGridView dgv:
                    ApplyDataGridViewTheme(dgv, isDark);
                    break;

                case Button button:
                    if (isDark)
                    {
                        button.FlatStyle = FlatStyle.Flat;
                        button.UseVisualStyleBackColor = false;
                        button.BackColor = DarkButtonBack;
                        button.ForeColor = DarkFore;
                        button.FlatAppearance.BorderColor = DarkBorder;
                        button.FlatAppearance.BorderSize = 1;
                        button.FlatAppearance.MouseOverBackColor = DarkButtonHover;
                        button.FlatAppearance.MouseDownBackColor = DarkAccent;
                    }
                    else
                    {
                        button.FlatStyle = FlatStyle.Standard;
                        button.UseVisualStyleBackColor = true;
                        button.ForeColor = SystemColors.ControlText;
                    }
                    break;

                case CheckBox checkBox:
                    checkBox.BackColor = Color.Transparent;
                    checkBox.ForeColor = isDark ? DarkFore : SystemColors.ControlText;
                    break;

                case RadioButton radioButton:
                    radioButton.BackColor = Color.Transparent;
                    radioButton.ForeColor = isDark ? DarkFore : SystemColors.ControlText;
                    break;

                case Label label:
                    label.BackColor = Color.Transparent;
                    label.ForeColor = isDark ? DarkFore : SystemColors.ControlText;
                    break;

                case TextBox textBox:
                    if (isDark)
                    {
                        textBox.BackColor = textBox.ReadOnly ? DarkReadOnlyBack : DarkInputBack;
                        textBox.ForeColor = DarkFore;
                        textBox.BorderStyle = BorderStyle.FixedSingle;
                    }
                    else
                    {
                        textBox.BackColor = textBox.ReadOnly ? SystemColors.Control : SystemColors.Window;
                        textBox.ForeColor = SystemColors.WindowText;
                        textBox.BorderStyle = BorderStyle.Fixed3D;
                    }
                    ApplyControlScrollbarTheme(textBox, isDark);
                    break;

                case ListBox listBox:
                    listBox.BackColor = isDark ? DarkInputBack : SystemColors.Window;
                    listBox.ForeColor = isDark ? DarkFore : SystemColors.WindowText;
                    listBox.BorderStyle = isDark ? BorderStyle.FixedSingle : BorderStyle.Fixed3D;
                    ApplyControlScrollbarTheme(listBox, isDark);
                    break;

                case ComboBox comboBox:
                    comboBox.BackColor = isDark ? DarkInputBack : SystemColors.Window;
                    comboBox.ForeColor = isDark ? DarkFore : SystemColors.WindowText;
                    comboBox.FlatStyle = isDark ? FlatStyle.Flat : FlatStyle.Standard;
                    ApplyControlScrollbarTheme(comboBox, isDark);
                    break;

                case GroupBox groupBox:
                    groupBox.BackColor = isDark
                        ? DarkSurfaceBack
                        : (SettingsItems.HasCustomBackColor ? SettingsItems.backcolor : SystemColors.Control);
                    groupBox.ForeColor = isDark ? DarkFore : SystemColors.ControlText;
                    break;

                case TabControl tabControl:
                    ApplyTabControlTheme(tabControl, isDark);
                    break;

                case TabPage tabPage:
                    tabPage.UseVisualStyleBackColor = !isDark;
                    tabPage.BackColor = isDark ? DarkSurfaceBack : SystemColors.Control;
                    tabPage.ForeColor = isDark ? DarkFore : SystemColors.ControlText;
                    break;

                case ProgressBar progressBar:
                    progressBar.BackColor = isDark ? DarkInputBack : SystemColors.Control;
                    ApplyControlScrollbarTheme(progressBar, isDark);
                    break;

                default:
                    control.BackColor = isDark ? DarkFormBack : SystemColors.Control;
                    control.ForeColor = isDark ? DarkFore : SystemColors.ControlText;
                    break;
            }

            foreach (Control child in control.Controls)
            {
                ApplyControlTheme(child, isDark);
            }
        }

        public static Color GetContrastingForeColor(Color background)
        {
            double luminance = (0.299 * background.R + 0.587 * background.G + 0.114 * background.B) / 255.0;
            return luminance > 0.5 ? Color.Black : Color.White;
        }

        private static void ApplyDataGridViewTheme(DataGridView dgv, bool isDark)
        {
            dgv.EnableHeadersVisualStyles = !isDark;
            dgv.BorderStyle = isDark ? BorderStyle.FixedSingle : BorderStyle.Fixed3D;
            dgv.BackgroundColor = isDark ? DarkFormBack : SystemColors.AppWorkspace;
            dgv.GridColor = isDark ? DarkBorder : SystemColors.ControlDark;

            dgv.DefaultCellStyle.BackColor = isDark ? DarkInputBack : SystemColors.Window;
            dgv.DefaultCellStyle.ForeColor = isDark ? DarkFore : SystemColors.ControlText;
            dgv.DefaultCellStyle.SelectionBackColor = isDark ? DarkSelectionBack : SystemColors.Highlight;
            dgv.DefaultCellStyle.SelectionForeColor = isDark ? Color.White : SystemColors.HighlightText;

            dgv.ColumnHeadersDefaultCellStyle.BackColor = isDark ? DarkHeaderBack : SystemColors.Control;
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = isDark ? DarkFore : SystemColors.ControlText;
            dgv.ColumnHeadersDefaultCellStyle.SelectionBackColor = isDark ? DarkSelectionBack : SystemColors.Highlight;
            dgv.ColumnHeadersDefaultCellStyle.SelectionForeColor = isDark ? Color.White : SystemColors.HighlightText;

            dgv.RowHeadersDefaultCellStyle.BackColor = isDark ? DarkHeaderBack : SystemColors.Control;
            dgv.RowHeadersDefaultCellStyle.ForeColor = isDark ? DarkFore : SystemColors.ControlText;
            dgv.RowHeadersDefaultCellStyle.SelectionBackColor = isDark ? DarkSelectionBack : SystemColors.Highlight;
            dgv.RowHeadersDefaultCellStyle.SelectionForeColor = isDark ? Color.White : SystemColors.HighlightText;

            // Ensure cells with custom spreadsheet highlight colors keep legible text
            for (int r = 0; r < dgv.Rows.Count; r++)
            {
                DataGridViewRow row = dgv.Rows[r];
                for (int c = 0; c < row.Cells.Count; c++)
                {
                    if (row.Cells[c].HasStyle)
                    {
                        Color cellBack = row.Cells[c].Style.BackColor;
                        if (!cellBack.IsEmpty)
                        {
                            row.Cells[c].Style.ForeColor = GetContrastingForeColor(cellBack);
                        }
                    }
                }
            }

            ApplyControlScrollbarTheme(dgv, isDark);
        }

        private static void ApplyTabControlTheme(TabControl tabControl, bool isDark)
        {
            tabControl.DrawItem -= TabControl_DrawItem;
            if (isDark)
            {
                tabControl.DrawMode = TabDrawMode.OwnerDrawFixed;
                tabControl.DrawItem += TabControl_DrawItem;
            }
            else
            {
                tabControl.DrawMode = TabDrawMode.Normal;
            }
            tabControl.Invalidate();
        }

        private static void TabControl_DrawItem(object? sender, DrawItemEventArgs e)
        {
            if (sender is not TabControl tabControl || e.Index < 0 || e.Index >= tabControl.TabPages.Count)
            {
                return;
            }

            Rectangle clientRect = tabControl.ClientRectangle;
            using (Brush bgBrush = new SolidBrush(DarkFormBack))
            {
                if (e.Index == 0)
                {
                    e.Graphics.FillRectangle(bgBrush, new Rectangle(0, 0, clientRect.Width, e.Bounds.Bottom + 2));
                }
            }

            bool isSelected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            Color tabBack = isSelected ? DarkInputBack : DarkSurfaceBack;
            using (Brush tabBrush = new SolidBrush(tabBack))
            {
                e.Graphics.FillRectangle(tabBrush, e.Bounds);
            }

            TextRenderer.DrawText(
                e.Graphics,
                tabControl.TabPages[e.Index].Text,
                e.Font ?? tabControl.Font,
                e.Bounds,
                DarkFore,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        private static void ApplyToolStripItemTheme(ToolStripItem item, bool isDark)
        {
            item.ForeColor = isDark ? DarkFore : SystemColors.ControlText;
            item.BackColor = isDark ? DarkSurfaceBack : SystemColors.Control;
            if (item is ToolStripMenuItem menuItem)
            {
                menuItem.DropDown.BackColor = isDark ? DarkSurfaceBack : SystemColors.ControlLightLight;
                menuItem.DropDown.ForeColor = isDark ? DarkFore : SystemColors.ControlText;
                foreach (ToolStripItem subItem in menuItem.DropDownItems)
                {
                    ApplyToolStripItemTheme(subItem, isDark);
                }
            }
        }

        private static void ApplyNativeControlScrollbarsRecursive(Control root, bool isDark)
        {
            ApplyControlScrollbarTheme(root, isDark);
            foreach (Control child in root.Controls)
            {
                ApplyNativeControlScrollbarsRecursive(child, isDark);
            }
        }

        private static void ApplyControlScrollbarTheme(Control control, bool isDark)
        {
            if (!control.IsHandleCreated)
            {
                return;
            }
            try
            {
                SetWindowTheme(control.Handle, isDark ? "DarkMode_Explorer" : "Explorer", null);
            }
            catch
            {
            }
        }

        private static void ApplyNativeWindowTheme(Form form, bool isDark)
        {
            if (!form.IsHandleCreated)
            {
                return;
            }
            try
            {
                int useDark = isDark ? 1 : 0;
                const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
                const int DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1 = 19;
                if (DwmSetWindowAttribute(form.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref useDark, sizeof(int)) != 0)
                {
                    DwmSetWindowAttribute(form.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1, ref useDark, sizeof(int));
                }
            }
            catch
            {
            }
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hWnd, string? pszSubAppName, string? pszSubIdList);

        private sealed class DarkMenuColorTable : ProfessionalColorTable
        {
            public override Color MenuStripGradientBegin => DarkSurfaceBack;
            public override Color MenuStripGradientEnd => DarkSurfaceBack;
            public override Color ToolStripDropDownBackground => DarkSurfaceBack;
            public override Color ImageMarginGradientBegin => DarkSurfaceBack;
            public override Color ImageMarginGradientMiddle => DarkSurfaceBack;
            public override Color ImageMarginGradientEnd => DarkSurfaceBack;
            public override Color MenuBorder => DarkBorder;
            public override Color MenuItemBorder => DarkAccent;
            public override Color MenuItemSelected => DarkButtonHover;
            public override Color MenuItemSelectedGradientBegin => DarkButtonHover;
            public override Color MenuItemSelectedGradientEnd => DarkButtonHover;
            public override Color MenuItemPressedGradientBegin => DarkInputBack;
            public override Color MenuItemPressedGradientMiddle => DarkInputBack;
            public override Color MenuItemPressedGradientEnd => DarkInputBack;
            public override Color SeparatorDark => DarkBorder;
            public override Color SeparatorLight => DarkSurfaceBack;
            public override Color CheckBackground => DarkAccent;
            public override Color CheckSelectedBackground => DarkAccent;
            public override Color CheckPressedBackground => DarkSelectionBack;
        }
    }
}
