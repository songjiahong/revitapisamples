using Autodesk.Revit.DB;

namespace ParametersCsv.Addin
{
    /// <summary>Change these to the category and parameters you want to round-trip.</summary>
    internal static class Settings
    {
        public const BuiltInCategory Category = BuiltInCategory.OST_Doors;
        public static readonly string[] ParameterNames = { "Mark", "Comments" };  // localized names as your Revit shows them
    }
}
