using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

public abstract class Singleton<T> where T : class
{
    private static Lazy<T> instance = CreateLazy();

    private static Lazy<T> CreateLazy() => new Lazy<T>(() =>
    {
        var ctor = typeof(T).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic,
            null, Type.EmptyTypes, null);
        if (ctor == null)
            throw new InvalidOperationException($"{typeof(T)} need private ctor");
        return (T)ctor.Invoke(null);
    });

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = CreateLazy();
    }
    public static T Instance
    {
        get { return instance.Value; }
    }
    protected Singleton() { }
}
