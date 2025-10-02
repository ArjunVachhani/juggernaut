namespace Juggernaut;

internal sealed class LogBuffer<T> where T : IProducerConsumerBarrier, new()
{
    private readonly TermPageCache<T> _cache = new TermPageCache<T>();
    private readonly PageReference<T> _readerPageReference = new PageReference<T>();
    private readonly PageReference<T> _writerPageReference = new PageReference<T>();
    private readonly SemaphoreSlim _allowedPageWrites = new SemaphoreSlim(1);
    private int _writerBytesStart;
    private long _writerLogIndex;
    private int _readerBytesStart;

    public LogBuffer()
    {
        var page = new Page<T>(0);
        _writerPageReference.Load(page);
        _cache.Put(0, page);
        _readerPageReference.Load(page);
    }

    public void ReadLog(out ReadOnlySpan<byte> log)
    {
        var completed = _readerPageReference.TryReadOneLog(_readerBytesStart, out log);
        if (completed && log.Length == 0)
        {
            LoadNextPageForReader();
            completed = _readerPageReference.TryReadOneLog(_readerBytesStart, out log);
        }
        _readerBytesStart = _readerBytesStart + log.Length;
    }

    public void WriteLog(ReadOnlySpan<byte> bytes)
    {
        if (_writerBytesStart + bytes.Length + 12 > Constants.PageSize)
            LoadNewPageForWriter();

        _writerPageReference.WriteLog(_writerBytesStart, _writerLogIndex++, bytes);
        _writerBytesStart = _writerBytesStart + bytes.Length + 12;
    }


    private void LoadNewPageForWriter()
    {
        var newPageIndex = _writerPageReference.PageIndex + 1;
        var newPage = new Page<T>(newPageIndex);
        _cache.Put(newPageIndex, newPage);
        _writerPageReference.Complete();
        _writerPageReference.Release();
        _writerPageReference.Load(newPage);
        _writerBytesStart = 0;
        _allowedPageWrites.Wait();
    }


    private void LoadNextPageForReader()
    {
        var nextPageIndex = _readerPageReference.PageIndex + 1;
        var nextPage = _cache.Get(nextPageIndex) ?? throw new JuggernautException("Page Expected");
        _readerPageReference.Release();
        _readerPageReference.Load(nextPage);
        _readerBytesStart = 0;
        _allowedPageWrites.Release();
    }
}
