using System.Collections.Generic;
using System.Globalization;
using Autodesk.Revit.DB;
using ExportParametersCsv.Core;

namespace ExportParametersCsv.Addin
{
    /// <summary>Turns Revit elements into a <see cref="ParameterTable"/>. No UI and no transaction: it only reads.</summary>
    internal static class ElementTableBuilder
    {
        public static ParameterTable Build(Document document, IEnumerable<ElementId> ids)
        {
            var table = new ParameterTable();
            foreach (ElementId id in ids)
            {
                Element element = document.GetElement(id);
                if (element == null)
                {
                    continue;
                }

                table.AddRow(
                    id.Value.ToString(CultureInfo.InvariantCulture),
                    element.Name,
                    element.Category?.Name,
                    ReadParameters(element));
            }

            return table;
        }

        private static IEnumerable<KeyValuePair<string, string>> ReadParameters(Element element)
        {
            // Same enumeration Autodesk's "Get Selected Element Parameters" walkthrough uses.
            foreach (Parameter parameter in element.Parameters)
            {
                yield return new KeyValuePair<string, string>(parameter.Definition.Name, ReadValue(parameter));
            }
        }

        private static string ReadValue(Parameter parameter)
        {
            switch (parameter.StorageType)
            {
                case StorageType.Double:
                    // Display string in the project's units (the walkthrough does the same); null for some parameters.
                    return parameter.AsValueString();
                case StorageType.Integer:
                    return parameter.AsInteger().ToString(CultureInfo.InvariantCulture);
                case StorageType.String:
                    return parameter.AsString();
                case StorageType.ElementId:
                    // The numeric id, as in the original sample. Ids are only meaningful inside this project and session.
                    return parameter.AsElementId().Value.ToString(CultureInfo.InvariantCulture);
                default:
                    return string.Empty;
            }
        }
    }
}
