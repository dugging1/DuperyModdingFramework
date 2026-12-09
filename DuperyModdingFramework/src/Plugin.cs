using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using DMF_Lib;

using DMF_Lib.Helpers;
using DuperyModdingFramework.Internal;
using GRGLib.Extensions;
using GRGLib.Extensions.Collections;
using GRGLib.Maybe;
using GRGLib.Serializable;
using HarmonyLib;
using Nodes.Logic;
using Save;

namespace DuperyModdingFramework;


[BepInPlugin("dgging.DuperyModdingFramework", "Dupery Modding Framework", FrameworkVersion)]
[BepInProcess("Dupery.exe")]
public class DuperyModdingFramework : BaseUnityPlugin, PreInitCore, InitCore, PostInitCore, DMF_Compat.IDuperyModManager
{
    public const string FrameworkVersion = "0.1.14";
    public static DMF_Lib.Version FrameworkVersionStruct = new DMF_Lib.Version(0, 1, 14);
    internal static new ManualLogSource Logger;
    internal new FrameworkConfig Config = new(Path.GetFullPath("."));
    private static DuperyModdingFramework instance = null;
    public static DuperyModdingFramework Instance { get => instance; }

    public static GameState GameState { get => GameHandler.State; }
    public static RegionsSO RegionsData { get => GameHandler.instance.regions_data; }

    public static PluginInitialiser PluginSetup;

    public List<string> workshop_paths = new List<string>();
    public List<string> disabled_workshop_paths = new List<string>();


    private void Awake()
    {
        if (instance is not null)
            throw new Exception("Two instance of DMF?");
        instance = this;

        Logger = base.Logger;
        Logger.LogInfo($"Dupery Modding Framework loaded with version: {FrameworkVersion}");


        patchMethods();
       

        /*        SceneManager.sceneLoaded += OnSceneLoaded;
        */
        reloadFramework();

        ModdingMenu.dupery_mod_manager = this;
    }

    internal void cleanRegionData()
    {
        RegionDataSO clock = RegionsData[CaseType.CLOCK];
        RegionDataSO dock = RegionsData[CaseType.DOCKS];
        RegionDataSO casino = RegionsData[CaseType.CASINO];

        

        getInitialRolesFromRegion(clock).ForEach(_e =>
        {
            IEnumerable<SetsRoleNode> role_nodes = _e.fetchNodes<SetsRoleNode>().Where(_e => Patches.isModdedCheck(_e.getRole()));
            role_nodes.ToList().ForEach(_nodes => _e.RemoveNode(_nodes));
        });
        
        getInitialRolesFromRegion(dock).ForEach(_e =>
        {
            IEnumerable<SetsRoleNode> role_nodes = _e.fetchNodes<SetsRoleNode>().Where(_e => Patches.isModdedCheck(_e.getRole()));
            role_nodes.ToList().ForEach(_nodes => _e.RemoveNode(_nodes));
        });

        getInitialRolesFromRegion(casino).ForEach(_e =>
        {
            IEnumerable<SetsRoleNode> role_nodes = _e.fetchNodes<SetsRoleNode>().Where(_e => Patches.isModdedCheck(_e.getRole()));
            role_nodes.ToList().ForEach(_nodes => _e.RemoveNode(_nodes));
        });

        getNonePrimeSetsRolesFromRegion(clock).RemoveAll(_e => _e.fetchNodes<SetsRoleNode>().Any(_e => Patches.isModdedCheck(_e.getRole())));

        getNonePrimeSetsRolesFromRegion(dock).RemoveAll(_e => _e.fetchNodes<SetsRoleNode>().Any(_e => Patches.isModdedCheck(_e.getRole())));

        getNonePrimeSetsRolesFromRegion(casino).RemoveAll(_e => _e.fetchNodes<SetsRoleNode>().Any(_e => Patches.isModdedCheck(_e.getRole())));

        getTierUpRolesFromRegion(clock).ForEach(_ee =>
        {
            _ee.ForEach(_e =>
            {
                IEnumerable<SetsRoleNode> role_nodes = _e.fetchNodes<SetsRoleNode>().Where(_e => Patches.isModdedCheck(_e.getRole()));
                role_nodes.ToList().ForEach(_nodes => _e.RemoveNode(_nodes));
            });
        });

        getTierUpRolesFromRegion(dock).ForEach(_ee =>
        {
            _ee.ForEach(_e =>
            {
                IEnumerable<SetsRoleNode> role_nodes = _e.fetchNodes<SetsRoleNode>().Where(_e => Patches.isModdedCheck(_e.getRole()));
                role_nodes.ToList().ForEach(_nodes => _e.RemoveNode(_nodes));
            });
        });

        getTierUpRolesFromRegion(casino).ForEach(_ee =>
        {
            _ee.ForEach(_e =>
            {
                IEnumerable<SetsRoleNode> role_nodes = _e.fetchNodes<SetsRoleNode>().Where(_e => Patches.isModdedCheck(_e.getRole()));
                role_nodes.ToList().ForEach(_nodes => _e.RemoveNode(_nodes));
            });
        });
    }

    internal void reloadFramework()
    {
        RegistryRepo.ResetRepo();
        cleanRegionData();

        RegistryRepo.RegionData.Register(BaseGameIDs.RegionClock, new RegionData(
           () => GetRegionData(CaseType.CLOCK).is_some ? getInitialRolesFromRegion(GetRegionData(CaseType.CLOCK).value).maybe() : new Maybe<List<RoleSetsGraph>>(),
           () => GetRegionData(CaseType.CLOCK).is_some ? getTierUpRolesFromRegion(GetRegionData(CaseType.CLOCK).value).maybe() : new Maybe<List<List<RoleSetsGraph>>>(),
           () => GetRegionData(CaseType.CLOCK).is_some ? getNonePrimeSetsRolesFromRegion(GetRegionData(CaseType.CLOCK).value).maybe() : new Maybe<List<RoleSetsGraph>>()
        ));
        RegistryRepo.RegionData.Register(BaseGameIDs.RegionDocks, new RegionData(
            () => GetRegionData(CaseType.DOCKS).is_some ? getInitialRolesFromRegion(GetRegionData(CaseType.DOCKS).value).maybe() : new Maybe<List<RoleSetsGraph>>(),
            () => GetRegionData(CaseType.DOCKS).is_some ? getTierUpRolesFromRegion(GetRegionData(CaseType.DOCKS).value).maybe() : new Maybe<List<List<RoleSetsGraph>>>(),
            () => GetRegionData(CaseType.DOCKS).is_some ? getNonePrimeSetsRolesFromRegion(GetRegionData(CaseType.DOCKS).value).maybe() : new Maybe<List<RoleSetsGraph>>()
        ));
        RegistryRepo.RegionData.Register(BaseGameIDs.RegionCasino, new RegionData(
            () => GetRegionData(CaseType.CASINO).is_some ? getInitialRolesFromRegion(GetRegionData(CaseType.CASINO).value).maybe() : new Maybe<List<RoleSetsGraph>>(),
            () => GetRegionData(CaseType.CASINO).is_some ? getTierUpRolesFromRegion(GetRegionData(CaseType.CASINO).value).maybe() : new Maybe<List<List<RoleSetsGraph>>>(),
            () => GetRegionData(CaseType.CASINO).is_some ? getNonePrimeSetsRolesFromRegion(GetRegionData(CaseType.CASINO).value).maybe() : new Maybe<List<RoleSetsGraph>>()
        ));
        RegistryRepo.RegionData.Register(BaseGameIDs.RegionBackAlley, new RegionData(
            () => GetRegionData(CaseType.BACK_ALLEYS).is_some ? getInitialRolesFromRegion(GetRegionData(CaseType.BACK_ALLEYS).value).maybe() : new Maybe<List<RoleSetsGraph>>(),
            () => GetRegionData(CaseType.BACK_ALLEYS).is_some ? getTierUpRolesFromRegion(GetRegionData(CaseType.BACK_ALLEYS).value).maybe() : new Maybe<List<List<RoleSetsGraph>>>(),
            () => GetRegionData(CaseType.BACK_ALLEYS).is_some ? getNonePrimeSetsRolesFromRegion(GetRegionData(CaseType.BACK_ALLEYS).value).maybe() : new Maybe<List<RoleSetsGraph>>()
        ));

        Logger.LogInfo("Loading mods.");
        bool should_skip_plugin_init_phases = !LoadPlugins();
        Logger.LogInfo("Finished loading plugins.");

        if (should_skip_plugin_init_phases)
        {
            Logger.LogInfo("No plugins detected: Skipping plugin Pre-Initialisation.");
            Logger.LogInfo("No plugins detected: Skipping plugin Initialisation.");
        }
        else
        {
            Logger.LogInfo("Starting plugin Pre-Initialisation.");
            PluginSetup.DoPreInit();

            Logger.LogInfo("Starting plugin Initialisation.");
            PluginSetup.DoInit();
        }

        Logger.LogInfo("Constructing base game data.");
        ConstructBaseGameData();

        if (should_skip_plugin_init_phases)
        {
            Logger.LogInfo("No plugins detected: Skipping plugin Post-Initialisation.");
        }
        else
        {
            Logger.LogInfo("Starting plugin Post-Initialisation.");
            PluginSetup.DoPostInit();
        }

        Logger.LogInfo("Adding modding roles to region data.");
        AddRegisteredModdedRoles();
        Logger.LogInfo("Reload Framework call complete!");
    }

    /*    private void OnSceneLoaded(Scene s, LoadSceneMode mode)
        {
            if (s.name.Equals("LevelTransitionScene"))
            {
                Logger.LogInfo("Constructing base game data.");
                ConstructBaseGameData();

                Logger.LogInfo("Starting plugin Post-Initialisation.");
                PluginSetup.DoPostInit();

                Logger.LogInfo("Adding roles to region data.");
                AddRegisteredRoles();
            }
        }*/

    private void RegisterVanillaRoles()
    {
        Logger.LogInfo("Getting base game role dictionary.");
        var f = typeof(BaseGameIDs).GetField("BaseGameRoles", BindingFlags.Static | BindingFlags.NonPublic);
        Dictionary<Roles, ID> baseGameLookup = (Dictionary<Roles, ID>)f.GetValue(null);

        baseGameLookup.Clear();

        foreach (var r in (Roles[])Enum.GetValues(typeof(Roles)))
        {
            try
            {
                var empty = r.createEmptyRole();
                var builder = new VanillaRoleBuilder(r);

                ID roleID = new("Base", empty.name);

                Logger.LogInfo($"Added {r} to Base Game Lookup.");
                baseGameLookup[r] = roleID;

                RegisterBaseGameRole(roleID, new RoleMetaData(
                    new Maybe<ID>(),
                    r.getClassificationFromRoleType(),
                    builder,
                    []
                ), r);
            }
            catch (ArgumentException)
            {
                continue;
            }
        }
    }

    private void ConstructBaseGameData()
    {
        RegisterVanillaRoles();
        ConstructBaseGameData(BaseGameIDs.RegionDocks);
        ConstructBaseGameData(BaseGameIDs.RegionClock);
        ConstructBaseGameData(BaseGameIDs.RegionCasino);
    }

    private void ConstructBaseGameData(ID region)
    {
        Dictionary<ID, int> tierMap = new Dictionary<ID, int>();
        RegionData data = RegistryRepo.RegionData.Lookup(region);

        Logger.LogInfo($"Collecting base game initial roles from region {region}.");
        if (data.GetInitialRoles().is_some)
        {
            List<Roles> initialRoles = data.GetInitialRoles().value.Select(g => g.getSetRoles()).Aggregate(new List<Roles>(), (acc, x) => { acc.AddRange(x); return acc; });
            foreach (Roles initRole in initialRoles)
            {
                ID roleID = BaseGameIDs.GetBaseGameID(initRole);
                RegistryRepo.RoleData.Lookup(roleID).RegionTier[region] = 0;
            }
        } else
        {
            Logger.LogInfo($"Failed to collect base game initial roles from region {region}. (Not some)");
        }

            Logger.LogInfo($"Collecting base game non-prime roles from region {region}.");
        if (data.GetNonePrimeSets().is_some)
        {
            List<Roles> nonPrime = data.GetNonePrimeSets().value.Select(g => g.getSetRoles()).Aggregate(new List<Roles>(), (acc, x) => { acc.AddRange(x); return acc; });
            foreach (Roles np in nonPrime)
            {
                ID roleID = BaseGameIDs.GetBaseGameID(np);
                RegistryRepo.RoleData.Lookup(roleID).RegionTier[region] = 1;
            }
        } else
        {
            Logger.LogInfo($"Failed to collect base game non-prime roles from region {region}. (Not some)");
        }

        Logger.LogInfo($"Collecting base game tier-up roles from region {region}.");
        if (data.GetTierUpRoles().is_some)
        {
            List<List<Roles>> tierUp = [.. data.GetTierUpRoles().value.Select(tiers =>
                tiers.Select(g => g.getSetRoles()).Aggregate(new List<Roles>(), (acc, xs) => { acc.AddRange(xs); return acc; })
            )];
            for (int i = 0; i < tierUp.Count; i++)
            {
                foreach (Roles tierRole in tierUp[i])
                {
                    ID roleID = BaseGameIDs.GetBaseGameID(tierRole);
                    RegistryRepo.RoleData.Lookup(roleID).RegionTier[region] = i;
                }
            }
        } else
        {
            Logger.LogInfo($"Failed to collect base game tier-up roles from region {region}. (Not some)");
        }
    }

    public static Maybe<RegionDataSO> GetRegionData(CaseType ct)
    {
        if (ct == CaseType.CLOCK || ct == CaseType.DOCKS || ct == CaseType.CASINO || ct == CaseType.BACK_ALLEYS)
        {
            return RegionsData[ct] == null ? new Maybe<RegionDataSO>() : RegionsData[ct].maybe();
        }
        else
        {
            throw new NotImplementedException("Custom Regions not yet available (DuperyModdingFramework.GetRegionData)");
        }
    }

    protected static List<RoleSetsGraph> getInitialRolesFromRegion(RegionDataSO RegionData)
    {
        return RegionData.getInitialSets();
/*        var iSets = typeof(RegionDataSO).GetField("initial_sets", BindingFlags.Instance | BindingFlags.NonPublic);
        return (List<RoleSetsGraph>)iSets.GetValue(RegionData);*/
    }

    protected static List<List<RoleSetsGraph>> getTierUpRolesFromRegion(RegionDataSO RegionData)
    {
        return RegionData.getTierUpSets().Select(_e => _e.list).ToList();
        //var iSets = typeof(RegionDataSO).GetField("tier_up_sets", BindingFlags.Instance | BindingFlags.NonPublic);
        //return [.. ((List<ListStruct<RoleSetsGraph>>)iSets.GetValue(RegionData)).Select(l => l.list)];
    }

    protected static List<RoleSetsGraph> getNonePrimeSetsRolesFromRegion(RegionDataSO RegionData)
    {
        return RegionData.getNonePrimeSets();
        //var iSets = typeof(RegionDataSO).GetField("none_prime_sets", BindingFlags.Instance | BindingFlags.NonPublic);
        //return (List<RoleSetsGraph>)iSets.GetValue(RegionData);
    }

    private void patchMethods()
    {
        Harmony.CreateAndPatchAll(typeof(Patches));
    }

    public static RoleSetsGraph AddRoleToGraph(RoleSetsGraph Graph, Roles Role)
    {
        var node = UnityEngine.ScriptableObject.CreateInstance<SetsRoleNode>();

        if (node is null)
            Logger.LogError($"SetsRoleNode for role with ID {(int)Role} is null");

        if (Graph is null)
            Logger.LogError($"RoleSetsGraph for role with ID {(int)Role} is null.");

        var rolField = typeof(SetsRoleNode).GetField("role", BindingFlags.Instance | BindingFlags.NonPublic);

        if (rolField is null)
            Logger.LogError($"SetsRoleNode.role field not found (via reflection).");

        rolField.SetValue(node, Role);

        Graph.nodes.Add(node);

        return Graph;
    }


    public void AddRegisteredModdedRoles()
    {
        foreach (var kv in RegistryRepo.RoleData.KeyValue)
        {
            int i = RegistryRepo.RoleEnumValue.Lookup(kv.Key);
            if (Patches.isModdedCheck((Roles)i)) {
                foreach (var regions in kv.Value.RegionTier)
                {
                    ID regionID = regions.Key;
                    RegionData rd = RegistryRepo.RegionData.Lookup(regionID);
                    int tier = regions.Value;
                    Logger.LogInfo($"Starting to add role {kv.Key} to region {regionID} tier {tier}.");
                    if ((Regions)regions.Value == Regions.BACK_ALLEYS) continue;
                    if (tier < 2)
                    {
                        try
                        {
                            if (rd.GetNonePrimeSets().is_some)
                            {
                                List<RoleSetsGraph> sGraph = rd.GetNonePrimeSets().value;

                                if (!sGraph.Any(_gra => _gra.getSetRoles().Contains((Roles)i)))
                                {
                                    sGraph.Add(new RoleSetsGraph());
                                    int index = sGraph.Count();
                                    AddRoleToGraph(sGraph[index - 1], (Roles)i);
                                    Logger.LogInfo($"Finished adding role {kv.Key} to region {regionID} tier {tier}.");

                                    //Logger.LogWarning($"sGraph Quant: {sGraph.Aggregate("", (_a, _b) => _a + (_b.getSetRoles().Count > 0 ? (_b.getSetRoles()[0]) : "Empty") + " | ")}");

                                }
                                else
                                {
                                    Logger.LogWarning($"role {kv.Key} is already in region {regionID} tier {tier}.");
                                }
                            }
                            else {
                                Logger.LogWarning($"role {kv.Key} failed to add to region {regionID} tier {tier}.");
                            }
                        }
                        catch (TargetException)
                        {
                            Logger.LogWarning($"Could not get NonePrimeSets RoleSetsGraph(s) for region with ID {regionID}.");
                        }
                    }
                    else
                    {
                        try
                        {
                            if (rd.GetTierUpRoles().is_some)
                            {
                                List<List<RoleSetsGraph>> sGraph = rd.GetTierUpRoles().value;

                                tier -= 2;

                                if (!sGraph.Any(_gra => _gra[tier].getSetRoles().Contains((Roles)i)))
                                {
                                    sGraph[tier].Add(new RoleSetsGraph());
                                    AddRoleToGraph(sGraph[tier][sGraph[tier].Count()-1], (Roles)i);
                                    Logger.LogInfo($"Finished adding role {kv.Key} to region {regionID} tier {tier}.");
                                } else
                                {
                                    Logger.LogWarning($"role {kv.Key} is already in region {regionID} tier {tier}.");
                                }
                            } else
                            {
                                Logger.LogWarning($"role {kv.Key} failed to add to region {regionID} tier {tier}.");
                            }
                        }
                        catch (TargetException)
                        {
                            Logger.LogWarning($"Could not get TierUpRoles RoleSetsGraph(s) for region with ID {regionID}.");
                        }
                    }
                }
            }
            
            // gs.available_roles.Add((Roles)i);
            //Logger.LogInfo($"Registered new Role with ID {kv.Key} with Enum Value {i}");
            //i++;
        }
    }
/*
    public void AddRegisteredRoles()
    {
        //int i = Enum.GetValues(typeof(Roles)).Length;
        foreach (var kv in RegistryRepo.RoleData.KeyValue)
        {
            int i = RegistryRepo.RoleEnumValue.Lookup(kv.Key);
            //RegistryRepo.RoleEnumValue.Register(kv.Key, i);
            foreach (var regions in kv.Value.RegionTier)
            {
                ID regionID = regions.Key;
                RegionData rd = RegistryRepo.RegionData.Lookup(regionID);
                int tier = regions.Value;
                Logger.LogInfo($"Adding role {kv.Key} to region {regionID} tier {tier}.");
                if (tier == 0)
                {
                    try
                    {
                        List<RoleSetsGraph> sGraph = rd.GetInitialRoles();
                        if (sGraph.Count == 0)
                        {
                            sGraph.Add(new RoleSetsGraph());
                            Logger.LogWarning($"Zero sGraphs: sGraph name: {sGraph[0].getSetName()} | sGraph type: {sGraph[0].getSetType()} | sGraph role count: {sGraph[0].getSetRoles().Count}");
                        } else
                        {
                            Logger.LogWarning($"sGraph Count: {sGraph.Count}");
                            Logger.LogWarning($"Non-Zero sGraphs: sGraph name: {sGraph[0].getSetName()} | sGraph type: {sGraph[0].getSetType()} | sGraph role count: {sGraph[0].getSetRoles().Count}");
                        }
                        AddRoleToGraph(sGraph[0], (Roles)i);
                    }
                    catch (TargetException)
                    {
                        Logger.LogWarning($"Could not get initial roles RoleSetsGraph(s) for region with ID {regionID}.");
                    }
                }
                else if (tier == 1)
                {
                    try
                    {
                        List<RoleSetsGraph> sGraph = rd.GetNonePrimeSets();
                        if (sGraph.Count == 0)
                            sGraph.Add(new RoleSetsGraph());
                        AddRoleToGraph(sGraph[0], (Roles)i);
                    }
                    catch (TargetException)
                    {
                        Logger.LogWarning($"Could not get NonePrimeSets RoleSetsGraph(s) for region with ID {regionID}.");
                    }
                }
                else
                {
                    try
                    {
                        List<List<RoleSetsGraph>> sGraph = rd.GetTierUpRoles();
                        tier -= 2;
                        while (sGraph.Count < tier) { sGraph.Add([]); }
                        for (int j = sGraph.Count; j < tier + 1; j++)
                        {
                            if (sGraph[j].Count == 0)
                                sGraph[j].Add(new RoleSetsGraph());
                        }
                        AddRoleToGraph(sGraph[tier][0], (Roles)i);
                    }
                    catch (TargetException)
                    {
                        Logger.LogWarning($"Could not get TierUpRoles RoleSetsGraph(s) for region with ID {regionID}.");
                    }
                }
            }
            // gs.available_roles.Add((Roles)i);
            //Logger.LogInfo($"Registered new Role with ID {kv.Key} with Enum Value {i}");
            //i++;
        }
    }*/

    public IDuperyPlugin getPluginCore(ID ID) => RegistryRepo.Plugins.Lookup(ID);

    public void RegisterImage(ID ID, string filePath)
    {
        RegistryRepo.Sprites.Register(ID, IMG2Sprite.LoadNewSprite(filePath));
    }

    public Roles RegisterRole(ID ID, RoleMetaData Role)
    {
        RegistryRepo.RoleData.Register(ID, Role);
        // RegistryRepo.RoleRegionData.Register(ID, new RoleRegionData());
        int RoleVal = RegistryRepo.NextRoleEnumValue;
        RegistryRepo.NextRoleEnumValue++;
        RegistryRepo.RoleEnumValue.Register(ID, RoleVal);
        Logger.LogInfo($"Registered new Role with ID {ID} and with Enum Value {RoleVal}");
        return (Roles)RoleVal;
    }

    private void RegisterBaseGameRole(ID ID, RoleMetaData Role, Roles r)
    {
        RegistryRepo.RoleData.Register(ID, Role);

        RegistryRepo.RoleEnumValue.Register(ID, (int)r);

        Logger.LogInfo($"Registered Base Role with ID {ID}");
    }

    public void RegisterRoleInRegion(ID ID, ID Region, int Tier)
    {
        RegistryRepo.RoleData.Lookup(ID).RegionTier.Add(Region, Tier);
    }

    public IConfigHandler RegisterConfigFile(ID ID)
    {
        string fileName = $"{ID.Name}-{ID.Stem}.config";
        ConfigHandler conf = new(Config.ModsConfigFolderPath, fileName);
        RegistryRepo.ConfigFiles.Register(ID, conf);
        return conf;
    }


    bool LoadPlugins()
    {
        HashSet<(IDuperyPlugin,string)> plugins = [..GetDuperyPlugins(GetPluginAssemblies(Config,workshop_paths))];
        if (!PluginDepsSatisfied(plugins.Select(_e => _e.Item1)))
        {
            // TODO: Good error message.
            throw new Exception("Plugin is missing dependencies.");
        }
        Logger.LogInfo($"Loaded {plugins.Count()} with all dependencies satisfied.");
        if (!plugins.Any())
        {
            Logger.LogInfo("No plugins loaded. Ending initialisation process.");
            PluginSetup = new PluginInitialiser(new List<IDuperyPlugin>(), new Dictionary<IDuperyPlugin, string>(), this, this, this);
            return false;
        }
        Logger.LogInfo("Starting Dependency sorting.");

        List<IDuperyPlugin> disabled_plugins = new List<IDuperyPlugin>();
        Dictionary<IDuperyPlugin,string> file_paths = new Dictionary<IDuperyPlugin,string>();

        foreach (var plugin in plugins)
        {
            IDuperyPlugin mod = plugin.Item1;
            string path = plugin.Item2;

            file_paths.Add(mod, path);

            if (Path.GetDirectoryName(path).Contains(PluginInitialiser.disabled_dir_name))
            {
                disabled_plugins.Add(mod); //local mods only! 
            }
        }

        List<IDuperyPlugin> sortedPlugins = SortByDependencies(plugins.Select(_e => _e.Item1));

        PluginSetup = new PluginInitialiser(sortedPlugins, file_paths, this, this, this);

        disabled_plugins.ForEach(_fks => PluginSetup.DisablePlugin(_fks,false));
        file_paths.where((_plugin,_path_with_filename) => disabled_workshop_paths.Contains(Path.GetDirectoryName(_path_with_filename))).Keys.ToList().ForEach(_guh => PluginSetup.DisableWorkshopPlugin(_guh));
        return true;
    }

    static IEnumerable<(Assembly,string)> GetPluginAssemblies(FrameworkConfig Config, List<string> _workshop_paths)
    {
        Logger.LogInfo($"Loading mods from {Config.ModsFolderPath}");
        if (Directory.Exists(Config.ModsFolderPath))
        {
            foreach (var f in Directory.EnumerateFiles(Config.ModsFolderPath, "*", SearchOption.AllDirectories))
            {
                Logger.LogInfo($"Checking file at: {f} with extension: {Path.GetExtension(f)}");
                if (Path.GetExtension(f).Equals(".dll"))
                {
                    Logger.LogInfo("Found dll file.");
                    yield return (Assembly.LoadFile(Path.GetFullPath(f)),Path.GetFullPath(f));
                }
            }
        }
        foreach (var p in _workshop_paths)
        {
            if (Directory.Exists(p))
            {
                foreach (var f in Directory.EnumerateFiles(p, "*", SearchOption.AllDirectories))
                {
                    Logger.LogInfo($"Checking file at: {f} with extension: {Path.GetExtension(f)}");
                    if (Path.GetExtension(f).Equals(".dll"))
                    {
                        Logger.LogInfo("Found dll file.");
                        yield return (Assembly.LoadFile(Path.GetFullPath(f)), Path.GetFullPath(f));
                    }
                }
            }
        }
    }

    static IEnumerable<(IDuperyPlugin,string)> GetDuperyPlugins(IEnumerable<(Assembly,string)> assemblies)
        => assemblies.SelectMany(a =>
            a.Item1.GetTypes().Where(
                t => t.IsClass
                    && !t.IsAbstract
                    && typeof(IDuperyPlugin).IsAssignableFrom(t)
            ).Select(_e => (_e,a.Item2))
        .Select<(Type, string), (IDuperyPlugin, string)>(cls => ((IDuperyPlugin)Activator.CreateInstance(cls.Item1),cls.Item2)));

    static bool PluginDepsSatisfied(IEnumerable<IDuperyPlugin> plugins)
    {
        Dictionary<ID, IDuperyPlugin> ps = plugins.ToDictionary(p => p.PluginID, p => p);
        foreach (var p in plugins)
        {
            foreach (var dep in p.PluginDependencies)
            {
                if (dep.Value.Flag == DependencyFlag.Required)
                {
                    if (!ps.ContainsKey(dep.Key) || !dep.Value.RequiredVersion.Contains(ps[dep.Key].PluginVersion))
                    {
                        return false;
                    }
                }
            }
        }
        return true;
    }

    static List<IDuperyPlugin> SortByDependencies(IEnumerable<IDuperyPlugin> plugins)
        => TopologicalSort([.. plugins], [.. GetPluginDependencyEdges(plugins)], new DependencySorter());

    static IEnumerable<Tuple<IDuperyPlugin, IDuperyPlugin>> GetPluginDependencyEdges(IEnumerable<IDuperyPlugin> plugins)
    {
        foreach (var p in plugins)
        {
            foreach (var dep in p.PluginDependencies)
            {
                if (RegistryRepo.Plugins.ContainsKey(dep.Key))
                {
                    yield return new(RegistryRepo.Plugins.Lookup(dep.Key), p);
                }
            }
        }
    }

    // Adapted from: https://gist.github.com/Sup3rc4l1fr4g1l1571c3xp14l1d0c10u5/3341dba6a53d7171fe3397d13d00ee3f
    /// <summary>
    /// Topological Sorting (Kahn's algorithm) 
    /// </summary>
    /// <remarks>https://en.wikipedia.org/wiki/Topological_sorting</remarks>
    /// <typeparam name="T"></typeparam>
    /// <param name="nodes">All nodes of directed acyclic graph.</param>
    /// <param name="edges">All edges of directed acyclic graph.</param>
    /// <returns>Sorted node in topological order.</returns>
    internal static List<T> TopologicalSort<T>(HashSet<T> nodes, HashSet<Tuple<T, T>> edges, IEqualityComparer<T> eq)
    {
        // Empty list that will contain the sorted elements
        var L = new List<T>();

        // Set of all nodes with no incoming edges
        var S = new HashSet<T>(nodes.Where(n => edges.All(e => !eq.Equals(e.Item2, n))));

        // while S is non-empty do
        while (S.Any())
        {

            //  remove a node n from S
            var n = S.First();
            S.Remove(n);

            // add n to tail of L
            L.Add(n);

            // for each node m with an edge e from n to m do
            foreach (var e in edges.Where(e => eq.Equals(e.Item1, n)).ToList())
            {
                var m = e.Item2;

                // remove edge e from the graph
                edges.Remove(e);

                // if m has no other incoming edges then
                if (edges.All(me => !eq.Equals(me.Item2, m)))
                {
                    // insert m into S
                    S.Add(m);
                }
            }
        }

        // if graph has edges then
        if (edges.Any())
        {
            // return error (graph has at least one cycle)
            throw new ArgumentException("Input graph contains a cycle.");
        }
        else
        {
            // return L (a topologically sorted order)
            return L;
        }
    }

    public HashSet<ID> getRegionAvailable(ID ID)
        => [.. RegistryRepo.RoleData.Lookup(ID).RegionTier.Keys];

    public RoleMetaData GetRoleMetaData(ID ID)
        => RegistryRepo.RoleData.Lookup(ID);

    public void AlterRoleMetaData(ID ID, Func<RoleMetaData, RoleMetaData> Change)
    {
        RegistryRepo.RoleData.Update(ID, Change(RegistryRepo.RoleData.Lookup(ID)));
    }

    List<DMF_Compat.IDuperyPluginCompat> DMF_Compat.IDuperyModManager.fetchPlugins()
    {
        reloadFramework();
        return PluginSetup.GetPluginList().Select(_e => (DMF_Compat.IDuperyPluginCompat)new CompatPlugin(_e)).ToList();
    }

    public void enablePlugin(DMF_Compat.IDuperyPluginCompat _plugin)
    {
        if (_plugin is CompatPlugin _c)
        {
            PluginSetup.EnablePlugin(_c.getPlugin());
        }
        else
        {
            throw new InvalidOperationException($"{_plugin} is not a CompatPlugin. Cannot be enabled!");
        }
    }

    public void disablePlugin(DMF_Compat.IDuperyPluginCompat _plugin)
    {
        if (_plugin is CompatPlugin _c)
        {
            PluginSetup.DisablePlugin(_c.getPlugin());
        }
        else
        {
            throw new InvalidOperationException($"{_plugin} is not a CompatPlugin. Cannot be disabled!");
        }
    }

    public bool isPluginEnabled(DMF_Compat.IDuperyPluginCompat _plugin)
    {
        if (_plugin is CompatPlugin _c)
        {
            return !PluginSetup.getIsPluginDisabled(_c.getPlugin());
        }
        else
        {
            throw new InvalidOperationException($"{_plugin} is not a CompatPlugin. Hard to tell whats going on here?");
        }
    }

    public DMF_Compat.Version getFrameworkVersion() => new DMF_Compat.Version(FrameworkVersionStruct.Major, FrameworkVersionStruct.Minor, FrameworkVersionStruct.Build);

    public string getPluginFilepath(DMF_Compat.IDuperyPluginCompat _plugin)
    {
        if (_plugin is CompatPlugin _c)
        {
            return PluginSetup.getPathToPlugin(_c.getPlugin());
        } else
        {
            throw new InvalidOperationException($"{_plugin} is not a CompatPlugin. What happened here?");
        }
    }

    public void setSteamWorkshopPaths(List<string> _paths, List<string> _disabled_paths)
    {
        workshop_paths = _paths;
        disabled_workshop_paths = _disabled_paths;
    }

    public void markWorkshopPluginEnabled(DMF_Compat.IDuperyPluginCompat _plugin)
    {
        if (_plugin is CompatPlugin _c)
        {
            PluginSetup.EnableWorkshopPlugin(_c.getPlugin());
        }
        else
        {
            throw new InvalidOperationException($"{_plugin} is not a CompatPlugin. Cannot be disabled!");
        }
    }

    public void markWorkshopPluginDisabled(DMF_Compat.IDuperyPluginCompat _plugin)
    {
        if (_plugin is CompatPlugin _c)
        {
            PluginSetup.DisableWorkshopPlugin(_c.getPlugin());
        }
        else
        {
            throw new InvalidOperationException($"{_plugin} is not a CompatPlugin. Cannot be disabled!");
        }
    }

    public class CompatPlugin(IDuperyPlugin _plugin) : DMF_Compat.IDuperyPluginCompat
    {
        public DMF_Compat.ID PluginID => new DMF_Compat.ID(_plugin.PluginID.Stem, _plugin.PluginID.Name);

        public DMF_Compat.Version PluginVersion => new DMF_Compat.Version(_plugin.PluginVersion.Major, _plugin.PluginVersion.Minor, _plugin.PluginVersion.Build);

        public IDictionary<DMF_Compat.ID, DMF_Compat.DependencyData> PluginDependencies { get; } =
            _plugin.PluginDependencies.Select(_k => (new DMF_Compat.ID(_k.Key.Stem, _k.Key.Name),
                                                     new DMF_Compat.DependencyData(
                                                         new DMF_Compat.VersionRange(_k.Value.RequiredVersion.Lower.fmap(_e => new DMF_Compat.Version(_e.Major, _e.Minor, _e.Build)),
                                                                                     _k.Value.RequiredVersion.Upper.fmap(_e => new DMF_Compat.Version(_e.Major, _e.Minor, _e.Build))), 
                                                                                    (DMF_Compat.DependencyFlag)((int)_k.Value.Flag))))
            .ToDictionary(_k => _k.Item1, _v => _v.Item2);

        public IDuperyPlugin getPlugin() => _plugin;

        public string PluginName => _plugin.PluginName;

        public string Author => _plugin.Author;

        public string Description => _plugin.Description;
    }



    internal class DependencySorter : IEqualityComparer<IDuperyPlugin>
    {
        public bool Equals(IDuperyPlugin x, IDuperyPlugin y)
            => x.PluginID.Equals(y.PluginID);

        public int GetHashCode(IDuperyPlugin obj)
            => obj.GetHashCode();
    }

    private class VanillaRoleBuilder : IRoleDataFactory
    {
        protected Roles Role;

        public VanillaRoleBuilder(Roles r)
        {
            if (!((Roles[])Enum.GetValues(typeof(Roles))).ToHashSet().Contains(r))
            {
                throw new ArgumentException($"Tried to create a vanilla data factory for a non-vanilla role: {r}");
            }
            Role = r;
        }

        public RoleData CreateEmpty()
            => Role.createEmptyRole();

        public RoleData CreateSetRole(int address, (int, int) boardPos, Random rand, Maybe<RoleData> _true_self, SerializableDictionary<string,SpecialFlagData> _special_flags)
            => Role.createRole(address, new UnityEngine.Vector2Int(boardPos.Item1, boardPos.Item2), rand, _true_self, _special_flags);

        public RoleData disguiseFromSave(RoleDataSave _save, Random _rand)
            => _save.disguiseFromSave(_rand);

        public RoleData fromSave(RoleSave _save, Random _rand)
            => _save.fromSave(_rand);
    }

    public class PluginInitialiser(List<IDuperyPlugin> Plugins, Dictionary<IDuperyPlugin,string> plugin_paths, PreInitCore pre, InitCore init, PostInitCore post)
    {
        List<IDuperyPlugin> disabled_plugins = [];

        public bool getIsPluginDisabled(IDuperyPlugin _plugin) => disabled_plugins.Contains(_plugin);

        public List<IDuperyPlugin> GetPluginList() => Plugins;

        public string getPathToPlugin(IDuperyPlugin _plugin) => plugin_paths[_plugin];

        public const string disabled_dir_name = "disabled";

        internal void DisableWorkshopPlugin(IDuperyPlugin _plugin) => DisablePlugin(_plugin, false);

        internal void EnableWorkshopPlugin(IDuperyPlugin _plugin) => EnablePlugin(_plugin, false);

        internal void DisablePlugin(IDuperyPlugin _plugin, bool _move_file = true)
        {
            if (plugin_paths.ContainsKey(_plugin) && File.Exists(plugin_paths[_plugin]) && !disabled_plugins.Contains(_plugin))
            {
                if (_move_file)
                {
                    string old_path = plugin_paths[_plugin];
                    string new_path = Path.Combine(Path.GetDirectoryName(old_path), disabled_dir_name, Path.GetFileName(old_path));
                    if (File.Exists(new_path)) File.Delete(new_path);
                    if (!Directory.Exists(Path.GetDirectoryName(new_path))) Directory.CreateDirectory(Path.GetDirectoryName(new_path));
                    File.Move(old_path, new_path);
                    plugin_paths[_plugin] = new_path;
                }
                disabled_plugins.Add(_plugin);
                return;
            }
            Logger.LogError($"Unable to disable plugin: {_plugin.PluginName}");
        }

        internal void EnablePlugin(IDuperyPlugin _plugin, bool _move_file = true)
        {
            if (plugin_paths.ContainsKey(_plugin) && File.Exists(plugin_paths[_plugin]) && disabled_plugins.Contains(_plugin))
            {
                if (_move_file)
                {
                    string old_path = plugin_paths[_plugin];
                    string new_path = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(old_path),"..",Path.GetFileName(old_path)));
                    if (File.Exists(new_path)) File.Delete(new_path);
                    File.Move(old_path, new_path);
                    plugin_paths[_plugin] = new_path;
                }
                disabled_plugins.Remove(_plugin);
                return;
            }
            Logger.LogError($"Unable to enable plugin: {_plugin.PluginName}");
        }

        

        internal void DoPreInit()
        {
            Plugins.Where(_e => !disabled_plugins.Contains(_e)).ToList().ForEach(p => p.PreInit(pre,getPathToPlugin(p)));
        }

        internal void DoInit()
        {
            Plugins.Where(_e => !disabled_plugins.Contains(_e)).ToList().ForEach(p => p.Init(init));
        }

        internal void DoPostInit()
        {
            Plugins.Where(_e => !disabled_plugins.Contains(_e)).ToList().ForEach(p => p.PostInit(post));
        }
    }
}
