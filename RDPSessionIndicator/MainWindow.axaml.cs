using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform;
using Microsoft.Win32;
using RDPSessionIndicator.Utils;
using RDPSessionIndicator.Utils.MacOS;

namespace RDPSessionIndicator;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        if (Design.IsDesignMode)
            return;

        if (OperatingSystem.IsWindows())
        {
            SystemEvents.SessionSwitch += (sender, e) => { UpdatePosition(); };
        }

        // Fires when the display changes, e.g. the RDP client window is resized
        Screens.Changed += (sender, e) => { UpdatePosition(); };

        this.PointerPressed += DisplayIdentifyWindow_PointerPressed;
        this.Opened += DisplayIdentifyWindow_Opened;

        MacWindowLevel.RaiseAboveDock(this);
    }

    private void DisplayIdentifyWindow_Opened(object? sender, EventArgs e)
    {
        UpdatePosition();
        ApplyWindowStyles();
    }

    private void DisplayIdentifyWindow_PointerPressed(object? sender, Avalonia.Input.PointerPressedEventArgs e)
    {
        Close();
    }

    private CancellationTokenSource? _resizeDebounceCts;

    private void UpdatePosition()
    {
        var isRemoteSession = Win32.IsRemoteSession();
        Opacity = isRemoteSession ? 1 : 0;

        if (!isRemoteSession)
            return;

        // Cancel any previous pending resize
        _resizeDebounceCts?.Cancel();
        _resizeDebounceCts = new CancellationTokenSource();
        var token = _resizeDebounceCts.Token;

        // Wait 300ms for RDP to finish resizing
        Avalonia.Threading.Dispatcher.UIThread.Post(async () =>
        {
            try
            {
                await Task.Delay(300, token); // async wait, non-blocking
            }
            catch (TaskCanceledException)
            {
                return; // a newer resize event arrived
            }

            // Now apply the final size
            var screen = Screens.ScreenFromVisual(this) ?? Screens.Primary;

            this.Height = screen.Bounds.Height / screen.Scaling;
            this.Width = screen.Bounds.Width / screen.Scaling;
            this.Position = screen.Bounds.Position;

        }, Avalonia.Threading.DispatcherPriority.Background);
    }

    void ApplyWindowStyles()
    {
        if (OperatingSystem.IsWindows())
        {
            IntPtr? handle = this.TryGetPlatformHandle()?.Handle;
            if (handle == null)
                return;

            var style = Win32.GetWindowLong((IntPtr)handle, Win32.GWL_EX_STYLE);
            Win32.SetWindowLong((IntPtr)handle, Win32.GWL_EX_STYLE,
                style | Win32.WS_EX_LAYERED | Win32.WS_EX_TRANSPARENT);
            Win32.SetLayeredWindowAttributes((IntPtr)handle, 0, 255, 0x2);
        }
        else if (OperatingSystem.IsMacOS())
        {
            MacClickThrough.SetClickThrough(this, true);
        }
    }

}