using HdrHistogram;
using Microsoft.Extensions.Hosting;
using System.Buffers.Binary;
using System.Diagnostics;

namespace Juggernaut.Performance;

internal class LogBufferPerfHostedService : BackgroundService
{
    private readonly Barrier _barrier = new Barrier(2);
    private readonly LongHistogram _histogram = new LongHistogram(TimeStamp.Minutes(1), 3);
    private readonly LogBuffer<BlockingSlimProducerConsumerBarrier> _logBuffer = new LogBuffer<BlockingSlimProducerConsumerBarrier>();
    private const int MessageCount = 10_000_000;
    private const int MessageSize = 256;

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        Task.Yield();

        Thread reader = new Thread(ReadLog);
        reader.Name = "LogBufferReaderPerf";
        reader.Start(_logBuffer);

        Thread writer = new Thread(WriteLog);
        writer.Name = "LogBufferWriterPerf";
        writer.Start(_logBuffer);

        writer.Join();
        reader.Join();

        return Task.CompletedTask;
    }

    void WriteLog(object? state)
    {
        if (state is LogBuffer<BlockingSlimProducerConsumerBarrier> logBufer)
        {
            Span<byte> bytes = new byte[MessageSize];
            _barrier.SignalAndWait();
            for (int j = 1; j <= MessageCount; j++)
            {
                BinaryPrimitives.WriteInt64LittleEndian(bytes, Stopwatch.GetTimestamp());
                logBufer.WriteLog(bytes);
                SpinMicroSeconds(1);
            }
        }
    }

    void ReadLog(object? state)
    {
        if (state is LogBuffer<BlockingSlimProducerConsumerBarrier> logBuffer)
        {
            _barrier.SignalAndWait();
            for (int j = 1; j <= MessageCount;)
            {
                logBuffer.ReadMultipleLog(out var logs);
                while (logs.Length > 0)
                {
                    var logSize = BinaryPrimitives.ReadInt32LittleEndian(logs);
                    var result = BinaryPrimitives.ReadInt64LittleEndian(logs.Slice(4));
                    long elapsed = (Stopwatch.GetTimestamp() - result) / TimeSpan.TicksPerMicrosecond;//result = start time
                    _histogram.RecordValue(elapsed);
                    logs = logs.Slice(logSize + 12);
                    j++;
                }
            }

            var writer = new StringWriter();
            var scalingRatio = OutputScalingFactor.TimeStampToMicroseconds;
            _histogram.OutputPercentileDistribution(
              writer,
              outputValueUnitScalingRatio: scalingRatio);
            Console.WriteLine(writer.ToString());
        }
    }

    void SpinMicroSeconds(int microseconds)
    {
        var start = Stopwatch.GetTimestamp();
        while (true)
        {
            Thread.SpinWait(10);
            var spinUs = (Stopwatch.GetTimestamp() - start) / TimeSpan.TicksPerMicrosecond;
            if (spinUs > microseconds)
                return;
        }
    }
}

