using System;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using DiscordAutoposter.ViewModels;

namespace DiscordAutoposter
{
    public class ViewLocator : IDataTemplate
    {
        public Control Build(object data)
        {
            string name = data.GetType().FullName!.Replace("ViewModels", "Views").Replace("ViewModel", "View");
            Type type = Type.GetType(name);

            if (type != null)
            {
                return (Control)Activator.CreateInstance(type)!;
            }

            return new TextBlock { Text = "Not Found: " + name };
        }

        public bool Match(object data)
        {
            return data is ViewModelBase;
        }
    }
}
