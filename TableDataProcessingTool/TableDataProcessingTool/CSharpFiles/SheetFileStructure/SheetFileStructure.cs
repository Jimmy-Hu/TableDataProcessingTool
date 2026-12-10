#define _WINDOWS

using ClosedXML.Excel;
using DocumentFormat.OpenXml.Office2010.Excel;
using ExcelDataReader;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TableDataProcessingTool.CSharpFiles
{
    [Serializable]
    public class SheetFileStructure : BaseClass
    {
        private string Filename = "";
        private List<SheetStructure> SheetStructures;

        public SheetFileStructure(string FilenameInput)
        {
            if (System.IO.Path.GetExtension(FilenameInput).Equals(".sheets", StringComparison.OrdinalIgnoreCase))
            {
                var LoadedData = ReadFromBinaryFile<Tuple<string, List<SheetStructure>>>(FilenameInput);
                this.Filename = LoadedData.Item1;
                this.SheetStructures = LoadedData.Item2 ?? new List<SheetStructure>();
                return;
            }
            
            this.Filename = FilenameInput;
            this.SheetStructures = new List<SheetStructure>();
            if (File.Exists(this.Filename))                        //    File is existed
            {
                var TabelReadFromFile = ReadXLSXFile(this.Filename);
                string ext = System.IO.Path.GetExtension(FilenameInput);
                bool isModernExcel = ext.Equals(".xlsx", StringComparison.OrdinalIgnoreCase) ||
                                     ext.Equals(".xlsm", StringComparison.OrdinalIgnoreCase);
                bool isLegacyExcel = ext.Equals(".xls", StringComparison.OrdinalIgnoreCase);

                XLWorkbook styleWorkbook = null;
                Microsoft.Office.Interop.Excel.Application excelApp = null;
                Microsoft.Office.Interop.Excel.Workbook excelWorkbook = null;
                try
                {
                    #if _WINDOWS
                    if (isModernExcel)
                    {
                        styleWorkbook = new XLWorkbook(FilenameInput);
                    }
                    else if (isLegacyExcel && TabelReadFromFile.Tables.Count > 0)
                    {
                        try
                        {
                            excelApp = new Microsoft.Office.Interop.Excel.Application();
                            excelWorkbook = excelApp.Workbooks.Open(Path.GetFullPath(FilenameInput), ReadOnly: true);
                        }
                        catch
                        {
                            excelWorkbook = null;
                        }
                    }
                    #endif

                    for (int LoopNumberForTableCount = 0; LoopNumberForTableCount < TabelReadFromFile.Tables.Count; LoopNumberForTableCount++)
                    {
                        var NewSheetStructure = TableToSheetStructure((uint)LoopNumberForTableCount, TabelReadFromFile.Tables[LoopNumberForTableCount].TableName, TabelReadFromFile.Tables[LoopNumberForTableCount]);

                        #if _WINDOWS
                        if (styleWorkbook != null && styleWorkbook.TryGetWorksheet(NewSheetStructure.GetSheetName(), out var xlSheet))
                        {
                            TableDataProcessingTool.CSharpFiles.BlockStructure NewBlockStructure = NewSheetStructure.GetBlockStructure();
                            int sizeX = NewBlockStructure.GetBlockSizeX();
                            int sizeY = NewBlockStructure.GetBlockSizeY();
                            for (int x = 0; x < sizeX; x++)
                            {
                                for (int y = 0; y < sizeY; y++)
                                {
                                    try
                                    {
                                        var fill = xlSheet.Cell(y + 1, x + 1).Style.Fill;
                                        if (fill.PatternType == XLFillPatternValues.None)
                                        {
                                            continue;
                                        }
                                        var xlColor = fill.BackgroundColor;
                                        if (xlColor != XLColor.NoColor && TryResolveXLColor(styleWorkbook, xlColor, out System.Drawing.Color sysColor))
                                        {
                                            NewBlockStructure.GetCell(x, y).SetBackGroundColor(
                                                XLColor.FromArgb(sysColor.A, sysColor.R, sysColor.G, sysColor.B));
                                        }
                                    }
                                    catch
                                    {
                                    }
                                }
                            }
                            NewSheetStructure.SetBlockStructure(NewBlockStructure);
                        }
                        else if (excelWorkbook != null)
                        {
                            TableDataProcessingTool.CSharpFiles.BlockStructure NewBlockStructure = NewSheetStructure.GetBlockStructure();
                            for (int LoopNumberX = 0; LoopNumberX < NewBlockStructure.GetBlockSizeX(); LoopNumberX++)
                            {
                                for (int LoopNumberY = 0; LoopNumberY < NewBlockStructure.GetBlockSizeY(); LoopNumberY++)
                                {
                                    System.Drawing.Color SystemDrawingColor =
                                        GetBackgroundColor(excelWorkbook, NewSheetStructure.GetSheetName(), (uint)LoopNumberX, (uint)LoopNumberY);
                                    if (SystemDrawingColor != System.Drawing.Color.Transparent && !SystemDrawingColor.IsEmpty)
                                    {
                                        NewBlockStructure.GetCell(LoopNumberX, LoopNumberY).SetBackGroundColor(XLColor.FromArgb(
                                            SystemDrawingColor.A, SystemDrawingColor.R, SystemDrawingColor.G, SystemDrawingColor.B));
                                    }
                                }
                            }
                            NewSheetStructure.SetBlockStructure(NewBlockStructure);
                        }
                        #endif
                        this.SheetStructures.Add(NewSheetStructure);
                    }
                }
                finally
                {
                    if (styleWorkbook != null)
                    {
                        styleWorkbook.Dispose();
                    }
                    if (excelWorkbook != null)
                    {
                        try { excelWorkbook.Close(false); } catch { }
                    }
                    if (excelApp != null)
                    {
                        try { excelApp.Quit(); } catch { }
                    }
                }
            }
        }

        private static bool TryResolveXLColor(XLWorkbook workbook, XLColor xlColor, out System.Drawing.Color resolvedColor)
        {
            resolvedColor = System.Drawing.Color.Empty;
            if (xlColor == XLColor.NoColor)
            {
                return false;
            }
            switch (xlColor.ColorType)
            {
                case XLColorType.Color:
                    resolvedColor = xlColor.Color;
                    return true;
                case XLColorType.Theme:
                    var themeColor = workbook.Theme.ResolveThemeColor(xlColor.ThemeColor);
                    if (themeColor.ColorType == XLColorType.Color)
                    {
                        resolvedColor = themeColor.Color;
                        return true;
                    }
                    return false;
                case XLColorType.Indexed:
                    if (xlColor.Indexed >= 0 && xlColor.Indexed < 64)
                    {
                        resolvedColor = xlColor.Color;
                        return true;
                    }
                    return false;
                default:
                    return false;
            }
        }

        public SheetFileStructure Add(SheetStructure NewSheetStructure)
        {
            this.SheetStructures.Add(NewSheetStructure);
            return this;
        }

        public SheetFileStructure Clear()
        {
            this.SheetStructures.Clear();
            return this;
        }

        public SheetFileStructure DeepClone()
        {
            return (SheetFileStructure)DeepClone(this);
        }

        public void Print()
        {
            foreach (var EachSheet in this.GetSheetStructures())
            {
                EachSheet.Print();
                Console.WriteLine("================================================");
            }
        }

        private System.Data.DataSet ReadXLSXFile(string Filename)
        {
            string file = Filename;
            if (File.Exists(file))
            {
                var extension = Path.GetExtension(file).ToLower();
                Console.WriteLine("Read file: " + file);
                using (var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    //    Perform file reading process based on file type
                    ExcelDataReader.IExcelDataReader reader = null;
                    if (extension == ".xls")
                    {
                        Console.WriteLine(" => XLS format");
                        reader = ExcelDataReader.ExcelReaderFactory.CreateBinaryReader(stream, new ExcelDataReader.ExcelReaderConfiguration()
                        {
                            FallbackEncoding = Encoding.GetEncoding("big5")
                        });
                    }
                    else if (extension == ".xlsx" || extension.Equals(".xlsm"))
                    {
                        Console.WriteLine(" => XLSX format / XLSM format");
                        reader = ExcelDataReader.ExcelReaderFactory.CreateOpenXmlReader(stream);
                    }
                    else if (extension == ".csv")
                    {
                        Console.WriteLine(" => CSV format");
                        reader = ExcelDataReader.ExcelReaderFactory.CreateCsvReader(stream, new ExcelDataReader.ExcelReaderConfiguration()
                        {
                            FallbackEncoding = Encoding.GetEncoding("big5")
                        });
                    }
                    else if (extension == ".txt")
                    {
                        Console.WriteLine(" => Text(Tab Separated) format");
                        reader = ExcelDataReader.ExcelReaderFactory.CreateCsvReader(stream, new ExcelDataReader.ExcelReaderConfiguration()
                        {
                            FallbackEncoding = Encoding.GetEncoding("big5"),
                            AutodetectSeparators = new char[] { '\t' }
                        });
                    }

                    //    Unknown file format handling
                    if (reader == null)
                    {
                        Console.WriteLine("Unknown file type：" + extension);
                        return new System.Data.DataSet();
                    }

                    Console.WriteLine(" => Generating Result...");

                    System.Data.DataSet ds;
                    using (reader)
                    {
                        ds = reader.AsDataSet(new ExcelDataSetConfiguration()
                        {
                            UseColumnDataType = false,
                            ConfigureDataTable = (tableReader) => new ExcelDataTableConfiguration()
                            {
                                //    Read title of data
                                UseHeaderRow = false
                            }
                        });

                        return ds;
                    }
                }
            }
            else
            {
                Console.WriteLine("File " + file + " does not exist!");
                return new System.Data.DataSet();
            }
        }

        private string GetDataFromDataSet(System.Data.DataSet DataSetInput, int SheetNumber, int RowNumber, int ColumnNumber)
        {
            try
            {
                 return DataSetInput.Tables[SheetNumber].Rows[RowNumber][ColumnNumber].ToString();
            }
            catch (Exception)
            {
                return null;
            }
        }
        #if _WINDOWS
        private System.Drawing.Color GetBackgroundColor(
            Microsoft.Office.Interop.Excel.Workbook WorkbookObject, 
            string SheetName,
            uint LocationX,
            uint LocationY
            )
        {
            try
            {
                Microsoft.Office.Interop.Excel.Worksheet ExcelWorksheet = WorkbookObject.Worksheets[SheetName];
                var interior = ExcelWorksheet.Cells[LocationY + 1, LocationX + 1].Interior;
                if (System.Convert.ToInt32(interior.ColorIndex) == -4142) // xlColorIndexNone
                {
                    return System.Drawing.Color.Transparent;
                }
                return System.Drawing.ColorTranslator.FromOle(
                    System.Convert.ToInt32(interior.Color)
                    );
            }
            catch (Exception)
            {
                return System.Drawing.Color.Transparent;
            }
        }
        #endif

        #if _WINDOWS
        private Microsoft.Office.Interop.Excel.Borders GetBorders(
            Microsoft.Office.Interop.Excel.Workbook WorkbookObject,
            string SheetName,
            uint LocationX,
            uint LocationY
            )
        {
            try
            {
                Microsoft.Office.Interop.Excel.Worksheet ExcelWorksheet = WorkbookObject.Worksheets[SheetName];
                return ExcelWorksheet.Cells[LocationY + 1, LocationX + 1].Borders;
            }
            catch (Exception)
            {
                return null;
            }
        }
        #endif

        private SheetStructure TableToSheetStructure(uint SheetIndexInput, string SheetNameInput, System.Data.DataTable DataTableInput)
        {
            uint RowSize = (uint)DataTableInput.Rows.Count;
            uint ColumnSize = RowSize > 0 ? (uint)DataTableInput.Columns.Count : 0u;

            var BlockStructureObject = new BlockStructure(ColumnSize, RowSize);
            uint LoopNumberY = 0;
            foreach (System.Data.DataRow row in DataTableInput.Rows)//y
            {
                uint LoopNumberX = 0;
                foreach (System.Data.DataColumn col in DataTableInput.Columns)//x
                {
                    BlockStructureObject = BlockStructureObject.SetCell(new CellStructure(row[col]?.ToString() ?? ""), LoopNumberX, LoopNumberY).Item2;
                    LoopNumberX = LoopNumberX + 1;
                }
                LoopNumberY = LoopNumberY + 1;
            }

            return new SheetStructure(SheetIndexInput, SheetNameInput, BlockStructureObject);
        }

        public SheetStructure GetSheetStructure(int Index)
        {
            if (Index >= 0 && Index < this.SheetStructures.Count)
            {
                return this.SheetStructures[Index];
            }
            return null;
        }

        public SheetStructure GetSheetStructureByName(string NameInput)
        {
            foreach (var EachSheetStructure in this.SheetStructures)
            {
                if (EachSheetStructure.GetSheetName().Equals(NameInput).Equals(true))
                {
                    return EachSheetStructure;
                }
            }
            return null;
        }

        public List<SheetStructure> GetSheetStructures()
        {
            return this.SheetStructures;
        }
        public SheetFileStructure SetSheetStructures(List<SheetStructure> SheetStructuresInput)
        {
            this.SheetStructures = SheetStructuresInput;
            return this;
        }
        public void SaveFileForced()
        {
            SaveFileForced(this.Filename);
        }
        public void SaveFileForced(string InputFilename)
        {
            //    Reference: https://github.com/closedxml/closedxml
            using (var workbook = new ClosedXML.Excel.XLWorkbook())
            {
                foreach (var EachSheet in this.SheetStructures)
                {
                    //    Create new worksheet
                    var worksheet = workbook.Worksheets.Add(EachSheet.GetSheetName());

                    //    Write data to the worksheet
                    for (uint LoopNumberY = 0; LoopNumberY < EachSheet.GetSizeY(); LoopNumberY++)
                    {
                        for (uint LoopNumberX = 0; LoopNumberX < EachSheet.GetSizeX(); LoopNumberX++)
                        {
                            try
                            {
                                if (EachSheet.GetBlockStructure().GetCell(LoopNumberX, LoopNumberY).IsBackGroundColorUsed().Equals(true))
                                {
                                    ClosedXMLWriteData(ref worksheet, (int)LoopNumberY, (int)LoopNumberX,
                                    EachSheet.GetBlockStructure().GetCell(LoopNumberX, LoopNumberY).GetString(),
                                    EachSheet.GetBlockStructure().GetCell(LoopNumberX, LoopNumberY).GetBackGroundColor());
                                }
                                else
                                {
                                    ClosedXMLWriteData(ref worksheet, (int)LoopNumberY, (int)LoopNumberX,
                                    EachSheet.GetBlockStructure().GetCell(LoopNumberX, LoopNumberY).GetString());
                                }
                                
                            }
                            catch (Exception)
                            {

                                //throw;
                            }
                        }
                        
                    }
                }
                if (this.SheetStructures.Count.Equals(0))            //    no any worksheet
                {
                    //    Create new worksheet
                    var worksheet = workbook.Worksheets.Add("New Sheet");
                }

                //    Save file
                SaveWorkbookForced(workbook, InputFilename);
            }
        }

        /// <summary>
        /// Index start from 0
        /// </summary>
        /// <param name="Row"></param>
        /// <param name="Column"></param>
        /// <param name="DataInput"></param>
        private void ClosedXMLWriteData(ref ClosedXML.Excel.IXLWorksheet WorkSheetInput, int Row, int Column, string DataInput)
        {
            WorkSheetInput.Cell(Row + 1, Column + 1).Value = DataInput;
        }
        private void ClosedXMLWriteData(
            ref ClosedXML.Excel.IXLWorksheet WorkSheetInput,
            int Row,
            int Column,
            string DataInput,
            ClosedXML.Excel.XLColor BackGroundColor)
        {
            WorkSheetInput.Cell(Row + 1, Column + 1).Value = DataInput;
            WorkSheetInput.Cell(Row + 1, Column + 1).Style.Fill.BackgroundColor = BackGroundColor;
        }

        private void SaveWorkbookForced(ClosedXML.Excel.XLWorkbook xLWorkbook, string Filename)
        {
            try
            {
                xLWorkbook.SaveAs(Filename);
            }
            catch (Exception)
            {
                KillExcelApplication();
                System.Threading.Thread.Sleep(500);                 //    Add delay for waiting Excel closing
                xLWorkbook.SaveAs(Filename);
            }
        }

        private void KillExcelApplication()
        {
            KillApplication("Excel");
        }

        private void KillApplication(in string ApplicationName)
        {
            try
            {
                foreach (var process in System.Diagnostics.Process.GetProcessesByName(ApplicationName))
                {
                    process.Kill();
                }
            }
            catch (Exception)
            {
                return;
            }
        }

        public void Save(string Filename)
        {
            WriteToBinaryFile<Tuple<string, List<SheetStructure>>>(
                Filename,
                new Tuple<string, List<SheetStructure>>(this.Filename, this.SheetStructures)
                );
        }

        public void Load(string Filename)
        {
            var LoadedData = ReadFromBinaryFile<Tuple<string, List<SheetStructure>>>(Filename);
            this.Filename = LoadedData.Item1;
            this.SheetStructures = LoadedData.Item2;
        }

        /// <summary>
        /// Writes the given object instance to a binary file.
        /// <para>Object type (and all child types) must be decorated with the [Serializable] attribute.</para>
        /// <para>To prevent a variable from being serialized, decorate it with the [NonSerialized] attribute; cannot be applied to properties.</para>
        /// Reference: https://stackoverflow.com/a/22425211/6667035
        /// </summary>
        /// <typeparam name="T">The type of object being written to the XML file.</typeparam>
        /// <param name="filePath">The file path to write the object instance to.</param>
        /// <param name="objectToWrite">The object instance to write to the XML file.</param>
        /// <param name="append">If false the file will be overwritten if it already exists. If true the contents will be appended to the file.</param>
        private static void WriteToBinaryFile<T>(string filePath, T objectToWrite, bool append = false)
        {
            using (System.IO.Stream stream = System.IO.File.Open(filePath, append ? System.IO.FileMode.Append : System.IO.FileMode.Create))
            {
                var binaryFormatter = new System.Runtime.Serialization.Formatters.Binary.BinaryFormatter();
                binaryFormatter.Serialize(stream, objectToWrite);
            }
        }

        /// <summary>
        /// Reads an object instance from a binary file.
        /// Reference: https://stackoverflow.com/a/22425211/6667035
        /// </summary>
        /// <typeparam name="T">The type of object to read from the XML.</typeparam>
        /// <param name="filePath">The file path to read the object instance from.</param>
        /// <returns>Returns a new instance of the object read from the binary file.</returns>
        private static T ReadFromBinaryFile<T>(string filePath)
        {
            using (System.IO.Stream stream = System.IO.File.Open(filePath, System.IO.FileMode.Open))
            {
                var binaryFormatter = new System.Runtime.Serialization.Formatters.Binary.BinaryFormatter();
                return (T)binaryFormatter.Deserialize(stream);
            }
        }
    }
}
