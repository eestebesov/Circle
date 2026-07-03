namespace Circle.Core.Protocol;

public class P2PEnvelope
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Enums.EnvelopeType Type { get; set; }
    public Guid GroupId { get; set; }
    public Guid SenderDeviceId { get; set; }
    public Guid? TargetDeviceId { get; set; }
    public long VectorClock { get; set; }
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
    public string PayloadJson { get; set; } = "{}";
}

public class VectorClockState
{
    public long Counter { get; private set; }

    public long Next() => ++Counter;

    public void Merge(long remote) => Counter = Math.Max(Counter, remote);
}
