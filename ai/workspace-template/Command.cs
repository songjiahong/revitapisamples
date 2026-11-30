using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace {{NAME}}
{
    /// <summary>
    /// Starter command: reads the active model and shows how many elements it contains.
    /// It changes nothing (TransactionMode.ReadOnly). Replace the body with what the user asked for.
    /// </summary>
    [Transaction(TransactionMode.ReadOnly)]
    public class Command : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            Document document = commandData.Application.ActiveUIDocument.Document;
            int count = new FilteredElementCollector(document).WhereElementIsNotElementType().GetElementCount();
            TaskDialog.Show("{{NAME}}", "This model has " + count + " elements.");
            return Result.Succeeded;
        }
    }
}
