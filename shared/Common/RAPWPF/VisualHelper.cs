using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;

namespace RAPWPF
{
   public class VisualHelper
   {
      public static T FindAnchestor<T>(DependencyObject current) where T : DependencyObject
      {
         do
         {
            if (current is T)
            {
               return (T)current;
            }
            current = VisualTreeHelper.GetParent(current);
         }
         while (current != null);
         return null;
      }

      public static T GetHitItem<T>(Visual reference, Point pt) where T : DependencyObject
      {
         HitTestResult result = VisualTreeHelper.HitTest(reference, pt);
         if (result != null && result.VisualHit != null)
         {
            return FindAnchestor<T>(result.VisualHit);
         }
         return null;
      }
   }
}
