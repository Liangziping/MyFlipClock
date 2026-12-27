using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace FlipClockApp
{
    /// <summary>调整位置模式的全屏变暗层。</summary>
    public class AdjustDimWindow : Window
    {
        public Border Root;

        public AdjustDimWindow(Rect bounds)
        {
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            ShowActivated = false;
            Topmost = true;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = bounds.X;
            Top = bounds.Y;
            Width = bounds.Width;
            Height = bounds.Height;
            Title = "FlipClock 调整位置";
            FontFamily = Ui.Family;
            Ui.Polish(this);
            Ui.HideFromAltTab(this);

            Root = new Border();
            Root.Background = Brushes.Black;
            Content = Root;
        }
    }

    /// <summary>调整位置模式的底部确认浮条。</summary>
    public class AdjustBarWindow : Window
    {
        private readonly Action confirm;
        private readonly Action cancel;

        public AdjustBarWindow(UiPalette p, Action confirm, Action cancel)
        {
            this.confirm = confirm;
            this.cancel = cancel;

            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            Topmost = true;
            SizeToContent = SizeToContent.WidthAndHeight;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Title = "FlipClock 调整位置";
            FontFamily = Ui.Family;
            Ui.Polish(this);
            Ui.HideFromAltTab(this);

            Border shell = new Border();
            shell.Margin = new Thickness(22);
            shell.CornerRadius = new CornerRadius(16);
            shell.Background = Ui.B(p.Surface);
            shell.BorderBrush = Ui.B(p.Stroke);
            shell.BorderThickness = new Thickness(1);
            shell.Effect = Ui.Shadow();
            shell.Padding = new Thickness(18, 12, 14, 12);
            shell.SizeChanged += delegate
            {
                if (shell.ActualWidth > 1 && shell.ActualHeight > 1)
                    shell.Clip = Squircle.Rect(new Rect(0, 0, shell.ActualWidth, shell.ActualHeight), 16);
            };

            StackPanel row = new StackPanel();
            row.Orientation = Orientation.Horizontal;
            row.VerticalAlignment = VerticalAlignment.Center;

            TextBlock label = Ui.Text("拖动时钟到想要的位置", 13, p.Text, true);
            label.VerticalAlignment = VerticalAlignment.Center;
            label.Margin = new Thickness(0, 0, 14, 0);
            row.Children.Add(label);

            Button cancelBtn = Ui.MakeButton("取消 (Esc)", p, "ghost", 13);
            cancelBtn.Margin = new Thickness(0, 0, 6, 0);
            cancelBtn.Click += delegate { if (cancel != null) cancel(); };
            row.Children.Add(cancelBtn);

            Button okBtn = Ui.MakeButton("✓ 确认位置", p, "primary", 13);
            okBtn.Click += delegate { if (confirm != null) confirm(); };
            row.Children.Add(okBtn);

            shell.Child = row;
            Content = shell;

            PreviewKeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Escape) { if (cancel != null) cancel(); e.Handled = true; }
                else if (e.Key == Key.Enter) { if (confirm != null) confirm(); e.Handled = true; }
            };

            Loaded += delegate
            {
                UIElement c = Content as UIElement;
                if (c == null) return;
                if (c.RenderTransform == null || c.RenderTransform == Transform.Identity)
                    c.RenderTransform = new TranslateTransform(0, 0);
                TranslateTransform tt = c.RenderTransform as TranslateTransform;
                if (tt != null) Ui.AnimateDoubleY(tt, 10, 0, 160, 60);
                Ui.AnimateOpacity(c, 0, 1, 160, 60);
            };
        }

        /// <summary>把确认条重新压到最上面（时钟被激活/被重新置顶后调用）。</summary>
        public void RaiseAbove()
        {
            try
            {
                IntPtr h = new System.Windows.Interop.WindowInteropHelper(this).Handle;
                if (h != IntPtr.Zero) Native.SetWindowTopmost(h, true);
            }
            catch { }
        }
    }
}
