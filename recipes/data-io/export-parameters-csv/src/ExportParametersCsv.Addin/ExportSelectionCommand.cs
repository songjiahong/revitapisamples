using System;
using System.Collections.Generic;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using ExportParametersCsv.Core;

namespace ExportParametersCsv.Addin
{
    /// <summary>Exports the parameters of the currently selected elements to a CSV file the user chooses.</summary>
    [Transaction(TransactionMode.Manual)]
    public class ExportSelectionCommand : IExternalCommand
    {
        private const string Title = "Export parameters to CSV";

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            UIDocument uiDocument = commandData.Application.ActiveUIDocument;
            Document document = uiDocument.Document;

            ICollection<ElementId> selected = uiDocument.Selection.GetElementIds();
            if (selected.Count == 0)
            {
                TaskDialog.Show(Title, "Select one or more elements first, then run the command again.");
                return Result.Cancelled;
            }

            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Title = Title,
                Filter = "CSV file (*.csv)|*.csv",
                DefaultExt = ".csv",
                AddExtension = true,
                FileName = FileNameText.Sanitize(document.Title, "model") + "-parameters.csv",
            };
            if (dialog.ShowDialog() != true)
            {
                return Result.Cancelled;
            }

            try
            {
                ParameterTable table = ElementTableBuilder.Build(document, selected);
                table.Save(dialog.FileName);
                TaskDialog.Show(Title, "Exported " + table.RowCount + " element(s) to:\n" + dialog.FileName);
                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                // Most likely the file is open in another program or the folder is not writable.
                message = ex.Message;
                return Result.Failed;
            }
        }
    }
}
