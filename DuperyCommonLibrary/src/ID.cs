using System.Collections.Generic;

namespace DMF_Lib;

public record struct ID(string Stem, string Name);


public static class BaseGameIDs
{
    public static ID RegionClock { get; } = new ID("Base", "RegionClock");
    public static ID RegionDocks { get; } = new ID("Base", "RegionDocks");
    public static ID RegionCasino { get; } = new ID("Base", "RegionCasino");
    public static ID RegionBackAlley { get; } = new ID("Base", "RegionBackAlley");

    private static Dictionary<Roles, ID> BaseGameRoles = new Dictionary<Roles, ID>();
    public static ID GetBaseGameID(Roles r) {

        try
        {
            return BaseGameRoles[r];

        }
        catch (System.Exception _e)
        {
            throw new System.Exception($"Could not find base game role: {r}", _e);
        }
    } 
}
