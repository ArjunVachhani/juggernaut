namespace Juggernaut;

public sealed class BlockingSlimProducerConsumerBarrier : IProducerConsumerBarrier
{
    private const uint CompletedMask = (uint)1 << 31;
    private const uint WaitingMask = (uint)1 << 30;
    private const uint FlagMask = CompletedMask | WaitingMask;
    private const uint IndexMask = ~FlagMask;
    private const string CompletedErrorMessage = "Already completed";
    private const string IndexIsLessThanPreviousIndexErrorMessage = "Index is less than previous index";

    private readonly object _lock = new object();
    private uint _data;

    public void Produce(int index)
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

            var publishedIndex = (int)(_data & IndexMask);
            if (publishedIndex > index)
                throw new JuggernautException(IndexIsLessThanPreviousIndexErrorMessage);

            var completed = (_data & CompletedMask) > 0;
            if (completed)
                throw new JuggernautException(CompletedErrorMessage);

            var consumersWaiting = (_data & WaitingMask) > 0;
            Interlocked.Exchange(ref _data, (uint)index);
            if (consumersWaiting)
            {
                Monitor.PulseAll(_lock);
            }
        }
        finally
        {
            if (lockTaken)
                Monitor.Exit(_lock);
        }
    }

    public bool Consume(int waitForIndex, out int availableIndex)
    {
        var data = Interlocked.CompareExchange(ref _data, 0, 0);
        var completed = (data & CompletedMask) > 0;
        availableIndex = (int)(data & IndexMask);
        if (availableIndex >= waitForIndex)
            return completed;

        while (true)
        {
            bool lockTaken = false;
            try
            {
                Monitor.TryEnter(_lock, ref lockTaken);
                if (!lockTaken)
                {
                    Thread.SpinWait(Constants.ThreadSpinInterationPer100Nanos);

                    data = Interlocked.CompareExchange(ref _data, 0, 0);
                    completed = (data & CompletedMask) > 0;
                    availableIndex = (int)(data & IndexMask);
                    if (availableIndex >= waitForIndex)
                        return completed;

                    Monitor.Enter(_lock, ref lockTaken);
                }

                completed = (_data & CompletedMask) > 0;
                availableIndex = (int)(_data & IndexMask);
                if (completed || waitForIndex <= availableIndex)
                {
                    return completed;
                }
                else
                {
                    var newData = _data | WaitingMask;
                    Interlocked.Exchange(ref _data, newData);
                    Monitor.Wait(_lock);
                    completed = (_data & CompletedMask) > 0;
                    availableIndex = (int)(_data & IndexMask);
                    if (completed || waitForIndex <= availableIndex)
                    {
                        return completed;
                    }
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
            var availableIndex = (int)(_data & IndexMask);

            if (completed)
                return;

            var newData = (_data & IndexMask) | CompletedMask;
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
