using System.Runtime.CompilerServices;

namespace Juggernaut;

internal class TermPageCache<T> : IDisposable where T : IProducerConsumerBarrier, new()
{
    private readonly Page<T>?[] _cache = new Page<T>[Constants.TermPageCacheSize];

    public int Capacity
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get { return Constants.TermPageCacheSize; }
    }

    public Page<T>? Get(int pageIndex)
    {
        var arrayIndex = pageIndex % Constants.TermPageCacheSize;
        var page = Interlocked.CompareExchange(ref _cache[arrayIndex], null, null);
        return page?.PageIndex == pageIndex ? page : null;
    }

    public void Put(int pageIndex, Page<T> page)
    {
        var arrayIndex = pageIndex % Constants.TermPageCacheSize;
        var replacedPage = Interlocked.Exchange(ref _cache[arrayIndex], page);
        replacedPage?.Dispose();
    }

    public void Dispose()
    {
        for (int i = 0; i < Constants.TermPageCacheSize; i++)
        {
            var actualPage = Interlocked.Exchange(ref _cache[i], null);
            actualPage?.Dispose();
        }
    }
}
