using System.Collections.Generic;
using System.Text;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Microsoft.Win32;
using ParametersCsv.Core;

namespace ParametersCsv.Addin
{
    /// <summary>Read-only: writes UniqueId,Parameter,Value rows for the configured category and parameters.</summary>
    [Transaction(TransactionMode.ReadOnly)]
    public class ExportCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            Document doc = commandData.Application.ActiveUIDocument.Document;

            var dialog = new SaveFileDialog { Filter = "CSV file (*.csv)|*.csv", FileName = "parameters.csv" };
            if (dialog.ShowDialog() != true) return Result.Cancelled;

            var lines = new List<string> { Csv.Line("UniqueId", "Parameter", "Value") };
            foreach (Element e in new FilteredElementCollector(doc)
                .OfCategory(Settings.Category).WhereElementIsNotElementType())
            {
                foreach (string name in Settings.ParameterNames)
                {
                    Parameter p = e.LookupParameter(name);   // localized name; see RECIPE.md
                    if (p == null) continue;
                    // String storage: the text. Everything else: the text Revit shows (with units),
                    // so SetValueString can read it back.
                    string value = p.StorageType == StorageType.String ? p.AsString() : p.AsValueString();
                    lines.Add(Csv.Line(e.UniqueId, name, value));
                }
            }

            try
            {
                System.IO.File.WriteAllText(dialog.FileName, string.Join("\r\n", lines) + "\r\n", new UTF8Encoding(true));
            }
            catch (System.IO.IOException ex)
            {
                message = ex.Message;   // e.g. the file is open in Excel
                return Result.Failed;
            }

            TaskDialog.Show("Export parameters", (lines.Count - 1) + " value(s) written to:\n" + dialog.FileName);
            return Result.Succeeded;
        }
    }
}
