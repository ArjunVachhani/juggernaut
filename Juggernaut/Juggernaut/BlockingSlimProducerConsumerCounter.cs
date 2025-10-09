namespace Juggernaut;

internal class BlockingSlimProducerConsumerCounter : IProducerConsumerCounter
{
    private const ushort CompletedMastShiftBy = 63;
    private const ushort WaitingMaskShiftBy = 56;
    private const ulong CompletedMask = (uint)1 << CompletedMastShiftBy;
    private const ulong WaitingMask = (uint)127 << WaitingMaskShiftBy;
    private const ulong FlagMask = CompletedMask | WaitingMask;
    private const ulong CounterMask = ~FlagMask;
    private const string CompletedErrorMessage = "BlockingSlimProducerConsumerCounter already completed.";
    private readonly object _lock = new object();
    private ulong _data;

    public void Produce()
    {
        bool lockTaken = false;

        try
        {
            Monitor.TryEnter(_lock, ref lockTaken);
            if (!lockTaken)
            {
                Thread.SpinWait(Constants.ThreadSpinInterationPer100Nanos);
                Monitor.Enter(_lock, ref lockTaken);
            }

            var completed = (_data & CompletedMask) > 0;
            if (completed)
                throw new JuggernautException(CompletedErrorMessage);

            var consumersWaiting = (_data & WaitingMask) >> WaitingMaskShiftBy;
            if (consumersWaiting > 0)
            {
                var consumersStillWaiting = consumersWaiting > 0 ? consumersWaiting - 1 : consumersWaiting;
                Monitor.Pulse(_lock);
            }
            else
            {
                Interlocked.Increment(ref _data);
            }
        }
        finally
        {
            if (lockTaken)
                Monitor.Exit(_lock);
        }
    }

    public bool Consume()
    {
        throw new NotImplementedException();
    }

    public bool ConsumeInProg()
    {
        var data = Interlocked.CompareExchange(ref _data, 0, 0);
        var completed = (data & CompletedMask) > 0;
        var counter = data & CounterMask;
        if (counter > 0)
        {
            var newValue = (data & FlagMask) | (--counter);
            if (Interlocked.CompareExchange(ref _data, newValue, data) == data)
                return true;
        }
        else if (completed)
            return false;

        while (true)
        {
            bool lockTaken = false;
            try
            {
                Monitor.Enter(_lock, ref lockTaken);
                if (!lockTaken)
                {
                    Thread.SpinWait(Constants.ThreadSpinInterationPer100Nanos);

                    data = Interlocked.CompareExchange(ref _data, 0, 0);
                    completed = (data & CompletedMask) > 0;
                    counter = data & CounterMask;
                    if (counter > 0)
                    {
                        var newValue = (data & FlagMask) | (--counter);
                        if (Interlocked.CompareExchange(ref _data, newValue, data) == data)
                            return true;
                    }
                    else if (completed)
                        return false;

                    Monitor.Enter(_lock, ref lockTaken);
                }

                completed = (_data & CompletedMask) > 0;
                counter = _data & CounterMask;
                if (counter > 0)
                {

                }
                else if (completed)
                    return false;
                else
                {
                    var consumersWaiting = (_data & WaitingMask) >> WaitingMaskShiftBy;
                    ++consumersWaiting;
                    var newData = (_data & CounterMask) | (consumersWaiting << WaitingMaskShiftBy);
                    Interlocked.Exchange(ref _data, newData);
                    Monitor.Wait(_lock);
                }
            }
            finally
            {
                if (lockTaken)
                    Monitor.Exit(_lock);
            }
        }
    }

    public void Complete()
    {
        bool lockTaken = false;
        try
        {
            Monitor.TryEnter(_lock, ref lockTaken);
            if (!lockTaken)
            {
                Thread.SpinWait(Constants.ThreadSpinInterationPer100Nanos);
                Monitor.Enter(_lock, ref lockTaken);
            }

            var completed = (_data & CompletedMask) > 0;
            if (completed)
                return;

            var newData = (_data & CounterMask) | CompletedMask;
            Interlocked.Exchange(ref _data, newData);
            Monitor.PulseAll(_lock);
        }
        finally
        {
            if (lockTaken)
                Monitor.Exit(_lock);
        }
    }
}
