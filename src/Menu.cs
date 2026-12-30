using System;
using System.Collections.Generic;
using System.Windows.Controls;
using Forms = System.Windows.Forms;

namespace ClaudeMeter
{
    sealed class Entry
    {
        public string Text;
        public Action Run;
        public Func<bool> Ticked;

        public Entry(string text, Action run, Func<bool> ticked)
        {
            Text = text;
            Run = run;
            Ticked = ticked;
        }
    }

    static class Menu
    {
        public static ContextMenu ForBubble(IEnumerable<Entry> entries)
        {
            var menu = new ContextMenu();
            foreach (Entry entry in entries)
            {
                if (entry == null)
                {
                    menu.Items.Add(new Separator());
                    continue;
                }
                Entry current = entry;
                var item = new MenuItem { Header = current.Text };
                item.Click += (sender, e) => current.Run();
                if (current.Ticked != null) menu.Opened += (sender, e) => item.IsChecked = current.Ticked();
                menu.Items.Add(item);
            }
            return menu;
        }

        public static Forms.ContextMenu ForTray(IEnumerable<Entry> entries)
        {
            var menu = new Forms.ContextMenu();
            foreach (Entry entry in entries)
            {
                if (entry == null)
                {
                    menu.MenuItems.Add("-");
                    continue;
                }
                Entry current = entry;
                var item = new Forms.MenuItem(current.Text, (sender, e) => current.Run());
                if (current.Ticked != null) menu.Popup += (sender, e) => item.Checked = current.Ticked();
                menu.MenuItems.Add(item);
            }
            return menu;
        }
    }
}
