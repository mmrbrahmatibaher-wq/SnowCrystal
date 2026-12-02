using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Barfi.Core.Gfx;
using static Barfi.Native;

namespace Barfi;

/// <summary>Small click-through pill at the top of the screen while shovel mode is active.</summary>
internal sealed class ShovelHint : Window
{
    public ShovelHint(string text = "Click or drag to shovel · Esc to finish")
    {
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
        Topmost = true; ShowInTaskbar = false; ShowActivated = false; SizeToContent = SizeToContent.WidthAndHeight;
        ResizeMode = ResizeMode.NoResize; Focusable = false; IsHitTestVisible = false;
        var stack = new StackPanel { Margin = new Thickness(22, 10, 22, 12) };
        stack.Children.Add(new TextBlock
        {
            Text = text, Foreground = Brushes.White,
            FontSize = 15, HorizontalAlignment = HorizontalAlignment.Center, 
        });
        Content = new Border
        {
            CornerRadius = new CornerRadius(18), Background = new SolidColorBrush(Color.FromArgb(215, 18, 26, 52)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(120, 255, 255, 255)), BorderThickness = new Thickness(1), Child = stack,
        };
        SourceInitialized += (_, _) =>
        {
            var h = new WindowInteropHelper(this).Handle;
            SetWindowLongPtr(h, GWL_EXSTYLE, (IntPtr)(ExStyle(h) | WS_EX_TRANSPARENT | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW | WS_EX_LAYERED));
        };
    }

    /// <summary>Shows centred near the top of the given work area (physical pixels).</summary>
    public void ShowAt(IntRect work)
    {
        Show();
        UpdateLayout();
        var src = PresentationSource.FromVisual(this);
        double sx = src?.CompositionTarget?.TransformToDevice.M11 ?? 1, sy = src?.CompositionTarget?.TransformToDevice.M22 ?? 1;
        Left = (work.X + work.W / 2.0) / sx - ActualWidth / 2;
        Top = (work.Y + 70 * sy) / sy;
        var h = new WindowInteropHelper(this).Handle;
        SetWindowPos(h, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
    }
}
