using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

public static class TagTypeRegistry
{
    private static readonly Dictionary<string, Type> map = new();

    public static void Register<T>(string tag)
    {
        map[tag] = typeof(T);
    }

    public static Type Get(string tag)
    {
        return map.TryGetValue(tag, out var type) ? type : null;
    }
}

public class EntityQuerySignature
{
    public List<string> All = new();
    public List<string> Any = new();
    public List<string> None = new();

    public string ToKey()
    {
        string a = string.Join("+", All);
        string b = string.Join("|", Any);
        string c = string.Join("-", None);

        return $"A:{a}_B:{b}_C:{c}";
    }
}

public class ECSQueryBridge : Singleton<ECSQueryBridge>
{
    private ECSQueryBridge() { }
    #region Create
    public EntityQuerySignature Create() => new EntityQuerySignature();
    public void AddAll(EntityQuerySignature sig,params string[] keys)
    {
        foreach(var key in keys)
        {
            sig.All.Add(key);
        }
    }
    public void AddAny(EntityQuerySignature sig, params string[] keys)
    {
        foreach (var key in keys)
        {
            sig.Any.Add(key);
        }
    }
    public void AddNone(EntityQuerySignature sig, params string[] keys)
    {
        foreach (var key in keys)
        {
            sig.None.Add(key);
        }
    }
    #endregion
    #region Build
    private EntityQuery CreateEntityQuery(EntityQuerySignature query)
    {
        var em = World.DefaultGameObjectInjectionWorld.EntityManager;

        var desc = new EntityQueryDesc
        {
            All = ToComponents(query.All),
            Any = ToComponents(query.Any),
            None = ToComponents(query.None)
        };

        return em.CreateEntityQuery(desc);
    }

    private ComponentType[] ToComponents(List<string> tags)
    {
        if (tags == null || tags.Count == 0)
            return System.Array.Empty<ComponentType>();

        var list = new List<ComponentType>();

        foreach (var tag in tags)
        {
            var type = TagTypeRegistry.Get(tag);
            if (type != null)
                list.Add(ComponentType.ReadOnly(type));
        }
        return list.ToArray();
    }
    #endregion
    #region Query
    private readonly Dictionary<string,EntityQuery> cache = new Dictionary<string,EntityQuery>();

    private EntityQuery GetEntityQuery(EntityQuerySignature sig)
    {
        var key = sig.ToKey();

        if(cache.TryGetValue(key ,out var query))
            return query;

        query = CreateEntityQuery(sig);
        cache[key] = query;

        return query;
    }

    public Entity GetSingleton(EntityQuerySignature sig)
    {
        var query = GetEntityQuery(sig);

        if (query.IsEmpty)
            return Entity.Null;

        return query.GetSingletonEntity();
    }

    public List<Entity> GetEntities(EntityQuerySignature sig)
    {
        var query = GetEntityQuery(sig);

        var arr = query.ToEntityArray(Allocator.Temp);

        return new List<Entity>(arr);
    }
    #endregion
}
