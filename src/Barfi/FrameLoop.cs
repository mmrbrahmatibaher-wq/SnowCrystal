using System;
using System.Threading;
using System.Windows.Threading;
using static Barfi.Native;

namespace Barfi;

/// <summary>Paces frames on a background thread (high-resolution waitable timer) and runs them on the UI thread.
/// Only one frame is in flight at a time, so a slow frame never queues up work.</summary>
internal sealed class FrameLoop : IDisposable
{
    readonly Dispatcher _ui;
    readonly Action _tick;
    readonly Func<bool> _wanted;
    readonly Thread _thread;
    readonly AutoResetEvent _wake = new(false);
    volatile bool _running = true;
    int _pending;
    long _pendingSince;
    public volatile int Fps = 60;

    public FrameLoop(Dispatcher ui, Func<bool> wanted, Action tick)
    {
        _ui = ui; _tick = tick; _wanted = wanted;
        _thread = new Thread(Run) { IsBackground = true, Name = "Snow Crystal frame pacer", Priority = ThreadPriority.AboveNormal };
        _thread.Start();
    }

    public void Wake() => _wake.Set();

    void Run()
    {
        IntPtr timer = IntPtr.Zero;
        try { timer = CreateWaitableTimerExW(IntPtr.Zero, null, 0x2 /*HIGH_RESOLUTION*/, 0x1F0003); } catch { }
        bool coarse = timer == IntPtr.Zero;
        if (coarse) timeBeginPeriod(1);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        double next = 0;
        try
        {
            while (_running)
            {
                bool want;
                try { want = _wanted(); } catch { want = false; }
                if (!want) { _wake.WaitOne(200); next = sw.Elapsed.TotalMilliseconds; continue; }
                double interval = 1000.0 / Math.Max(10, Fps);
                double now = sw.Elapsed.TotalMilliseconds;
                double wait = next - now;
                if (wait > 0.3)
                {
                    if (!coarse)
                    {
                        long due = -(long)(wait * 10000);
                        SetWaitableTimer(timer, ref due, 0, IntPtr.Zero, IntPtr.Zero, false);
                        WaitForSingleObject(timer, 1000);
                    }
                    else Thread.Sleep(Math.Max(1, (int)wait));
                    continue;
                }
                next = Math.Max(next + interval, now + interval * 0.5);
                if (Volatile.Read(ref _pending) == 1 && sw.ElapsedMilliseconds - Interlocked.Read(ref _pendingSince) > 3000)
                {
                    // watchdog: the queued frame was dropped (dispatcher shutdown/restart, modal loop...). Re-arm.
                    Interlocked.Exchange(ref _pending, 0);
                    try { Log.Write("frame watchdog: re-armed"); } catch { }
                }
                if (Interlocked.CompareExchange(ref _pending, 1, 0) == 0)
                {
                    Interlocked.Exchange(ref _pendingSince, sw.ElapsedMilliseconds);
                    _ui.BeginInvoke(DispatcherPriority.Render, new Action(() =>
                    {
                        try { _tick(); }
                        catch (Exception e) { try { Log.Write("frame: " + e); } catch { } }
                        finally { Interlocked.Exchange(ref _pending, 0); }
                    }));
                }
            }
        }
        finally
        {
            if (coarse) timeEndPeriod(1); else CloseHandle(timer);
        }
    }

    public void Dispose() { _running = false; _wake.Set(); }
}
