using System.Diagnostics.CodeAnalysis;

namespace Juggernaut
{
    internal class LinkedHashMap<TKey, TValue>
    {
        private class Node<T>
        {
            public Node<T> Previous { get; set; }
            public Node<T> Next { get; set; }
            public T Value { get; set; }
        }

        private Node<TValue>? _head;

        private readonly Dictionary<TKey, Node<TValue>> _dictionary;

        public LinkedHashMap() : this(0, null)
        {
        }

        public LinkedHashMap(int size, IEqualityComparer<TKey> comparer)
        {
            _dictionary = new Dictionary<TKey, Node<TValue>>(size, comparer);
        }

        public bool TryGetValue(TKey key, [MaybeNullWhen(false)] out TValue value)
        {
            var found = _dictionary.TryGetValue(key, out var val);
            if (!found)
            {
                value = default(TValue);
                return false;
            }
            else
            {
                RemoveFromList(val);
                Enqueue(val);
                value = val.Value;
                return true;
            }
        }

        public bool Set(TKey key, TValue value)
        {
            var node = new Node<TValue>() { Value = value };
            if (_dictionary.TryAdd(key, node))
            {
                Enqueue(node);
            }
        }

        public bool Remove(TKey key)
        {
            if (_dictionary.Remove(key, out var val))
            {
                RemoveFromList(val);
                return true;
            }
            return false;
        }

        private void Enqueue(Node<TValue> node)
        {
            if (_head == null)
            {
                _head = node;
                _head.Next = node;
                _head.Previous = node;
            }
            else
            {
                node.Previous = _head.Previous;
                node.Next = _head;
                _head.Previous.Next = node;
                _head.Previous = node;
            }
        }

        private void RemoveFromList(Node<TValue> node)
        {
            var prevNode = node.Previous;
            var nextNode = node.Next;
            prevNode.Next = nextNode;
            nextNode.Previous = prevNode;
            if (node == _head)
            {
                if (nextNode == _head)
                    _head = null;
                else
                    _head = nextNode;
            }
        }
    }
}
