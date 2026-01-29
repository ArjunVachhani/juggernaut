namespace Juggernaut;

internal struct Result<TStatus, TValue>
{
    public Result(TStatus status, TValue value)
    {
        Status = status;
        Value = value;
    }

    public TStatus Status { get; }
    public TValue Value { get; }
}
