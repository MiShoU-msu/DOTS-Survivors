using Unity.Entities;
using UnityEngine;

public partial class ECSExecutorSystem : SystemBase
{
    private ECSContext context;

    protected override void OnCreate()
    {
        context = new ECSContext
        {
            entityManager = World.EntityManager,
            world = World
        };
    }

    protected override void OnUpdate()
    {
        while (ECSCommandBuffer.Instance.TryDequeue(out var cmd))
        {
            cmd.commands?.Invoke(context);
        }
    }
}