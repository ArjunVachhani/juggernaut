namespace Juggernaut;

internal class TermFile<T> : IDisposable where T : IProducerConsumerBarrier, new()
{
    private readonly TermPageCache<T> _termPageCache = new TermPageCache<T>();
    public TermFile()
    {
    }

    public void Dispose()
    {
        _termPageCache.Dispose();
    }
}
