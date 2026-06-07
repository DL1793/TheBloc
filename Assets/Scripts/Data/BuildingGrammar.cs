using System.Collections.Generic;
using System.Data;
using UnityEngine;

[System.Serializable]
public class BuildingGrammar : ScriptableObject
{

    
    public List<NamedObjectEntry<WallData>> usedWallData;
    public VerticalRule verticalRule;
}

[System.Serializable]
public struct RuleSet
{
    public HorizontalRule frontRule;
    public HorizontalRule leftRule;
    public HorizontalRule? backRule;
    public HorizontalRule? rightRule;
}

[System.Serializable]
public struct HorizontalRule
{
    public string horizontalRule;
}

[System.Serializable]
public struct VerticalRule
{
    public RuleSet[] verticalRule;
}

[System.Serializable]
public class NamedObjectEntry<T> where T : UnityEngine.Object
{
    public string name;
    public T value;
}