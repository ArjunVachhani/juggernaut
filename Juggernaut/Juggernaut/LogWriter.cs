namespace Juggernaut;

internal class LogWriter<T> : IDisposable where T : IProducerConsumerBarrier, new()
{
    private int _term;
    private int _availableBytes = Constants.PageSize;
    private PageReference<T> _pageReference;
    public LogWriter()
    {
    }

    public void Dispose()
    {
        throw new NotImplementedException();
    }

    public void WriteLog(LogNumber logNumber, ReadOnlySpan<byte> bytes)
    {
    }

    public void WriteMultipleLog(int logsTerm, ReadOnlySpan<byte> bytes)
    {

    }
}
