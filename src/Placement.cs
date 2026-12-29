using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Windows.Forms;

namespace Bitacora
{
    sealed class Placement
    {
        readonly Window window;
        readonly string file;
        readonly DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) };
        Rect saved;

        public Placement(Window window, string folder)
        {
            this.window = window;
            file = Path.Combine(folder, "ventana.txt");
            saved = Read();
            if (!saved.IsEmpty)
            {
                window.WindowStartupLocation = WindowStartupLocation.Manual;
                window.SourceInitialized += (s,e) => Restore();
            }
            window.Loaded += (s,e) =>
            {
                window.LocationChanged += (sender,args) => Schedule();
                window.SizeChanged += (sender,args) => Schedule();
            };
            window.StateChanged += (s,e) => Save();
            window.Closing += (s,e) => Save();
            timer.Tick += (s,e) => Save();
        }

        Rect Read()
        {
            try
            {
                if (!File.Exists(file)) return Rect.Empty;
                var bounds = Rect.Parse(File.ReadAllText(file));
                if (bounds.IsEmpty || bounds.Width < window.MinWidth || bounds.Height < window.MinHeight ||
                    !new[] { bounds.X, bounds.Y, bounds.Width, bounds.Height }.All(n => Math.Abs(n) < 100000))
                    return Rect.Empty;
                return bounds;
            }
            catch (IOException) { return Rect.Empty; }
            catch (UnauthorizedAccessException) { return Rect.Empty; }
            catch (FormatException) { return Rect.Empty; }
            catch (InvalidOperationException) { return Rect.Empty; }
            catch (ArgumentException) { return Rect.Empty; }
        }

        void Restore()
        {
            var matrix = PresentationSource.FromVisual(window).CompositionTarget.TransformFromDevice;
            var areas = Screen.AllScreens.Select(screen =>
            {
                var area = screen.WorkingArea;
                return new Rect(matrix.Transform(new Point(area.Left, area.Top)),
                                matrix.Transform(new Point(area.Right, area.Bottom)));
            }).ToList();
            var target = areas.FirstOrDefault(area => area.Contains(saved.TopLeft));
            if (target.Width == 0)
                target = areas.FirstOrDefault(area => area.IntersectsWith(saved));
            if (target.Width == 0)
                target = SystemParameters.WorkArea;
            window.Width = Math.Min(saved.Width, target.Width);
            window.Height = Math.Min(saved.Height, target.Height);
            window.Left = Math.Max(target.Left, Math.Min(saved.Left, target.Right - window.Width));
            window.Top = Math.Max(target.Top, Math.Min(saved.Top, target.Bottom - window.Height));
        }

        void Schedule()
        {
            if (window.WindowState != WindowState.Normal) return;
            timer.Stop();
            timer.Start();
        }

        void Save()
        {
            timer.Stop();
            var bounds = window.RestoreBounds;
            if (bounds.IsEmpty || bounds == saved) return;
            try
            {
                string temporary = file + ".tmp";
                File.WriteAllText(temporary, bounds.ToString(CultureInfo.InvariantCulture));
                if (File.Exists(file)) File.Replace(temporary, file, null);
                else File.Move(temporary, file);
                saved = bounds;
            }
            catch (IOException) { window.Title = "BitacoraInsana · No se pudo guardar la posición"; }
            catch (UnauthorizedAccessException) { window.Title = "BitacoraInsana · No se pudo guardar la posición"; }
        }
    }
}
