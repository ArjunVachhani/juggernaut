namespace Juggernaut;

public sealed class BlockingProducerConsumerBarrier : IProducerConsumerBarrier
{
    private const string CompletedErrorMessage = "Already completed";
    private const string IndexIsLessThanPreviousIndexErrorMessage = "Index is less than previous index";
    private readonly object _lock = new object();
    private int _publishedIndex;
    private bool _completed;
    private bool _consumersWaiting;

    public void Produce(int publishedIndex)
    {
        lock (_lock)
        {
            if (_publishedIndex > publishedIndex)
                throw new JuggernautException(IndexIsLessThanPreviousIndexErrorMessage);

            if (_completed)
                throw new JuggernautException(CompletedErrorMessage);

            _publishedIndex = publishedIndex;
            if (_consumersWaiting)
            {
                Monitor.PulseAll(_lock);
                _consumersWaiting = false;
            }
        }
    }

    public bool Consume(int waitForIndex, out int availableIndex)
    {
        lock (_lock)
        {
            while (!_completed && waitForIndex > _publishedIndex)
            {
                _consumersWaiting = true;
                Monitor.Wait(_lock);
            }

            availableIndex = _publishedIndex;
            return _completed;
        }
    }

    public void Complete()
    {
        lock (_lock)
        {
            if (_completed)
                return;

            _completed = true;
            Monitor.PulseAll(_lock);
            _consumersWaiting = false;
        }
    }
}
