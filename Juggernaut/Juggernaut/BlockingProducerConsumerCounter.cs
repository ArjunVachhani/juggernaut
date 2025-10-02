namespace Juggernaut;

internal class BlockingProducerConsumerCounter
{
    private readonly object _lock = new object();
    private int _counter;
    private bool _waiting;
    private bool _completed;

    public void Produce(int itemsProduced = 1)
    {
        lock (_lock)
        {
            _counter += itemsProduced;
            if (_waiting)
            {
                _waiting = false;
                Monitor.PulseAll(_lock);
            }
        }
    }

    public void Consume(int consumedItems = 1)
    {
        lock (_lock)
        {
            _counter -= consumedItems;
        }
    }
}
