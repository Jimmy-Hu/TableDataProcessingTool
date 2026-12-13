using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TableDataProcessingTool.ExtendedComponents
{
    public class FontSelectorComboBox : ComboBox
    {
        protected override void OnCreateControl()
        {
            base.OnCreateControl();
            DropDownStyle = ComboBoxStyle.DropDownList; // Don't let the user type an invalid value.

            // Reference: https://stackoverflow.com/a/4667601/6667035
            DrawMode = DrawMode.OwnerDrawFixed;

            Items.Clear();

            // Get the installed font families.
            using (InstalledFontCollection installedFontCollection = new InstalledFontCollection())
            {
                // Add the font families to the ComboBox.
                foreach (FontFamily fontFamily in installedFontCollection.Families)
                {
                    Items.Add(fontFamily.Name);
                }
            }

            int calibriIndex = FindStringExact("Calibri");
            if (calibriIndex >= 0)
            {
                SelectedIndex = calibriIndex;
            }
            else if (Items.Count > 0)
            {
                SelectedIndex = 0;
            }
            DrawItem -= DrawThisItem;
            DrawItem += DrawThisItem;
        }

        protected override void Dispose(bool disposing)
        {
            DrawItem -= DrawThisItem;
            base.Dispose(disposing);
        }

        public static Font CreateSafeFont(string familyName, float emSize)
        {
            float safeSize = Math.Max(1.0f, emSize);
            try
            {
                using (FontFamily family = new FontFamily(familyName))
                {
                    FontStyle[] candidateStyles = new FontStyle[]
                    {
                        FontStyle.Regular,
                        FontStyle.Bold,
                        FontStyle.Italic,
                        FontStyle.Underline,
                        FontStyle.Strikeout
                    };
                    foreach (FontStyle style in candidateStyles)
                    {
                        if (family.IsStyleAvailable(style))
                        {
                            return new Font(family, safeSize, style);
                        }
                    }
                }
            }
            catch
            {
            }
            return new Font(SystemFonts.DefaultFont.FontFamily, safeSize, FontStyle.Regular);
        }

        private void DrawThisItem(object sender, DrawItemEventArgs e)
        {
            ComboBox comboBox = sender as ComboBox;
            if (comboBox == null || e.Index < 0 || e.Index >= comboBox.Items.Count)
            {
                return;
            }

            e.DrawBackground();

            // Get the item text
            string text = comboBox.Items[e.Index]?.ToString() ?? string.Empty;

            // Draw the text
            using (Font itemFont = CreateSafeFont(text, 14.0f))
            using (Brush textBrush = new SolidBrush(e.ForeColor))
            {
                e.Graphics.DrawString(
                    text,
                    itemFont,
                    textBrush,
                    e.Bounds.X,
                    e.Bounds.Y,
                    StringFormat.GenericDefault);
            }
            e.DrawFocusRectangle();
        }
    }
}
