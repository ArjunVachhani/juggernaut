namespace Juggernaut;

interface IWaitStrategy
{
    void BeginBlock(ref bool blocked);
    bool Wait();
    void EndBlock();
    bool ShortWait();
    void Notify();
}

struct BusySpinWaitStrategy : IWaitStrategy
{
    public void Notify()
    {
        // no need to notify 
    }

    public bool Wait()
    {
        // no need to wait 
        return false;
    }

    public bool ShortWait()
    {
        Thread.SpinWait(100);
        return true;
    }

    public void BeginBlock(ref bool blocked)
    {
        blocked = false;
        // no need to block 
    }

    public void EndBlock()
    {
        // no need to end block
    }
}

struct BlockingWaitStrategy : IWaitStrategy
{
    private readonly object _lock;

    public BlockingWaitStrategy()
    {
        _lock = new object();
    }

    public void Notify()
    {
        lock (_lock)
        {
            Monitor.PulseAll(_lock);
        }
    }

    public bool Wait()
    {
        Monitor.Wait(_lock);
        return true;
    }

    public bool ShortWait()
    {
        // no need to wait 
        return false;
    }

    public void BeginBlock(ref bool blocked)
    {
        Monitor.Enter(_lock, ref blocked);
    }

    public void EndBlock()
    {
        Monitor.Exit(_lock);
    }
}



struct BlockingSlimWaitStrategy : IWaitStrategy
{
    private readonly object _lock;

    public BlockingSlimWaitStrategy()
    {
        _lock = new object();
    }

    public void Notify()
    {
        lock (_lock)
        {
            Monitor.PulseAll(_lock);
        }
    }

    public bool Wait()
    {
        Monitor.Wait(_lock);
        return true;
    }

    public bool ShortWait()
    {
        Thread.SpinWait(100);
        return true;
    }

    public void BeginBlock(ref bool blocked)
    {
        Monitor.Enter(_lock, ref blocked);
    }

    public void EndBlock()
    {
        Monitor.Exit(_lock);
    }
}

internal class ProducerConsumerBarrier<TWaitStrategy> where TWaitStrategy : IWaitStrategy, new()
{
    private uint _data;
    private readonly TWaitStrategy _strategy;

    private const uint completedMask = (uint)1 << 31;
    private const uint waitingMask = (uint)1 << 30;
    private const uint flagMask = completedMask | waitingMask;
    private const uint indexMask = ~flagMask;
    private const string invalidIndexErrorMessage = "Index outside of valid range";
    private const string completedErrorMessage = "Already completed";
    private const string indexIsLessThanPreviousIndexErrorMessage = "Index is less than previous index";

    public ProducerConsumerBarrier()
    {
        _strategy = new TWaitStrategy();
    }

    public void Produce(uint index)
    {
        if ((index & flagMask) > 0)
            throw new JuggernautException(invalidIndexErrorMessage);

        Thread.MemoryBarrier();
        var prevData = _data;
        uint data;

        do
        {
            data = prevData;

            var isCompleted = (data & completedMask) > 0;
            if (isCompleted)
                throw new JuggernautException(completedErrorMessage);

            var prevIndex = data & indexMask;
            if (index < prevIndex)
                throw new JuggernautException(indexIsLessThanPreviousIndexErrorMessage);

            var newData = (data & flagMask) | index;
            prevData = Interlocked.CompareExchange(ref _data, newData, data);
            var anyConsumerWaiting = (prevData & waitingMask) > 0;
            if (anyConsumerWaiting)
                _strategy.Notify();
        }
        while (data != prevData);
    }

    public bool TryConsume(uint waitForIndex, out uint availableIndex)
    {
        if ((waitForIndex & flagMask) > 0)
            throw new JuggernautException(invalidIndexErrorMessage);

        Thread.MemoryBarrier();
        var data = _data;
        availableIndex = data & indexMask;
        var isCompleted = (data & completedMask) > 0;
        if (waitForIndex <= availableIndex || isCompleted)
            return isCompleted;

        while (true)
        {
            if (_strategy.ShortWait()) //Retry after short wait
            {
                Thread.MemoryBarrier();
                data = _data;

                availableIndex = data & indexMask;
                isCompleted = (data & completedMask) > 0;
                if (waitForIndex <= availableIndex || isCompleted)
                    return isCompleted;
            }

            bool blocked = false;
            try
            {
                _strategy.BeginBlock(ref blocked);
                if (blocked)
                {
                    var newData = data | waitingMask;
                    do
                    {
                        data = Interlocked.CompareExchange(ref _data, newData, data);
                        availableIndex = data & indexMask;
                        isCompleted = (data & completedMask) > 0;
                        if (waitForIndex <= availableIndex || isCompleted)
                            return isCompleted;
                    } while (data != newData);

                    _strategy.Wait();
                    data = _data;

                    availableIndex = data & indexMask;
                    isCompleted = (data & completedMask) > 0;
                    if (waitForIndex <= availableIndex || isCompleted)
                        return isCompleted;
                }
            }
            finally
            {
                if (blocked)
                    _strategy.EndBlock();
            }
        }
    }

    public void Complete()
    {
        Thread.MemoryBarrier();
        var prevData = _data;
        uint data;

        do
        {
            data = prevData;
            var newData = data | completedMask;
            prevData = Interlocked.CompareExchange(ref _data, newData, data);
            var anyConsumerWaiting = (prevData & waitingMask) > 0;
            if (anyConsumerWaiting)
                _strategy.Notify();
        }
        while (data != prevData);
    }
}
