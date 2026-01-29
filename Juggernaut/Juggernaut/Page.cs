using System.Buffers;
using System.Buffers.Binary;
using System.Runtime.CompilerServices;

namespace Juggernaut;

internal class PageReference<T> : IDisposable where T : IProducerConsumerBarrier, new()
{
    const string ErrorMesssage = "Page is either not loaded or disposed.";

    private Page<T>? _page;

    public int PageIndex
    {
        [MethodImpl(methodImplOptions: MethodImplOptions.AggressiveInlining)]
        get
        {
            if (_page == null)
                throw new JuggernautException(ErrorMesssage);

            return _page.PageIndex;
        }
    }

    public void Load(Page<T> page)
    {
        if (_page != null)
            _page.Dispose();

        _page = page;
    }

    public void Dispose()
    {
        if (_page != null)
        {
            _page.Dispose();
            _page = null;
        }
    }

    public bool TryReadMultipleLogs(int startIndex, out ReadOnlySpan<byte> logs)
    {
        if (_page == null)
            throw new JuggernautException(ErrorMesssage);
        return _page.TryReadMultipleLogs(startIndex, out logs);
    }

    public bool TryReadOneLog(int startIndex, out ReadOnlySpan<byte> log)
    {
        if (_page == null)
            throw new JuggernautException(ErrorMesssage);
        return _page.TryReadOneLog(startIndex, out log);
    }

    public void WriteLog(int startIndex, long logIndex, ReadOnlySpan<byte> bytes)
    {
        if (_page == null)
            throw new JuggernautException(ErrorMesssage);
        _page.WriteLog(startIndex, logIndex, bytes);
    }

    public void WriteMultipleLogs(int startIndex, ReadOnlySpan<byte> logs)
    {
        if (_page == null)
            throw new JuggernautException(ErrorMesssage);
        _page.WriteMultipleLogs(startIndex, logs);
    }

    public void Complete()
    {
        if (_page == null)
            throw new JuggernautException(ErrorMesssage);
        _page.Complete();
    }
}

internal sealed class Page<T> : IDisposable where T : IProducerConsumerBarrier, new()
{
    private readonly T _producerConsumerBarrier;
    private readonly int _pageIndex;

    private byte[]? _data;
    private int _referenceCount;
    private bool _overWritten;

    public int PageIndex
    {
        [MethodImpl(methodImplOptions: MethodImplOptions.AggressiveInlining)]
        get { return _pageIndex; }
    }

    public Page(int pageIndex)
    {
        _pageIndex = pageIndex;
        _referenceCount = 1;
        _producerConsumerBarrier = new T();
        _data = ArrayPool<byte>.Shared.Rent(Constants.PageSize);
    }

    public bool TryReadMultipleLogs(int startIndex, out ReadOnlySpan<byte> logs)
    {
        // why startIndex + 1? read explanation in TryReadOneLog
        var completed = _producerConsumerBarrier.Consume(startIndex + 1, out var availableIndex);
        logs = new ReadOnlySpan<byte>(_data, startIndex, availableIndex - startIndex);
        if (_overWritten)
            throw new JuggernautException("Logs were overwritten");//TODO throw specialized exception
        return completed;
    }

    public bool TryReadOneLog(int startIndex, out ReadOnlySpan<byte> log)
    {
        // why startIndex + 1? we should wait for atleast 1 bytes from where we want to read.
        // if we have not consumed any bytes, startIndex = 0, _producerConsumerBarrier.Consume would immediatly return if we ask for 0.
        // in each log we should have atleast 1 bytes, so we ask startIndex + 1
        // If we have consumed some bytes lets say 10. in that case _producerConsumerBarrier.Consume would immediatly return if we ask for 10.
        // same as above, we dont have any data to read. so it should say startIndex + 1
        var completed = _producerConsumerBarrier.Consume(startIndex + 1, out var availableIndex);
        if (availableIndex - startIndex >= 12)
        {
            var span = new ReadOnlySpan<byte>(_data, startIndex, availableIndex - startIndex);
            var logLength = BinaryPrimitives.ReadInt32LittleEndian(span);
            log = span.Slice(0, logLength + 12);
        }
        else
            log = ReadOnlySpan<byte>.Empty;
        if (_overWritten)
            throw new JuggernautException("Logs were overwritten");//TODO throw specialized exception
        return completed;
    }

    public void WriteLog(int startIndex, long logIndex, ReadOnlySpan<byte> bytes)
    {
        var span = _data.AsSpan(startIndex, bytes.Length + 12);
        BinaryPrimitives.WriteInt32LittleEndian(span, bytes.Length);
        bytes.CopyTo(span.Slice(4));
        BinaryPrimitives.WriteInt64LittleEndian(span.Slice(4 + bytes.Length), logIndex);
        _producerConsumerBarrier.Produce(startIndex + bytes.Length + 12);
    }

    public void WriteMultipleLogs(int startIndex, ReadOnlySpan<byte> logs)
    {
        logs.CopyTo(_data.AsSpan(startIndex));
        _producerConsumerBarrier.Produce(startIndex + logs.Length);
    }

    public void Complete()
    {
        _producerConsumerBarrier.Complete();
    }

    public void MarkOverwritten()
    {
        _overWritten = true;
    }

    public void IncrementReferenceCount()
    {
        var newVal = Interlocked.Increment(ref _referenceCount);
        if (newVal == 1)
        {
            throw new JuggernautException("Disposed Page is referenced.");
        }
    }

    public void Dispose()
    {
        var newValue = Interlocked.Decrement(ref _referenceCount);
        if (newValue == 0)
        {
            ArrayPool<byte>.Shared.Return(_data);
            _data = null;
        }
    }
}