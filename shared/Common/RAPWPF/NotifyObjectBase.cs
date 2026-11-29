using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace RAPWPF
{
   public class NotifyObjectBase : INotifyPropertyChanged
   {
      public event PropertyChangedEventHandler PropertyChanged;
      protected void OnPropertyChanged(string propertyName)
      {
         if (this.PropertyChanged != null)
         {
            this.PropertyChanged.Invoke(this, new PropertyChangedEventArgs(propertyName));
         }
      }

      protected bool SetProperty<T>(string propertyName, T newValue) where T : class
      {
         PropertyInfo pi = this.GetType().GetProperty(propertyName);
         if (pi == null || pi.CanWrite == false)
         {
            return false;
         }
         Type pt = pi.PropertyType;
         if (pt != typeof(T))
         {
            return false;
         }
         object oldValue = pi.GetValue(this);
         if (oldValue == null || oldValue != newValue)
         {
            pi.SetValue(this, newValue);
            OnPropertyChanged(propertyName);

            return true;
         }
         return false;
      }
   }
}
