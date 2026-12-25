using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace ExportSheets
{
    /// <summary>
    /// Exports every printable sheet to DWG (with a saved DWG export setup) and to PDF, into a new time-stamped
    /// folder under Documents\RevitExports. Does not change the model. IFC is deliberately not included: its Export
    /// overload needs an open transaction and has no saved-setup lookup (see RECIPE.md).
    /// </summary>
    [Transaction(TransactionMode.ReadOnly)]
    public class ExportSheetsCommand : IExternalCommand
    {
        // Name of a DWG export setup you saved in Revit (Export > Options > Export Setups > DWG/DXF).
        private const string DwgSetupName = "My DWG setup";

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            Document doc = commandData.Application.ActiveUIDocument.Document;

            DWGExportOptions dwg = DWGExportOptions.GetPredefinedOptions(doc, DwgSetupName);
            if (dwg == null)
            {
                IList<string> names = BaseExportOptions.GetPredefinedSetupNames(doc);
                TaskDialog.Show("Export sheets",
                    "No DWG setup named \"" + DwgSetupName + "\". Available: " + string.Join(", ", names));
                return Result.Cancelled;
            }

            // Every view in a DWG or PDF export call must be printable, or the whole call fails.
            List<ElementId> sheets = new FilteredElementCollector(doc)
                .OfClass(typeof(ViewSheet)).Cast<ViewSheet>()
                .Where(s => s.CanBePrinted)
                .Select(s => s.Id).ToList();
            if (sheets.Count == 0)
            {
                TaskDialog.Show("Export sheets", "No printable sheets.");
                return Result.Cancelled;
            }

            // The folder must already exist.
            string folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "RevitExports", DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            Directory.CreateDirectory(folder);

            try
            {
                // Empty name = automatic file naming (null is not allowed).
                bool dwgOk = doc.Export(folder, "", sheets, dwg);
                // One PDF with all sheets. Combine is true by default, and then FileName must be set or the call throws.
                // With Combine = false, sheets with the same name can overwrite each other (default naming rule).
                // It returns true only if every view exported.
                bool pdfOk = doc.Export(folder, sheets, new PDFExportOptions { FileName = "Sheets" });
                TaskDialog.Show("Export sheets",
                    "DWG: " + (dwgOk ? "ok" : "failed") + "\nPDF: " + (pdfOk ? "ok" : "failed") + "\n" + folder);
                return Result.Succeeded;
            }
            catch (Autodesk.Revit.Exceptions.ApplicationException ex)
            {
                message = ex.Message;
                return Result.Failed;
            }
        }
    }
}
