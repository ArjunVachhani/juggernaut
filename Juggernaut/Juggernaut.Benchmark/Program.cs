using BenchmarkDotNet.Running;
using System.Diagnostics;

namespace Juggernaut.Benchmark
{
    internal class Program
    {
        private const int iterations = 100_000_000;
        private static readonly BusySpinProducerConsumerBarrier _busySpinBarrier = new BusySpinProducerConsumerBarrier();
        private static readonly BlockingProducerConsumerBarrier _blockingBarrier = new BlockingProducerConsumerBarrier();
        private static readonly BlockingSlimProducerConsumerBarrier _blockingSlimBarrier = new BlockingSlimProducerConsumerBarrier();
        private static readonly Barrier _barrier = new Barrier(2);
        static void Main(string[] args)
        {
            Stopwatch sw = new Stopwatch();
            Thread busySpinProducer = new Thread(BusySpinProduce);
            Thread busySpinConsumer = new Thread(BusySpinConsume);
            sw.Restart();
            busySpinProducer.Start();
            busySpinConsumer.Start();
            busySpinProducer.Join();
            busySpinConsumer.Join();
            var millis = sw.ElapsedMilliseconds;
            Console.WriteLine("BusySpin took " + millis);

            Thread blockingProducer = new Thread(BlockingProduce);
            Thread blockingConsumer = new Thread(BlockingConsume);
            sw.Restart();
            blockingProducer.Start();
            blockingConsumer.Start();
            blockingProducer.Join();
            blockingConsumer.Join();
            millis = sw.ElapsedMilliseconds;
            Console.WriteLine("Blocking took " + millis);


            Thread blockingSlimProducer = new Thread(BlockingSlimProduce);
            Thread blockingSlimConsumer = new Thread(BlockingSlimConsume);
            sw.Restart();
            blockingSlimProducer.Start();
            blockingSlimConsumer.Start();
            blockingSlimProducer.Join();
            blockingSlimConsumer.Join();
            millis = sw.ElapsedMilliseconds;
            Console.WriteLine("BlockingSpin took " + millis);
            //BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
        }

        static void BusySpinProduce()
        {
            _barrier.SignalAndWait();
            for (int i = 1; i <= iterations; i++)
            {
                _busySpinBarrier.Produce(i);
            }
        }

        static void BusySpinConsume()
        {
            int consumed = 0;
            _barrier.SignalAndWait();
            while (consumed < iterations)
            {
                _busySpinBarrier.Consume(consumed + 1, out var index);
                if (index > consumed)
                    ++consumed;
            }
        }

        static void BlockingProduce()
        {
            _barrier.SignalAndWait();
            for (int i = 1; i <= iterations; i++)
            {
                _blockingBarrier.Produce(i);
            }
        }

        static void BlockingConsume()
        {
            int consumed = 0;
            _barrier.SignalAndWait();
            while (consumed < iterations)
            {
                _blockingBarrier.Consume(consumed + 1, out var index);
                if (index > consumed)
                    ++consumed;
            }
        }

        static void BlockingSlimProduce()
        {
            _barrier.SignalAndWait();
            for (int i = 1; i <= iterations; i++)
            {
                _blockingSlimBarrier.Produce(i);
            }
        }

        static void BlockingSlimConsume()
        {
            int consumed = 0;
            _barrier.SignalAndWait();
            while (consumed < iterations)
            {
                _blockingSlimBarrier.Consume(consumed + 1, out var index);
                if (index > consumed)
                    ++consumed;
            }
        }
    }
}
