using System;
using System.Collections.Generic;
using ProjectCore.com.daniel.serialize.dictionary;
using UnityEngine;

[Serializable] 
public class StringIntDictionary : SerializableDictionary<string, int> { }
[Serializable] 
public class StringSpriteDictionary : SerializableDictionary<string, Sprite> { }
[Serializable] 
public class IntGameObjectDictionary : SerializableDictionary<int, GameObject> { }

public class DictionaryExample : MonoBehaviour
{
    [Header("Name To Sprite")]
    [SerializeField] private StringSpriteDictionary stringSpriteDictionary = new();
    
    [Header("ID To GameObject")]
    [SerializeField] private IntGameObjectDictionary intGameObjectDictionary = new();

    private void Start()
    {
        if (stringSpriteDictionary == null || intGameObjectDictionary.Count <= 0) return;
        foreach (KeyValuePair<string, Sprite> pair in  stringSpriteDictionary)
        {
            Debug.Log($"Sprite Key Is [{pair.Key}] | Value Is [{pair.Value}]");
        }
    }
}