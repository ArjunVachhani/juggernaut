namespace Juggernaut;

public sealed class BusySpinProducerConsumerBarrier : IProducerConsumerBarrier
{
    private const uint CompletedMask = (uint)1 << 31;
    private const uint IndexMask = ~CompletedMask;
    private const string InvalidIndexErrorMessage = "Index outside of valid range";
    private const string CompletedErrorMessage = "Already completed";
    private const string IndexIsLessThanPreviousIndexErrorMessage = "Index is less than previous index";

    private uint _data;

    public void Produce(int publishedIndex)
    {
        if ((publishedIndex & CompletedMask) > 0)
            throw new JuggernautException(InvalidIndexErrorMessage);

        var prevData = Interlocked.CompareExchange(ref _data, 0, 0);
        uint data, newData;

        do
        {
            data = prevData;

            var isCompleted = (data & CompletedMask) > 0;
            if (isCompleted)
                throw new JuggernautException(CompletedErrorMessage);

            var prevIndex = data & IndexMask;
            if (publishedIndex < prevIndex)
                throw new JuggernautException(IndexIsLessThanPreviousIndexErrorMessage);

            newData = (data & CompletedMask) | (uint)publishedIndex;
            prevData = Interlocked.CompareExchange(ref _data, newData, data);
        }
        while (prevData != data);
    }

    public bool Consume(int waitForIndex, out int availableIndex)
    {
        if ((waitForIndex & CompletedMask) > 0)
            throw new JuggernautException(InvalidIndexErrorMessage);

        var data = Interlocked.CompareExchange(ref _data, 0, 0);
        availableIndex = (int)(data & IndexMask);
        var isCompleted = (data & CompletedMask) > 0;
        if (waitForIndex <= availableIndex || isCompleted)
            return isCompleted;

        while (true)
        {
            data = Interlocked.CompareExchange(ref _data, 0, 0);

            availableIndex = (int)(data & IndexMask);
            isCompleted = (data & CompletedMask) > 0;
            if (waitForIndex <= availableIndex || isCompleted)
                return isCompleted;

            Thread.SpinWait(Constants.ThreadSpinInterationPer100Nanos / 5);
        }
    }

    public void Complete()
    {
        var prevData = Interlocked.CompareExchange(ref _data, 0, 0);
        uint data;

        while (true)
        {
            data = prevData;
            var newData = data | CompletedMask;
            prevData = Interlocked.CompareExchange(ref _data, newData, data);
            if (data == prevData)
                break;
            Thread.SpinWait(Constants.ThreadSpinInterationPer100Nanos / 5);
        }
    }
}
