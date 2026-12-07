using EqlPathfinder.Engine.Live;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// Starts a tracker's loop and waits for what its first step publishes: the snapshot the overlay draws first, after the
/// step has taken the stored swaps and ticked the clock. A query asked straight after <see cref="TrackerService.Start"/>
/// can't stand in for it: a step answers its queries before its own work, so such a query lands before or after the
/// first step's work by thread timing, and the two answers differ (a stored swap not yet taken, a last visit not yet closed).
/// </summary>
internal static class TrackerFirstStep
{
    public static async Task<LiveSnapshot> StartAndFirstSnapshot(this TrackerService svc)
    {
        var first = new TaskCompletionSource<LiveSnapshot>(TaskCreationOptions.RunContinuationsAsynchronously);
        void Take(LiveSnapshot s) => first.TrySetResult(s);
        svc.SnapshotReady += Take;
        try
        {
            svc.Start();
            return await first.Task;
        }
        finally { svc.SnapshotReady -= Take; }
    }
}
