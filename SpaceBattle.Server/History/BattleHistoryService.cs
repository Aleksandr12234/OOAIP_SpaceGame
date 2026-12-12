namespace Battle.Server;

public static class BattleHistoryService
{
    public static GameSnapshot[] Read(GameMembership game) => game.History();
}
