using System;
using UnityEngine;

[AttributeUsage(AttributeTargets.Field, Inherited = true, AllowMultiple = false)]
public class HideIfAttribute : PropertyAttribute
{
    public string boolName;
    public bool value;

    public HideIfAttribute(string boolName, bool value)
    {
        this.boolName = boolName;
        this.value = value;
    }
}

[AttributeUsage(AttributeTargets.Field, Inherited = true, AllowMultiple = true)]
public class ReadOnlyIfAttribute : PropertyAttribute
{
    public string name;
    public object value;
    public bool equals;

    public ReadOnlyIfAttribute(string name, object value, bool equals)
    {
        this.name = name;
        this.value = value;
        this.equals = equals;
    }
}