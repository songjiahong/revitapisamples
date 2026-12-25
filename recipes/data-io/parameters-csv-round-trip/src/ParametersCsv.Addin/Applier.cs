using System.Collections.Generic;
using Autodesk.Revit.DB;
using ParametersCsv.Core;

namespace ParametersCsv.Addin
{
    internal static class Applier
    {
        /// <summary>Returns a report. When <paramref name="commit"/> is false the transaction is rolled back.</summary>
        public static string Apply(Document doc, IList<ChangeRow> changes, bool commit)
        {
            int ok = 0, same = 0, skipped = 0;
            var problems = new List<string>();

            using (var t = new Transaction(doc, "Import parameters from CSV"))
            {
                t.Start();
                foreach (ChangeRow c in changes)
                {
                    Element e = doc.GetElement(c.UniqueId);   // GetElement(string uniqueId): confirm the overload in your Revit version
                    // LookupParameter would silently return one of several parameters with the same name.
                    IList<Parameter> found = e == null ? new List<Parameter>() : e.GetParameters(c.ParameterName);
                    if (found.Count == 0) { skipped++; problems.Add(c.UniqueId + ": no such element or parameter"); continue; }
                    if (found.Count > 1) { skipped++; problems.Add(c.UniqueId + ": several parameters are called " + c.ParameterName); continue; }
                    Parameter p = found[0];
                    if (p.IsReadOnly) { skipped++; problems.Add(c.UniqueId + ": " + c.ParameterName + " is read-only"); continue; }

                    string current = (p.StorageType == StorageType.String ? p.AsString() : p.AsValueString()) ?? "";   // never filled in = null, empty in the CSV
                    if (current == c.Text) { same++; continue; }

                    bool set = false;
                    try
                    {
                        switch (p.StorageType)
                        {
                            case StorageType.String: set = p.Set(c.Text); break;
                            case StorageType.Integer:
                            case StorageType.Double: set = p.SetValueString(c.Text); break;
                            // ElementId and None storage are not supported: skipped.
                        }
                    }
                    catch (Autodesk.Revit.Exceptions.InvalidOperationException) { set = false; }

                    if (set) ok++;
                    else { skipped++; problems.Add(c.UniqueId + ": could not set " + c.ParameterName); }
                }

                if (commit) t.Commit(); else t.RollBack();
            }

            return (commit ? "Changed " : "Would change ") + ok + ", unchanged " + same + ", skipped " + skipped
                + (problems.Count > 0 ? "\n" + string.Join("\n", problems) : "");
        }
    }
}
