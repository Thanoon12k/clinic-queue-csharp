namespace ClinicQueue.Core;

/// <summary>All tickets before Active or the waiting suffix have completed.</summary>
public sealed record QueueState(int LastIssued = 0, int Completed = 0, int? Active = null)
{
    public const int MaxTicket = 99999;
    public bool IsValid => LastIssued is >= 0 and <= MaxTicket &&
        Completed >= 0 && Completed <= LastIssued &&
        (Active is null || (Active == Completed + 1 && Active <= LastIssued));

    public int WaitingCount => LastIssued - Completed - (Active.HasValue ? 1 : 0);
    public int? Next => WaitingCount > 0 ? Completed + (Active.HasValue ? 2 : 1) : null;
    public IEnumerable<int> Waiting => Next is int first ? Enumerable.Range(first, WaitingCount) : [];

    public IEnumerable<int> RecentlyCompleted => Enumerable.Range(Math.Max(1, Completed - 7), Math.Min(Completed, 8)).Reverse();

    public QueueState StartNewQueue() => Active is null && WaitingCount == 0
        ? new()
        : throw new InvalidOperationException("Finish all tickets before starting a new queue.");

    public QueueState Issue() => LastIssued < MaxTicket
        ? this with { LastIssued = LastIssued + 1 }
        : throw new InvalidOperationException("Ticket limit reached.");
    public QueueState CallNext() => Active is null && Next is int next
        ? this with { Active = next }
        : throw new InvalidOperationException("No available ticket to call.");
    public QueueState Finish() => Active is int current
        ? this with { Active = null, Completed = current }
        : throw new InvalidOperationException("There is no active ticket.");
}
