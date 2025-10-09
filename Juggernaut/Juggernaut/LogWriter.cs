namespace Juggernaut;

internal class LogWriter<T> : IDisposable where T : IProducerConsumerBarrier, new()
{
    private readonly PageReference<T> _pageReference;
    private int _availableBytes = Constants.PageSize;

    public LogWriter()
    {
        _pageReference = new PageReference<T>();
    }

    public void Dispose()
    {
        _pageReference.Dispose();
    }

    public void RemoveLogs(LogNumber startingLogNumber)
    {

    }

    public void WriteLog(LogNumber logNumber, ReadOnlySpan<byte> bytes)
    {
        if (logNumber.Term > _term)
        {
        }
        else if (logNumber.Term < _term)
            throw new JuggernautException(

        if (_availableBytes > bytes.Length + 12)
        {
            _pageReference.WriteLog(Constants.PageSize - _availableBytes, logNumber.Index, bytes);
        }
        else
        {

        }
    }

    public void WriteMultipleLog(int logsTerm, ReadOnlySpan<byte> bytes)
    {
        if (logsTerm > _term)
        {

        }
    }
}
