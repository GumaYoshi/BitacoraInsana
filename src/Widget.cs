using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Xml.Serialization;

namespace Bitacora
{
    public class Entry
    {
        public string Title { get; set; }
        public string Description { get; set; }
        public string Category { get; set; }
        public string Status { get; set; }
        [XmlIgnore]
        public string Accent
        {
            get { return new[] { "#C84C56", "#5262C7", "#B56A17", "#128171" }[Board.Categories.IndexOf(Category)]; }
        }
        [XmlIgnore]
        public string StatusColor
        {
            get
            {
                switch (Status)
                {
                    case "En curso": return "#3857C3";
                    case "En espera": return "#986019";
                    case "Entregado": return "#7945A0";
                    case "Finalizado": return "#147963";
                    default: return "#58657B";
                }
            }
        }
    }

    public class Data
    {
        public List<Entry> Items = new List<Entry>();
        public List<string> Custom = new List<string>();
        public bool Pinned = true;
        public bool HideFinished = true;
    }

    class Store
    {
        readonly string file;
        readonly XmlSerializer serializer = new XmlSerializer(typeof(Data));

        public Store(string directory)
        {
            Directory.CreateDirectory(directory);
            file = Path.Combine(directory, "tareas.xml");
        }

        public Data Read()
        {
            if (!File.Exists(file)) return new Data();
            using (var input = File.OpenRead(file))
                return (Data)serializer.Deserialize(input);
        }

        public void Save(Data data)
        {
            string temp = file + ".tmp";
            using (var output = File.Create(temp))
            {
                serializer.Serialize(output, data);
                output.Flush(true);
            }
            if (File.Exists(file)) File.Replace(temp, file, file + ".bak");
            else File.Move(temp, file);
        }
    }

    class Board
    {
        public static readonly List<string> Categories = new List<string>
            { "Incidencia", "Desarrollo nuevo", "Fix", "Personal" };
        static readonly string[] DefaultStates =
            { "Recibido", "En curso", "En espera", "Entregado", "Finalizado" };

        readonly Store store;
        Data data;
        readonly Window window;
        readonly TextBox title, search;
        readonly ComboBox category, filterCategory, filterState;
        readonly CheckBox hide;
        readonly Button pin, undo;
        readonly ListBox list;
        Entry removed;
        int removedIndex;
        bool refreshing;

        static Window View(string name)
        {
            using (var stream = typeof(Board).Assembly.GetManifestResourceStream(name))
                return (Window)XamlReader.Load(stream);
        }

        T Find<T>(string name) where T : class
        {
            return (T)window.FindName(name);
        }

        public Board(string folder)
        {
            store = new Store(folder);
            data = store.Read();
            window = View("Board");
            using (var stream = typeof(Board).Assembly.GetManifestResourceStream("Logo"))
            {
                var logo = BitmapFrame.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                window.Icon = logo;
                Find<Image>("Logo").Source = logo;
            }
            new Placement(window, folder);
            title = Find<TextBox>("Quick");
            search = Find<TextBox>("Search");
            category = Find<ComboBox>("Category");
            filterCategory = Find<ComboBox>("FilterCategory");
            filterState = Find<ComboBox>("FilterState");
            hide = Find<CheckBox>("Hide");
            pin = Find<Button>("Pin");
            undo = Find<Button>("Undo");
            list = Find<ListBox>("Tasks");

            category.ItemsSource = Categories;
            category.SelectedIndex = 0;
            filterCategory.ItemsSource = new[] { "Todas" }.Concat(Categories);
            filterCategory.SelectedIndex = 0;
            UpdateStates();
            hide.IsChecked = data.HideFinished;
            SetPin();
            Find<Border>("Header").MouseLeftButtonDown += (s,e) =>
            {
                if (e.LeftButton == MouseButtonState.Pressed) window.DragMove();
            };
            Find<Button>("Minimize").Click += (s,e) => window.WindowState = WindowState.Minimized;
            Find<Button>("Exit").Click += (s,e) => window.Close();
            pin.Click += (s,e) =>
            {
                data.Pinned = !data.Pinned;
                Commit();
                SetPin();
            };
            Find<Button>("Add").Click += (s,e) => Add();
            Find<Button>("Details").Click += (s,e) => Edit(null);
            Find<Button>("States").Click += (s,e) => AddState();
            undo.Click += (s,e) => Restore();
            hide.Click += (s,e) =>
            {
                data.HideFinished = hide.IsChecked == true;
                Commit();
                Refresh();
            };
            search.TextChanged += (s,e) => Refresh();
            filterCategory.SelectionChanged += (s,e) => Refresh();
            filterState.SelectionChanged += (s,e) => Refresh();
            title.KeyDown += (s,e) => { if (e.Key == Key.Enter) Add(); };
            window.PreviewKeyDown += (s,e) =>
            {
                if (Keyboard.Modifiers != ModifierKeys.Control) return;
                if (e.Key == Key.N) title.Focus();
                else if (e.Key == Key.F) search.Focus();
                else if (e.Key == Key.Z && !(Keyboard.FocusedElement is TextBox)) Restore();
                else return;
                e.Handled = true;
            };
            list.AddHandler(Button.ClickEvent, new RoutedEventHandler(TaskClick));
            list.AddHandler(ComboBox.SelectionChangedEvent, new SelectionChangedEventHandler(ChangeState));
            window.Loaded += (s,e) => title.Focus();
            Refresh();
        }

        public Window Window { get { return window; } }

        void SetPin()
        {
            window.Topmost = data.Pinned;
            pin.Foreground = (Brush)new BrushConverter().ConvertFrom(data.Pinned ? "#6355CF" : "#66728A");
            pin.ToolTip = data.Pinned ? "Siempre visible · Desactivar" : "Mantener siempre visible";
        }

        void UpdateStates()
        {
            refreshing = true;
            var selected = filterState.SelectedItem;
            var states = DefaultStates.Concat(data.Custom).ToList();
            window.Resources["StatesList"] = states;
            filterState.ItemsSource = new[] { "Todos" }.Concat(states);
            filterState.SelectedItem = selected ?? "Todos";
            refreshing = false;
        }

        bool Commit()
        {
            try
            {
                store.Save(data);
                return true;
            }
            catch (Exception error)
            {
                data = store.Read();
                removed = null;
                hide.IsChecked = data.HideFinished;
                UpdateStates();
                Refresh();
                MessageBox.Show(window, "No se pudo guardar el cambio.\n" + error.Message,
                    "BitacoraInsana", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        void Refresh()
        {
            if (refreshing) return;
            refreshing = true;
            string query = search.Text.Trim();
            string state = filterState.SelectedItem as string;
            string type = filterCategory.SelectedItem as string;
            bool all = filterState.SelectedIndex <= 0;
            hide.IsEnabled = all;
            var visible = data.Items.Where(item =>
                (filterCategory.SelectedIndex <= 0 || type == item.Category) &&
                (all ? !data.HideFinished || item.Status != "Finalizado" : state == item.Status) &&
                (item.Title.IndexOf(query, StringComparison.CurrentCultureIgnoreCase) >= 0 ||
                 item.Description.IndexOf(query, StringComparison.CurrentCultureIgnoreCase) >= 0)).ToList();
            var scroll = FindScroll(list);
            double offset = scroll == null ? 0 : scroll.VerticalOffset;
            list.ItemsSource = visible;
            if (scroll != null) scroll.ScrollToVerticalOffset(offset);
            var empty = Find<TextBlock>("Empty");
            empty.Text = data.Items.Count == 0 ? "Escribe tu primera tarea arriba" : "No hay tareas con estos filtros";
            empty.Visibility = visible.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            Find<TextBlock>("Count").Text = visible.Count + (visible.Count == 1 ? " tarea" : " tareas");
            undo.Visibility = removed == null ? Visibility.Collapsed : Visibility.Visible;
            refreshing = false;
        }

        static ScrollViewer FindScroll(ListBox box)
        {
            return box.Template == null ? null : box.Template.FindName("Scroller", box) as ScrollViewer;
        }

        void Add()
        {
            if (string.IsNullOrWhiteSpace(title.Text))
            {
                title.Focus();
                return;
            }
            Insert(new Entry { Title = title.Text.Trim(), Description = "",
                Category = (string)category.SelectedItem, Status = "Recibido" });
        }

        void Insert(Entry item)
        {
            data.Items.Insert(0, item);
            if (!Commit()) return;
            title.Clear();
            title.Focus();
            search.Clear();
            filterCategory.SelectedIndex = 0;
            filterState.SelectedIndex = item.Status == "Finalizado" ? 5 : 0;
            Refresh();
            list.ScrollIntoView(item);
        }

        void TaskClick(object sender, RoutedEventArgs args)
        {
            var button = args.OriginalSource as Button;
            if (button == null) return;
            var item = button.DataContext as Entry;
            if (item == null) return;
            if (Equals(button.Tag, "edit")) Edit(item);
            if (Equals(button.Tag, "delete"))
            {
                removedIndex = data.Items.IndexOf(item);
                removed = item;
                data.Items.Remove(item);
                Commit();
                Refresh();
            }
        }

        void Restore()
        {
            if (removed == null) return;
            data.Items.Insert(removedIndex, removed);
            removed = null;
            Commit();
            Refresh();
        }

        void ChangeState(object sender, SelectionChangedEventArgs args)
        {
            var combo = args.OriginalSource as ComboBox;
            if (refreshing || combo == null || combo.SelectedItem == null) return;
            var item = combo.DataContext as Entry;
            if (item == null || item.Status == (string)combo.SelectedItem) return;
            item.Status = (string)combo.SelectedItem;
            Commit();
            Refresh();
        }

        Window Dialog(string view)
        {
            var dialog = View(view);
            dialog.Owner = window;
            dialog.Topmost = window.Topmost;
            return dialog;
        }

        void Edit(Entry original)
        {
            var editor = Dialog("Editor");
            var name = (TextBox)editor.FindName("NameBox");
            var note = (TextBox)editor.FindName("Note");
            var type = (ComboBox)editor.FindName("TypeBox");
            var state = (ComboBox)editor.FindName("StateBox");
            type.ItemsSource = Categories;
            state.ItemsSource = (List<string>)window.Resources["StatesList"];
            name.Text = original == null ? title.Text : original.Title;
            note.Text = original == null ? "" : original.Description;
            type.SelectedItem = original == null ? category.SelectedItem : original.Category;
            state.SelectedItem = original == null ? "Recibido" : original.Status;
            editor.Title = original == null ? "Nueva tarea" : "Editar tarea";
            editor.Loaded += (s,e) => name.Focus();
            ((Button)editor.FindName("Save")).Click += (s,e) =>
            {
                if (string.IsNullOrWhiteSpace(name.Text)) name.Focus();
                else editor.DialogResult = true;
            };
            if (editor.ShowDialog() != true) return;
            var item = new Entry { Title = name.Text.Trim(), Description = note.Text.Trim(),
                Category = (string)type.SelectedItem, Status = (string)state.SelectedItem };
            if (original == null) Insert(item);
            else
            {
                data.Items[data.Items.IndexOf(original)] = item;
                Commit();
                Refresh();
            }
        }

        void AddState()
        {
            var dialog = Dialog("State");
            var name = (TextBox)dialog.FindName("NameBox");
            var message = (TextBlock)dialog.FindName("Message");
            dialog.Loaded += (s,e) => name.Focus();
            ((Button)dialog.FindName("Save")).Click += (s,e) =>
            {
                var value = name.Text.Trim();
                if (value.Length == 0) message.Text = "Escribe un nombre.";
                else if (DefaultStates.Concat(data.Custom).Contains(value, StringComparer.CurrentCultureIgnoreCase))
                    message.Text = "Ya existe un estado con ese nombre.";
                else dialog.DialogResult = true;
            };
            if (dialog.ShowDialog() != true) return;
            data.Custom.Add(name.Text.Trim());
            if (Commit()) UpdateStates();
            Refresh();
        }
    }

    class Program
    {
        [STAThread]
        public static void Main()
        {
            bool first;
            using (var mutex = new Mutex(true, @"Local\BitacoraTareas", out first))
            {
                if (!first)
                {
                    MessageBox.Show("BitacoraInsana ya está abierta. Puedes volver a ella desde la barra de tareas.", "BitacoraInsana");
                    return;
                }
                try
                {
                    var app = new Application();
                    var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Bitacora");
                    app.Run(new Board(folder).Window);
                }
                catch (Exception error)
                {
                    MessageBox.Show("No se pudo abrir BitacoraInsana.\n" + error.Message, "BitacoraInsana");
                }
            }
        }
    }
}
