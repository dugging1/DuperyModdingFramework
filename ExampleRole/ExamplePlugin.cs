using System.Collections.Generic;
using DMF_Lib;

namespace ExamplePlugin;


public class ExamplePlugin : IDuperyPlugin
{
    public ID PluginID { get; } = new ID("dugging", "ExamplePlugin");

    public Version PluginVersion { get; } = new Version(1, 0, 0);

    public IDictionary<ID, DependencyData> PluginDependencies { get; } = new Dictionary<ID, DependencyData>();

    public string PluginName => "Example Plugin";

    public string Author => "dugging";

    public string Description => "An example plugin for learning the framework.";

    public void PreInit(PreInitCore Core, string _mod_path)
    {
        // Register config file or images here.

        
    }

    public void Init(InitCore Core)
    {
        // Register roles and other role data hee.

        // Register the new role "ExampleRole" with the framework and save the Roles value
        // for the actual role to use later.
        ExampleRole.roleValue = Core.RegisterRole(ExampleRole.ID, new RoleMetaData(
            new GRGLib.Maybe.Maybe<ID>(), // No image is register with this role (a default is used)
            RoleClassifications.INNOCENT,
            new ExampleRoleFactory(),
            new Dictionary<ID, int>()
            {
                { BaseGameIDs.RegionClock, 0 },
                { BaseGameIDs.RegionBackAlley, 0 },
                { BaseGameIDs.RegionCasino, 0 },
                { BaseGameIDs.RegionDocks, 0 }
            }
        ));
    }

    public void PostInit(PostInitCore Core)
    {
        Core.GetRoleMetaData(BaseGameIDs.GetBaseGameID(Roles.PRIEST)).RegionTier.Clear();
    }
}
