namespace SentinelCore.Desktop;

// DESK-14B: confirmation/selective-execution flow controller (no WPF). The
// window only renders this state machine; the renderer never supplies
// targets, paths or consent. Production opening always refuses today
// (TryOpenProduction is null without homologated provisioning and durable
// anti-rollback), so the production UI lands in Unavailable with an honest
// message and never shows a confirmation panel over a nonexistent session.
// There is no fallback and no fixture path here: tests inject an opener
// over disposable fixtures, production injects TryOpenProduction.
//
// Confirmation opacity: the CleanupConfirmation object lives only in a
// private field, is issued solely by the Confirm() gesture, is never
// displayed, serialized, logged or sent to the renderer, and is nulled on
// presentation, refusal or expiry. It is never cloned or re-issued with a
// fresh validity: Confirm() binds it to the remaining panel deadline, so
// waiting cannot extend it. Refusal, closing and timeout all mean "do not
// execute"; any outcome other than completion requires reprepare +
// reconfirm with a brand-new session (one-shot, DESK-14A).
internal enum CleanupFlowState
{
    Idle, Selected, Prepared, AwaitingConfirmation, Running,
    Completed, Blocked, Cancelled, Refused, Expired, Unavailable
}

// Closed internal descriptor of one visually selected candidate. Names are
// leaf names without paths, exactly as the review list already shows them.
internal sealed record CleanupSelectionItem(string Name, long Bytes, TemporaryScope Scope);

internal sealed record CleanupFlowResult(CleanupFlowState State, long ObservedBytes, long TotalBytes,
    CleanupTargetOutcome[] Outcomes, CleanupRunSummary Summary);

internal sealed class MaintenanceCleanupFlow : IDisposable
{
    internal const int MaxTargets = 32;
    internal const long MaxTotalBytes = 64L * 1024 * 1024;

    private readonly Func<IReadOnlyList<CleanupSelectionItem>, CancellationToken, MaintenanceCleanupSession?> opener;
    private readonly Func<MaintenancePolicyObservation?> refresh;
    private readonly Func<DateTimeOffset> clock;
    private readonly object gate = new();
    private CleanupSelectionItem[] selection = [];
    private MaintenanceCleanupSession? session;
    private CleanupConfirmation? confirmation;
    private DateTimeOffset confirmationDeadline;
    private bool confirmed;
    private bool running;
    private bool disposeRequested;
    private bool disposed;
    private int generation;
    private readonly ManualResetEventSlim runEnded = new(true);

    internal MaintenanceCleanupFlow(
        Func<IReadOnlyList<CleanupSelectionItem>, CancellationToken, MaintenanceCleanupSession?> opener,
        Func<MaintenancePolicyObservation?> refresh,
        Func<DateTimeOffset>? clock = null)
    {
        this.opener = opener;
        this.refresh = refresh;
        this.clock = clock ?? (() => DateTimeOffset.UtcNow);
    }

    // Production seam: machine authority (LocalMachine) never widens the
    // CurrentUser target scope, and without provisioned authority plus
    // durable anti-rollback the opening is refused, never substituted.
    internal static MaintenanceCleanupFlow CreateProduction() =>
        new((_, token) => MaintenanceCleanupSession.TryOpenProduction(token), () => null);

    internal CleanupFlowState State { get; private set; } = CleanupFlowState.Idle;
    internal bool IsDisposed { get { lock (gate) return disposed; } }
    internal bool IsRunning { get { lock (gate) return running; } }
    // Deterministic dispose outcome (14B follow-up): after Dispose during a
    // run, this waits for the single owner to finish and seal the flow.
    internal bool WaitForRunEnd(TimeSpan timeout) => runEnded.Wait(timeout);
    private CleanupFlowResult ResultLocked(CleanupFlowState state, CleanupTargetOutcome[] outcomes, bool defect = false)
    {
        var summary = CleanupRunSummary.Build(state, selection, outcomes, defect);
        return new(state, summary.ObservedBytes, summary.TotalBytes, outcomes, summary);
    }
    internal IReadOnlyList<CleanupSelectionItem> Selection => selection;
    internal int SelectionCount => selection.Length;
    internal long SelectionBytes => selection.Sum(i => i.Bytes);

    // Remaining confirmation window for the countdown display. Relative
    // only; the absolute expiry and every binding field stay opaque.
    internal TimeSpan ConfirmationRemaining =>
        State == CleanupFlowState.AwaitingConfirmation
            ? confirmationDeadline - clock() is var left && left > TimeSpan.Zero ? left : TimeSpan.Zero
            : TimeSpan.Zero;

    // Selection starts empty and is never pre-marked by the flow. Any
    // selection change invalidates preparation and pending confirmation.
    // Windows scope, duplicates, path-like names and limit violations are
    // rejected here, before any session exists.
    internal bool SetSelection(IReadOnlyList<CleanupSelectionItem> items)
    {
        lock (gate)
        {
            if (running || disposed) return false;
            DiscardSessionLocked();
            generation++;
            if (!ValidSelection(items))
            {
                selection = [];
                State = CleanupFlowState.Idle;
                return false;
            }
            selection = items.ToArray();
            State = selection.Length == 0 ? CleanupFlowState.Idle : CleanupFlowState.Selected;
            return true;
        }
    }

    private static bool ValidSelection(IReadOnlyList<CleanupSelectionItem> items)
    {
        if (items.Count > MaxTargets) return false;
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        long total = 0;
        foreach (var item in items)
        {
            if (item.Scope != TemporaryScope.CurrentUser || string.IsNullOrEmpty(item.Name) ||
                item.Name.Contains('/') || item.Name.Contains('\\') || item.Name is "." or ".." ||
                item.Bytes < 0 || item.Bytes > MaxTotalBytes - total || !names.Add(item.Name))
                return false;
            total += item.Bytes;
        }
        return true;
    }

    internal CleanupFlowState Prepare(CancellationToken token)
    {
        CleanupSelectionItem[] snapshot;
        int prepareGeneration;
        lock (gate)
        {
            if (disposed || running || State != CleanupFlowState.Selected) return State;
            snapshot = selection;
            prepareGeneration = generation;
        }
        MaintenanceCleanupSession? opened;
        try { opened = opener(snapshot, token); }
        catch (OperationCanceledException) { return Settle(CleanupFlowState.Cancelled); }
        catch (Exception) { return Settle(CleanupFlowState.Blocked); }
        lock (gate)
        {
            if (disposed || prepareGeneration != generation || State != CleanupFlowState.Selected)
            {
                opened?.Dispose();
                return State;
            }
            if (opened is null || opened.TargetCount != selection.Length || opened.TotalBytes != SelectionBytes)
            {
                opened?.Dispose();
                State = CleanupFlowState.Unavailable;
                return State;
            }
            session = opened;
            State = CleanupFlowState.Prepared;
            return State;
        }
    }

    // Opens the confirmation panel window. The deadline is fixed here; the
    // later Confirm() gesture cannot extend it.
    internal bool RequestConfirmation()
    {
        lock (gate)
        {
            if (disposed || running || State != CleanupFlowState.Prepared || session is null) return false;
            confirmationDeadline = clock() + MaintenanceCleanupSession.MaxConfirmationValidity;
            State = CleanupFlowState.AwaitingConfirmation;
            return true;
        }
    }

    // The only issuer of confirmation: the explicit UI gesture. Expired
    // panel means Expired and no execution; the confirmation object stays
    // private and opaque and is bound to the remaining deadline.
    internal bool Confirm()
    {
        lock (gate)
        {
            if (disposed || running || State != CleanupFlowState.AwaitingConfirmation || session is null || confirmed)
                return false;
            var remaining = confirmationDeadline - clock();
            if (remaining <= TimeSpan.Zero)
            {
                DiscardSessionLocked();
                State = CleanupFlowState.Expired;
                return false;
            }
            confirmation = session.Confirm(remaining);
            confirmed = true;
            return true;
        }
    }

    // Refusal, closing the panel/window and timeout share this path:
    // discard everything, execute nothing, require reprepare + reconfirm.
    internal CleanupFlowState Refuse()
    {
        lock (gate)
        {
            if (running) return State;
            if (State is CleanupFlowState.Prepared or CleanupFlowState.AwaitingConfirmation)
            {
                DiscardSessionLocked();
                generation++;
                State = CleanupFlowState.Refused;
            }
            return State;
        }
    }

    internal bool ExpireIfNeeded()
    {
        lock (gate)
        {
            if (running || confirmed || State != CleanupFlowState.AwaitingConfirmation) return false;
            if (clock() < confirmationDeadline) return false;
            DiscardSessionLocked();
            generation++;
            State = CleanupFlowState.Expired;
            return true;
        }
    }

    // Runs only the confirmed subset through the session's bound
    // re-observation. Every failure is structured into a closed state with
    // already-observed bytes preserved; exception details never surface.
    // The session is disposed here, once, after the run finishes — never
    // from a close click racing the task (DESK-14B dispose race).
    internal CleanupFlowResult RunConfirmed(Action<CleanupProgressSnapshot>? progress, CancellationToken token)
    {
        MaintenanceCleanupSession current;
        CleanupConfirmation presented;
        int runGeneration;
        lock (gate)
        {
            if (disposed || running || !confirmed || session is null || confirmation is null ||
                State != CleanupFlowState.AwaitingConfirmation)
                return ResultLocked(State,
                    Enumerable.Repeat(CleanupTargetOutcome.NotStarted, selection.Length).ToArray());
            if (clock() > confirmationDeadline)
            {
                DiscardSessionLocked();
                State = CleanupFlowState.Expired;
                return ResultLocked(State,
                    Enumerable.Repeat(CleanupTargetOutcome.NotStarted, selection.Length).ToArray());
            }
            if (token.IsCancellationRequested)
            {
                // Cancel before start: deterministic Cancelled, session
                // discarded unconsumed-by-execution, nothing observed.
                DiscardSessionLocked();
                generation++;
                State = CleanupFlowState.Cancelled;
                var before = Enumerable.Repeat(CleanupTargetOutcome.NotStarted, selection.Length).ToArray();
                if (before.Length > 0) before[0] = CleanupTargetOutcome.Cancelled;
                return ResultLocked(State, before);
            }
            current = session;
            presented = confirmation;
            confirmation = null;
            confirmed = false;
            running = true;
            runGeneration = generation;
            State = CleanupFlowState.Running;
            runEnded.Reset();
        }
        long observedBytes = 0;
        CleanupSessionResult? result = null;
        CleanupFlowState final;
        bool defect = false;
        int lastCompleted = 0; long lastObserved = 0;
        var liveOutcomes = Enumerable.Repeat(CleanupTargetOutcome.NotStarted, selection.Length).ToArray();
        try
        {
            result = current.ObserveAll(presented, refresh, p =>
            {
                lock (gate) { if (runGeneration != generation) return; }
                // Monotonic progress (14C): never report backwards, clamp
                // to the confirmed totals, mark observed targets in order.
                int completed = Math.Clamp(p.Completed, lastCompleted, p.Total);
                long observed = Math.Clamp(p.ObservedBytes, lastObserved, p.TotalBytes);
                lastCompleted = completed; lastObserved = observed; observedBytes = observed;
                for (int i = 0; i < completed && i < liveOutcomes.Length; i++)
                    liveOutcomes[i] = CleanupTargetOutcome.Observed;
                progress?.Invoke(new(completed, p.Total, observed, p.TotalBytes,
                    (CleanupTargetOutcome[])liveOutcomes.Clone()));
            }, token);
            final = result.State switch
            {
                CleanupSessionState.Completed => CleanupFlowState.Completed,
                CleanupSessionState.Cancelled => CleanupFlowState.Cancelled,
                CleanupSessionState.Refused => CleanupFlowState.Refused,
                _ => CleanupFlowState.Blocked,
            };
            observedBytes = result.ObservedBytes;
        }
        catch (OperationCanceledException) { final = CleanupFlowState.Cancelled; }
        // Catch-all no longer masks a defect as an ordinary block (14B
        // follow-up): state stays closed Blocked, but Defect is recorded
        // in the summary and the run never retries automatically.
        catch (Exception) { final = CleanupFlowState.Blocked; defect = true; }
        CleanupFlowResult flowResult;
        lock (gate)
        {
            running = false;
            if (ReferenceEquals(session, current)) session = null;
            State = final;
            if (disposeRequested) disposed = true;
            flowResult = ResultLocked(final,
                result?.Outcomes ?? liveOutcomes, defect);
        }
        current.Dispose();
        runEnded.Set();
        return flowResult;
    }

    private CleanupFlowState Settle(CleanupFlowState state)
    {
        lock (gate)
        {
            if (!running) State = state;
            return State;
        }
    }

    private void DiscardSessionLocked()
    {
        confirmation = null;
        confirmed = false;
        session?.Dispose();
        session = null;
    }

    // Single owner, idempotent. Disposing while running only seals the
    // flow: the session is disposed by RunConfirmed after the task ends,
    // and stale-generation callbacks are ignored.
    public void Dispose()
    {
        lock (gate)
        {
            if (disposed) return;
            generation++;
            if (running)
            {
                disposeRequested = true;
                return;
            }
            disposed = true;
            DiscardSessionLocked();
        }
    }
}
