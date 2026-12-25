namespace Battle.Core;

internal interface IWeapon
{
    long NextFireTick { get; set; }
    bool IsHeavy { get; set; }
}
