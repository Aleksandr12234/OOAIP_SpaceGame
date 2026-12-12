namespace Battle.Core;

internal interface IMovement
{
    void Apply(IMovable ship, int heading);
}
