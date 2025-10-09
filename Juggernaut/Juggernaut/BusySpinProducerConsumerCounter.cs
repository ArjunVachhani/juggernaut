namespace Juggernaut;

internal class BusySpinProducerConsumerCounter : IProducerConsumerCounter
{
    private const uint CompletedMask = (uint)1 << 31;
    private const uint CounterMask = ~CompletedMask;
    private const string CompletedErrorMessage = "BusySpinProducerConsumerCounter already completed.";

    private uint _data;

    public void Produce()
    {
        uint prevData, data;
        prevData = Interlocked.CompareExchange(ref _data, 0, 0);
        do
        {
            data = prevData;
            var completed = (data & CompletedMask) > 0;
            if (completed)
                throw new JuggernautException(CompletedErrorMessage);

            var newData = data + 1;
            prevData = Interlocked.CompareExchange(ref _data, newData, data);
        } while (prevData != data);
    }

    public bool Consume()
    {
        uint prevData, data;
        prevData = Interlocked.CompareExchange(ref _data, 0, 0);
        while (true)
        {
            data = prevData;
            var counter = data & CounterMask;
            var completed = (data & CompletedMask) > 0;
            if (counter > 0)
            {
                var newValue = (data & CompletedMask) | --counter;
                prevData = Interlocked.CompareExchange(ref _data, newValue, data);
                if (data == prevData)
                    return true;
            }
            else if (completed)
                return false;
            else
                prevData = Interlocked.CompareExchange(ref _data, 0, 0);
        }
    }

    public void Complete()
    {
        var data = Interlocked.CompareExchange(ref _data, 0, 0);
        while ((data & CompletedMask) == 0)
        {
            var newValue = data | CompletedMask;
            data = Interlocked.CompareExchange(ref _data, newValue, data);
        }
    }
}
