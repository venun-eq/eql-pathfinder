using EqlPathfinder.Engine.Live;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.App;

// docs/specs/kunark-owned-choice.md: the PC's answer to "do you own Kunark?", from Settings and Home's question.
public partial class App
{
    private Task? _readTask;        // the read RebuildThenStartAsync runs, so a new answer waits for its end
    private bool _remaking;         // a remake is waiting or running; an answer meanwhile is taken in its next round
    private bool _answerAgain;

    /// <summary>The PC's list of caps from every character's dings and the saved choice, put where every service reads it (<c>_options</c>). Run when a choice is saved and when a read ends.</summary>
    private void ReapplyOwnership() => _options.Expansions = TrackerService.OwnershipNow(_service, _store!, _settings.OwnedExpansions);

    /// <summary>A choice from Settings or Home: saved, taken as the answer, and the logs read again when it changes the caps the history was read with.</summary>
    internal void SetKunarkChoice(string word)
    {
        if (Ownership.Choose(_settings.OwnedExpansions, Expansions.All[1].Name, word) is not { } next) return;
        _settings.OwnedExpansions = next;
        _settings.Save();
        ReapplyOwnership();
        if (_service?.NeedsRebuild == true || _remaking) { _options.AnswerReading = true; _ = RemakeForAnswerAsync(); }
        _main?.Refresh();
    }

    /// <summary>
    /// The service remade as a character switch makes it, after any read in progress, so it reads with the answer now. An answer that
    /// changes meanwhile is taken in another round; the read's flag stays on until none is left.
    /// </summary>
    private async Task RemakeForAnswerAsync()
    {
        if (_remaking) { _answerAgain = true; return; }
        _remaking = true;
        try
        {
            do
            {
                _answerAgain = false;
                if (_readTask is { } read) try { await read; } catch (Exception) { /* its own caller has the outcome */ }
                ReapplyOwnership();
                if (_service is not { NeedsRebuild: true } old) { _options.AnswerReading = false; break; }
                StopMeter();
                old.Dispose();
                _service = null;
                if (TryResume() is { } again) StartTracking(again);   // reads again at once, as after an update
                else { _options.AnswerReading = false; break; }
            } while (_answerAgain);
        }
        catch (Exception ex)
        {
            AppSettings.LogError("remaking for the Kunark answer", ex);
            _options.AnswerReading = false;   // the line goes: the answer is worked out again at the next start
            _main?.Refresh();
        }
        finally { _remaking = false; }
    }

    /// <summary>
    /// A read ended (<see cref="RebuildThenStartAsync"/>): the answer is taken again, since the read may have found a proof that changes it,
    /// and a read closed part way leaves ding rows half there. Reads once more when the list differs; otherwise the page's line goes.
    /// </summary>
    private void AnswerAfterRead(TrackerService svc)
    {
        if (_service != svc) return;   // a newer service took over
        ReapplyOwnership();
        if (svc.NeedsRebuild) _ = RemakeForAnswerAsync();
        else _options.AnswerReading = false;
    }
}
