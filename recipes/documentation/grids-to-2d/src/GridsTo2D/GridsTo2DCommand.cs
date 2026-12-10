using System.Linq;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace GridsTo2D
{
    /// <summary>
    /// Switches both ends of every grid in the ACTIVE view from 3D (model) extents to 2D (view-specific) extents.
    /// Changes the model, so it uses one named transaction.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    public class GridsTo2DCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            Document doc = commandData.Application.ActiveUIDocument.Document;
            View view = doc.ActiveView;

            // We could not confirm from Autodesk's pages how the API treats 3D views, so they are skipped.
            if (view is View3D)
            {
                TaskDialog.Show("Grids to 2D", "Open a plan, section or elevation view first.");
                return Result.Cancelled;
            }

            var grids = new FilteredElementCollector(doc).OfClass(typeof(Grid)).Cast<Grid>().ToList();
            int changed = 0, skipped = 0;

            using (var transaction = new Transaction(doc, "Grids to 2D in active view"))
            {
                transaction.Start();
                foreach (Grid grid in grids)
                {
                    // CanBeVisibleInView checks orientation only; it does not detect hidden elements.
                    if (!grid.CanBeVisibleInView(view))
                    {
                        skipped++;
                        continue;
                    }

                    foreach (DatumEnds end in new[] { DatumEnds.End0, DatumEnds.End1 })
                    {
                        try
                        {
                            if (grid.GetDatumExtentTypeInView(end, view) == DatumExtentType.Model)
                            {
                                grid.SetDatumExtentType(end, view, DatumExtentType.ViewSpecific);
                                changed++;
                            }
                        }
                        catch (Autodesk.Revit.Exceptions.ArgumentException)
                        {
                            skipped++;
                        }
                    }
                }
                transaction.Commit();
            }

            TaskDialog.Show("Grids to 2D", changed + " grid end(s) changed, " + skipped + " skipped.");
            return Result.Succeeded;
        }
    }
}
