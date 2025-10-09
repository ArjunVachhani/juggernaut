namespace Juggernaut;

internal class BlockingProducerConsumerCounter : IProducerConsumerCounter
{
    private const string CompletedErrorMessage = "BlockingProducerConsumerCounter already completed.";
    private readonly object _lock = new object();
    private int _counter;
    private int _waiting;
    private bool _completed;

    public void Produce()
    {
        lock (_lock)
        {
            if (_completed)
                throw new JuggernautException(CompletedErrorMessage);

            _counter++;
            if (_waiting > 0)
            {
                _waiting--;
                Monitor.Pulse(_lock);
            }
        }
    }

    public bool Consume()
    {
        lock (_lock)
        {
            if (_counter > 0)
            {
                _counter--;
                return true;
            }
            else if (!_completed)
            {
                _waiting++;
                Monitor.Wait(_lock);
                if (_counter > 0)
                {
                    _counter--;
                    return true;
                }
                else
                {
                    return false;
                }
            }
            else
                return false;
        }
    }

    public void Complete()
    {
        lock (_lock)
        {
            if (!_completed)
            {
                _waiting = 0;
                _completed = true;
                Monitor.PulseAll(_lock);
            }
        }
    }
}
