using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectCore.com.daniel.serialize.dictionary
{
    [Serializable]
    public class SerializableDictionary<TKey, TValue> : 
        SerializableDictionaryBase, 
        IDictionary<TKey, TValue>, 
        ISerializationCallbackReceiver
    {
        [SerializeField] private List<TKey> keys = new();
        [SerializeField] private List<TValue> values = new();
        
        private Dictionary<TKey, TValue> _dict;
        public IEqualityComparer<TKey> comparer { get; private set; } = EqualityComparer<TKey>.Default;

        public SerializableDictionary()
        {
            _dict = new Dictionary<TKey, TValue>(comparer);
        }

        #region ISerializationCallbackReceiver implementation

        public void OnBeforeSerialize()
        {
            if (_dict == null) _dict = new Dictionary<TKey, TValue>(comparer);
            else _dict.Clear();
            int count = Mathf.Min(keys.Count, values.Count);
            for (int i = 0; i < count; i++) _dict[keys[i]] = values[i];
        }

        public void OnAfterDeserialize()
        {
            int count = Mathf.Min(keys.Count, values.Count);
            _dict = new Dictionary<TKey, TValue>(comparer);
            for (int i = count - 1; i >= 0; i--)
            {
                TKey key = keys[i];
                TValue value = values[i];
                _dict[key] = value;
            }
        }

        #endregion

        #region IDictionary implementation

        public TValue this[TKey key]
        {
            get => _dict[key];
            set => _dict[key] = value;
        }
        public ICollection<TKey> Keys => _dict.Keys;
        public ICollection<TValue> Values => _dict.Values;
        public int Count => _dict.Count;
        public bool IsReadOnly => false;
        
        public void Add(TKey key, TValue value) => _dict.Add(key, value);
        public bool ContainsKey(TKey key) => _dict.ContainsKey(key);
        public bool Remove(TKey key) => _dict.Remove(key);
        public bool TryGetValue(TKey key, out TValue value) => _dict.TryGetValue(key, out value);
        
        public void Add(KeyValuePair<TKey, TValue> item) => Add(item.Key, item.Value);
        public void Clear() => _dict.Clear();
        public bool Contains(KeyValuePair<TKey, TValue> item) => _dict.TryGetValue(item.Key, out TValue value) && EqualityComparer<TValue>.Default.Equals(value, item.Value);
        public void CopyTo(KeyValuePair<TKey, TValue>[] array, int arrayIndex) => ((ICollection<KeyValuePair<TKey, TValue>>)_dict).CopyTo(array, arrayIndex); 
        public bool Remove(KeyValuePair<TKey, TValue> item) => _dict.TryGetValue(item.Key, out TValue v) && EqualityComparer<TValue>.Default.Equals(v, item.Value) && _dict.Remove(item.Key);
        
        public IEnumerator<KeyValuePair<TKey, TValue>> GetEnumerator() => _dict.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        
        #endregion
    }
}