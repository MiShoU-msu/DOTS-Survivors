using Unity.Entities;

public enum EnemyCategory : byte
{
    Normal = 0,
    Elite = 1,
    Boss = 2,
    Alien = 3,
    ReaperAlien = 4,
    Count
}
public struct EnemyCategoryTag : IComponentData
{

}
public struct EnemyCategoryRef : IBufferElementData
{
    public EnemyCategory Value;
}
