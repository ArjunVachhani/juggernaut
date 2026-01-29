using System.Runtime.CompilerServices;

namespace Juggernaut;

internal class TermPageCache<T> : IDisposable where T : IProducerConsumerBarrier, new()
{
    private int _locked = 0;
    private readonly Page<T>?[] _cache = new Page<T>[Constants.TermPageCacheSize];

    public int Capacity
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get { return Constants.TermPageCacheSize; }
    }

    public Page<T>? Get(int pageIndex)
    {
        var arrayIndex = pageIndex % Constants.TermPageCacheSize;
        Lock();
        var page = _cache[arrayIndex];
        if (page?.PageIndex == pageIndex)
        {
            page.IncrementReferenceCount();
            Unlock();
            return page;
        }
        else
        {
            Unlock();
            return null;
        }
    }

    public void Put(Page<T> page)
    {
        var arrayIndex = page.PageIndex % Constants.TermPageCacheSize;
        page.IncrementReferenceCount();
        Lock();
        _cache[arrayIndex]?.Dispose();
        _cache[arrayIndex] = page;
        Unlock();
    }

    public void Dispose()
    {
        Lock();
        for (int i = 0; i < Constants.TermPageCacheSize; i++)
        {
            _cache[i]?.Dispose();
            _cache[i] = null;
        }
        Unlock();
    }

    private void Lock()
    {
        while (Interlocked.CompareExchange(ref _locked, 1, 0) != 0)
        {
            Thread.SpinWait(Constants.ThreadSpinInterationPer100Nanos / 5);
        }
    }

    private void Unlock()
    {
        Interlocked.Exchange(ref _locked, 0);
    }
}
