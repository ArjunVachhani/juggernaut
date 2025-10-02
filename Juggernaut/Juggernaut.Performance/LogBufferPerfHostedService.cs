using HdrHistogram;
using Microsoft.Extensions.Hosting;
using System.Buffers.Binary;
using System.Diagnostics;

namespace Juggernaut.Performance;

internal class LogBufferPerfHostedService : BackgroundService
{
    private readonly LongHistogram _histogram = new LongHistogram(TimeStamp.Minutes(1), 3);
    private readonly LogBuffer<BusySpinProducerConsumerBarrier> _logBuffer = new LogBuffer<BusySpinProducerConsumerBarrier>();
    private const int MessageCount = 10_000_000;
    private const int MessageSize = 256;

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        Task.Yield();

        Thread reader = new Thread(ReadLog);
        reader.Name = "LogBufferReaderPerf";
        reader.Start(_logBuffer);

        Thread.Sleep(1);

        Thread writer = new Thread(WriteLog);
        writer.Name = "LogBufferWriterPerf";
        writer.Start(_logBuffer);

        writer.Join();
        reader.Join();

        return Task.CompletedTask;
    }

    static void WriteLog(object? state)
    {
        if (state is LogBuffer<BusySpinProducerConsumerBarrier> logBufer)
        {
            Span<byte> bytes = new byte[MessageSize];
            for (int j = 1; j <= MessageCount; j++)
            {
                BinaryPrimitives.WriteInt64LittleEndian(bytes, Stopwatch.GetTimestamp());
                logBufer.WriteLog(bytes);
            }
        }
    }

    void ReadLog(object? state)
    {
        if (state is LogBuffer<BusySpinProducerConsumerBarrier> logBuffer)
        {
            for (int j = 1; j <= MessageCount; j++)
            {
                logBuffer.ReadLog(out var log);
                var result = BinaryPrimitives.ReadInt64LittleEndian(log.Slice(4));
                long elapsed = (Stopwatch.GetTimestamp() - result) / TimeSpan.TicksPerMicrosecond;//result = start time
                _histogram.RecordValue(elapsed);
            }

            var writer = new StringWriter();
            var scalingRatio = OutputScalingFactor.TimeStampToMicroseconds;
            _histogram.OutputPercentileDistribution(
              writer,
              outputValueUnitScalingRatio: scalingRatio);
            Console.WriteLine(writer.ToString());
        }
    }
}

