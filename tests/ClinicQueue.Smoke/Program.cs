using ClinicQueue.Core;

static void Check(bool result, string message)
{
    if (!result) throw new InvalidOperationException(message);
    Console.WriteLine($"PASS: {message}");
}

static void Reject<T>(Action action, string message) where T : Exception
{
    try { action(); }
    catch (T) { Console.WriteLine($"PASS: {message}"); return; }
    throw new InvalidOperationException(message);
}

var dir = Path.Combine(Path.GetTempPath(), $"clinic-queue-{Guid.NewGuid():N}");
try
{
    var path = Path.Combine(dir, "state.json");
    var store = new QueueFile(path);
    var empty = store.Load();
    Check(empty == new QueueState() && empty.Next is null, "empty when storage is absent");
    Reject<InvalidOperationException>(() => empty.CallNext(), "cannot call empty queue");
    Reject<InvalidOperationException>(() => empty.Finish(), "cannot finish without active ticket");
    var issued = empty.Issue().Issue().Issue();
    Check(issued.Waiting.SequenceEqual([1, 2, 3]) && issued.IsValid, "consecutive ascending tickets");
    var first = issued.CallNext();
    Reject<InvalidOperationException>(() => issued.StartNewQueue(), "cannot discard waiting tickets");
    Reject<InvalidOperationException>(() => first.StartNewQueue(), "cannot discard active ticket");
    Check(first.Active == 1 && first.Waiting.SequenceEqual([2, 3]), "call oldest while retaining pending tickets");
    Reject<InvalidOperationException>(() => first.CallNext(), "cannot replace active ticket");
    store.Save(first);
    var loaded = new QueueFile(path).Load();
    Check(loaded == first, "active and waiting persist across reopening");
    var second = loaded.Finish().Issue().CallNext();
    Check(second.Active == 2 && second.Waiting.SequenceEqual([3, 4]) && second.Completed == 1, "new issue joins tail after finishing active");
    store.Save(second);
    Check(store.Load() == second, "save supports replacing incumbent state");
    Check(Directory.GetFiles(dir).Length == 1, "no temporary files after successful save");
    Reject<InvalidDataException>(() => store.Save(new QueueState(2, 0, 2)), "cannot save inconsistent active ticket");
    Check(store.Load() == second, "invalid save preserves incumbent state");
    foreach (var invalid in new[] { "malformed", """{"SchemaVersion":1,"LastIssued":0}""",
        """{"SchemaVersion":1,"LastIssued":3,"Completed":0,"Active":2}""",
        """{"SchemaVersion":5,"LastIssued":0,"Completed":0,"Active":null}""" })
    {
        File.WriteAllText(path, invalid);
        Reject<InvalidDataException>(() => store.Load(), "reject malformed, incomplete, inconsistent, or out-of-version record");
        Check(File.ReadAllText(path) == invalid, "failed load does not overwrite original file");
    }
    var limit = new QueueState(QueueState.MaxTicket, QueueState.MaxTicket);
    Check(new QueueState(12, 12).RecentlyCompleted.SequenceEqual([12, 11, 10, 9, 8, 7, 6, 5]), "recent history is newest first and bounded");
    var reset = new QueueState(12, 12).StartNewQueue();
    store.Save(reset);
    Check(store.Load() == empty && reset.Issue().Next == 1, "confirmed new queue erases old counters and persists");
    Reject<InvalidOperationException>(() => limit.Issue(), "ticket range does not wrap");
    Console.WriteLine("All smoke checks passed.");
}
finally
{
    if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
}
