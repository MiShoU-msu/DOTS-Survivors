using System;
using System.Collections.Generic;
using Unity.Entities;

public struct ECSContext
{
    public EntityManager entityManager;
    public World world;
}
public struct ECSCommand
{
    public Action<ECSContext> commands;
}

public class ECSCommandBuffer : Singleton<ECSCommandBuffer>
{
    private ECSCommandBuffer() { }
    private readonly Queue<ECSCommand> queue = new();

    public void Enqueue(ECSCommand cmd) => queue.Enqueue(cmd);

    public bool TryDequeue(out ECSCommand cmd)
    {
        if (queue.Count > 0)
        {
            cmd = queue.Dequeue();
            return true;
        }

        cmd = default;
        return false;
    }

    public bool HasCommand => queue.Count > 0;
}