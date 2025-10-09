namespace Juggernaut;

internal interface IProducerConsumerCounter
{
    void Produce();
    bool Consume();
    void Complete();
}
