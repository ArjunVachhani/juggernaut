namespace Juggernaut;

internal class LogWriter<T> : IDisposable where T : IProducerConsumerBarrier, new()
{
    private TermFileWriter<T> _termFileWriter;
    private int _term;

    public LogWriter()
    {
    }

    public void Dispose()
    {
        _termFileWriter.Dispose();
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
            throw new JuggernautException();

        _termFileWriter.WriteLog(logNumber.Index, bytes);
    }

    public void WriteMultipleLog(int logsTerm, long firstLogIndex, long lastLogIndex, ReadOnlySpan<byte> bytes)
    {
        if (logsTerm > _term)
        {

        }
        else if (logsTerm < _term)
            throw new JuggernautException();

        _termFileWriter.WriteMultipleLog(firstLogIndex, lastLogIndex, bytes);
    }
}
