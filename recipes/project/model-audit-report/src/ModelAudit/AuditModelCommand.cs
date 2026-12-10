using System;
using System.IO;
using System.Linq;
using System.Text;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace ModelAudit
{
    /// <summary>
    /// Read-only audit: warnings, missing/empty parameter values, and family-name rule breaks, written to one CSV.
    /// ReadOnly means no transaction is created for this command.
    /// </summary>
    [Transaction(TransactionMode.ReadOnly)]
    public class AuditModelCommand : IExternalCommand
    {
        // Change these to your office rules.
        private const BuiltInCategory Category = BuiltInCategory.OST_Doors;
        private const string RequiredParameter = "Mark";   // localized name: use the name your Revit shows
        private const string FamilyPrefix = "ACME_";

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            Document doc = commandData.Application.ActiveUIDocument.Document;
            var csv = new StringBuilder("Check,Severity,Element id,Detail\r\n");

            // 1. Warnings (same list as Manage > Inquiry > Review Warnings)
            foreach (FailureMessage warning in doc.GetWarnings())
            {
                string ids = string.Join(" ", warning.GetFailingElements().Select(IdText));
                Row(csv, "Warning", warning.GetSeverity().ToString(), ids, warning.GetDescriptionText());
            }

            // 2. Missing or empty parameter values. Native filters first, LINQ afterwards.
            foreach (Element e in new FilteredElementCollector(doc).OfCategory(Category).WhereElementIsNotElementType())
            {
                var found = e.GetParameters(RequiredParameter);
                if (found.Count == 0)
                {
                    Row(csv, "Missing parameter", "", IdText(e.Id), RequiredParameter + " does not exist");
                    continue;
                }

                Parameter p = found[0];
                bool empty = !p.HasValue
                    || (p.StorageType == StorageType.String && string.IsNullOrWhiteSpace(p.AsString()));
                if (empty)
                {
                    Row(csv, "Empty value", "", IdText(e.Id), RequiredParameter + " has no value");
                }
            }

            // 3. Family names
            foreach (ElementType type in new FilteredElementCollector(doc)
                .OfCategory(Category).WhereElementIsElementType().Cast<ElementType>())
            {
                if (!type.FamilyName.StartsWith(FamilyPrefix, StringComparison.Ordinal))
                {
                    Row(csv, "Family name", "", IdText(type.Id),
                        "\"" + type.FamilyName + "\" does not start with " + FamilyPrefix);
                }
            }

            string path = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "RevitAudit-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".csv");
            File.WriteAllText(path, csv.ToString(), new UTF8Encoding(true));
            TaskDialog.Show("Model audit", "Report saved to:\n" + path);
            return Result.Succeeded;
        }

        // ElementId.Value is 64-bit (Revit 2024 API and later).
        private static string IdText(ElementId id)
        {
            return id.Value.ToString();
        }

        private static void Row(StringBuilder csv, string check, string severity, string id, string detail)
        {
            csv.Append(check).Append(',').Append(severity).Append(',').Append(id).Append(',')
               .Append('"').Append(detail.Replace("\"", "\"\"")).Append("\"\r\n");
        }
    }
}
