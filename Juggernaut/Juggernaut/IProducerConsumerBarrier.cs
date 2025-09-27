namespace Juggernaut;

internal interface IProducerConsumerBarrier
{
    void Produce(int publishedIndex);
    bool Consume(int waitForIndex, out int availableIndex);
    void Complete();
}
