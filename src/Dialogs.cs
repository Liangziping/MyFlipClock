using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace FlipClockApp
{
    /// <summary>Rounded, theme-aware replacements for MessageBox.</summary>
    public static class Dialogs
    {
        public static bool Confirm(Window owner, string title, string message, string okText, string cancelText)
        {
            return Run(owner, title, message, okText, cancelText, true);
        }

        public static bool Confirm(Window owner, string title, string message)
        {
            return Run(owner, title, message, "确定", "取消", true);
        }

        public static void Info(Window owner, string title, string message)
        {
            Run(owner, title, message, "好", null, false);
        }

        private static bool Run(Window owner, string title, string message, string okText, string cancelText, bool cancel)
        {
            UiPalette p = UiPalette.From(Settings.Current);
            bool result = false;

            Window w = new Window();
            w.WindowStyle = WindowStyle.None;
            w.AllowsTransparency = true;
            w.Background = Brushes.Transparent;
            w.ResizeMode = ResizeMode.NoResize;
            w.SizeToContent = SizeToContent.WidthAndHeight;
            w.ShowInTaskbar = false;
            w.WindowStartupLocation = (owner != null && owner.IsVisible) ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen;
            w.Owner = (owner != null && owner.IsVisible) ? owner : null;
            w.Title = title;
            Ui.Polish(w);
            Ui.HideFromAltTab(w);

            Border shell = new Border();
            shell.Margin = new Thickness(26);
            shell.CornerRadius = new CornerRadius(18);
            shell.Background = Ui.B(p.Surface);
            shell.BorderBrush = Ui.B(p.Stroke);
            shell.BorderThickness = new Thickness(1);
            shell.Effect = Ui.Shadow();
            shell.Padding = new Thickness(24, 20, 24, 18);

            StackPanel root = new StackPanel();
            root.Width = 360;
            TextBlock t = Ui.Text(title, 15, p.Text, true);
            root.Children.Add(t);
            TextBlock m = Ui.Text(message, 13, p.Muted, false);
            m.TextWrapping = TextWrapping.Wrap;
            m.Margin = new Thickness(0, 10, 0, 18);
            m.LineHeight = 20;
            root.Children.Add(m);

            StackPanel buttons = Ui.Row();
            buttons.HorizontalAlignment = HorizontalAlignment.Right;

            if (cancel)
            {
                Button cancelBtn = Ui.MakeButton(cancelText ?? "取消", p, "ghost", 13);
                cancelBtn.IsCancel = true;
                cancelBtn.Margin = new Thickness(0, 0, 8, 0);
                cancelBtn.Click += delegate { result = false; w.Close(); };
                buttons.Children.Add(cancelBtn);
            }
            Button okBtn = Ui.MakeButton(okText, p, "primary", 13);
            okBtn.IsDefault = true;
            okBtn.IsCancel = !cancel;
            okBtn.Click += delegate { result = true; w.Close(); };
            buttons.Children.Add(okBtn);
            root.Children.Add(buttons);

            shell.Child = root;
            w.Content = shell;

            shell.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (e.ButtonState == MouseButtonState.Pressed) try { w.DragMove(); } catch { }
            };

            w.ShowDialog();
            return result;
        }
    }
}
