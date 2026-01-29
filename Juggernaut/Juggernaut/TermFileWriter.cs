namespace Juggernaut;

internal class TermFileWriter<T> : IDisposable where T : IProducerConsumerBarrier, new()
{
    private readonly TermPageCache<T> _termPageCache;
    private readonly PageReference<T> _pageReference;
    private int _availableBytes = Constants.PageSize;

    public TermFileWriter()
    {
        _pageReference = new PageReference<T>();
    }

    public void Dispose()
    {
        _pageReference.Dispose();
    }

    public void RemoveLogs(int startIndex)
    {
    }

    public void WriteLog(long logIndex, ReadOnlySpan<byte> bytes)
    {
        if (_availableBytes > bytes.Length + 12)
        {
            _pageReference.WriteLog(Constants.PageSize - _availableBytes, logIndex, bytes);
        }
        else
        {
            var page = new Page<T>(_pageReference.PageIndex + 1);
            _termPageCache.Put(page);
            _pageReference.Load(page);
        }
    }

    public void WriteMultipleLog(long firstLogIndex, long lastLogIndex, ReadOnlySpan<byte> bytes)
    {
    }

    public void MarkTermCompleted()
    {
    }
}
