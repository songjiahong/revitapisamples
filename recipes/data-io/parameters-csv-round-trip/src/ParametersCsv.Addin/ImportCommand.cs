using System.Collections.Generic;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Microsoft.Win32;
using ParametersCsv.Core;

namespace ParametersCsv.Addin
{
    /// <summary>
    /// Changes the model. Reads the CSV, shows a preview (nothing written), and only writes after the user agrees.
    /// Manual transaction mode: this command opens its own transactions.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    public class ImportCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            Document doc = commandData.Application.ActiveUIDocument.Document;

            var dialog = new OpenFileDialog { Filter = "CSV file (*.csv)|*.csv" };
            if (dialog.ShowDialog() != true) return Result.Cancelled;

            string text;
            try { text = System.IO.File.ReadAllText(dialog.FileName); }
            catch (System.IO.IOException ex) { message = ex.Message; return Result.Failed; }

            List<int> badRows;
            List<ChangeRow> changes = ChangeRow.FromCsv(text, out badRows);
            if (changes.Count == 0)
            {
                TaskDialog.Show("Import parameters", "No usable rows. The file needs the columns UniqueId, Parameter, Value.");
                return Result.Cancelled;
            }

            // Step 1: preview. Applies inside a transaction and rolls it back, so the model is unchanged.
            string preview = Applier.Apply(doc, changes, false);
            if (badRows.Count > 0) preview += "\nIgnored malformed lines: " + string.Join(", ", badRows);

            var ask = new TaskDialog("Import parameters")
            {
                MainInstruction = "Apply these changes?",
                MainContent = preview,
                CommonButtons = TaskDialogCommonButtons.Yes | TaskDialogCommonButtons.No,
                DefaultButton = TaskDialogResult.No
            };
            if (ask.Show() != TaskDialogResult.Yes) return Result.Cancelled;

            // Step 2: the real write, one transaction = one undo step.
            TaskDialog.Show("Import parameters", Applier.Apply(doc, changes, true));
            return Result.Succeeded;
        }
    }
}
