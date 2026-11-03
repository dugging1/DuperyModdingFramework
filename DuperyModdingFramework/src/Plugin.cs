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
using GRGLib.Maybe;
using GRGLib.Serializable;
using HarmonyLib;
using Nodes.Logic;
using UnityEngine.SceneManagement;

namespace DuperyModdingFramework;


[BepInPlugin("dgging.DuperyModdingFramework", "Dupery Modding Framework", FrameworkVersion)]
[BepInProcess("Dupery.exe")]
public class DuperyModdingFramework : BaseUnityPlugin, PreInitCore, InitCore, PostInitCore
{
    public const string FrameworkVersion = "0.0.5";
    internal static new ManualLogSource Logger;
    internal new FrameworkConfig Config = new(Path.GetFullPath("."));
    private static DuperyModdingFramework instance = null;
    public static DuperyModdingFramework Instance { get => instance; }

    public static GameState GameState { get => GameHandler.State; }
    public static RegionsSO RegionsData { get => GameHandler.instance.regions_data; }


    public static PluginInitialiser PluginSetup;

    private void Awake()
    {
        if (instance is not null)
            throw new Exception("Two instance of DMF?");
        instance = this;

        Logger = base.Logger;
        Logger.LogInfo($"Dupery Modding Framework loaded with version: {FrameworkVersion}");


        patchMethods();
        RegistryRepo.RegionData.Register(BaseGameIDs.RegionClock, new RegionData(
            () => getInitialRolesFromRegion(GetRegionData(CaseType.CLOCK)),
            () => getTierUpRolesFromRegion(GetRegionData(CaseType.CLOCK)),
            () => getNonePrimeSetsRolesFromRegion(GetRegionData(CaseType.CLOCK))
        ));
        RegistryRepo.RegionData.Register(BaseGameIDs.RegionDocks, new RegionData(
            () => getInitialRolesFromRegion(GetRegionData(CaseType.DOCKS)),
            () => getTierUpRolesFromRegion(GetRegionData(CaseType.DOCKS)),
            () => getNonePrimeSetsRolesFromRegion(GetRegionData(CaseType.DOCKS))
        ));
        RegistryRepo.RegionData.Register(BaseGameIDs.RegionCasino, new RegionData(
            () => getInitialRolesFromRegion(GetRegionData(CaseType.CASINO)),
            () => getTierUpRolesFromRegion(GetRegionData(CaseType.CASINO)),
            () => getNonePrimeSetsRolesFromRegion(GetRegionData(CaseType.CASINO))
        ));
        RegistryRepo.RegionData.Register(BaseGameIDs.RegionBackAlley, new RegionData(
            () => getInitialRolesFromRegion(GetRegionData(CaseType.BACK_ALLEYS)),
            () => getTierUpRolesFromRegion(GetRegionData(CaseType.BACK_ALLEYS)),
            () => getNonePrimeSetsRolesFromRegion(GetRegionData(CaseType.BACK_ALLEYS))
        ));

        SceneManager.sceneLoaded += OnSceneLoaded;

        Logger.LogInfo("Loading mods.");
        LoadPlugins();
        Logger.LogInfo("Finished loading plugins.");

        Logger.LogInfo("Starting plugin Pre-Initialisation.");
        PluginSetup.DoPreInit();

        Logger.LogInfo("Starting plugin Initialisation.");
        PluginSetup.DoInit();
    }

    private void OnSceneLoaded(Scene s, LoadSceneMode mode)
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
    }

    private void RegisterVanillaRoles()
    {
        Logger.LogInfo("Getting base game role dictionary.");
        var f = typeof(BaseGameIDs).GetField("BaseGameRoles", BindingFlags.Static | BindingFlags.NonPublic);
        Dictionary<Roles, ID> baseGameLookup = (Dictionary<Roles, ID>)f.GetValue(null);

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
        List<Roles> initialRoles = data.GetInitialRoles().Select(g => g.getSetRoles()).Aggregate(new List<Roles>(), (acc, x) => { acc.AddRange(x); return acc; });
        foreach (Roles initRole in initialRoles)
        {
            ID roleID = BaseGameIDs.GetBaseGameID(initRole);
            RegistryRepo.RoleData.Lookup(roleID).RegionTier[region] = 0;
        }

        Logger.LogInfo($"Collecting base game non-prime roles from region {region}.");
        List<Roles> nonPrime = data.GetNonePrimeSets().Select(g => g.getSetRoles()).Aggregate(new List<Roles>(), (acc, x) => { acc.AddRange(x); return acc; });
        foreach (Roles np in nonPrime)
        {
            ID roleID = BaseGameIDs.GetBaseGameID(np);
            RegistryRepo.RoleData.Lookup(roleID).RegionTier[region] = 1;
        }

        Logger.LogInfo($"Collecting base game tier-up roles from region {region}.");
        List<List<Roles>> tierUp = [.. data.GetTierUpRoles().Select(tiers =>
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
    }

    public static RegionDataSO GetRegionData(CaseType ct)
    {
        if (ct == CaseType.CLOCK || ct == CaseType.DOCKS || ct == CaseType.CASINO || ct == CaseType.BACK_ALLEYS)
        {
            return RegionsData[ct];
        }
        else
        {
            throw new NotImplementedException("Custom Regions not yet available (DuperyModdingFramework.GetRegionData)");
        }
    }

    protected static List<RoleSetsGraph> getInitialRolesFromRegion(RegionDataSO RegionData)
    {
        var iSets = typeof(RegionDataSO).GetField("initial_sets", BindingFlags.Instance | BindingFlags.NonPublic);
        return (List<RoleSetsGraph>)iSets.GetValue(RegionData);
    }

    protected static List<List<RoleSetsGraph>> getTierUpRolesFromRegion(RegionDataSO RegionData)
    {
        var iSets = typeof(RegionDataSO).GetField("tier_up_sets", BindingFlags.Instance | BindingFlags.NonPublic);
        return [.. ((List<ListStruct<RoleSetsGraph>>)iSets.GetValue(RegionData)).Select(l => l.list)];
    }

    protected static List<RoleSetsGraph> getNonePrimeSetsRolesFromRegion(RegionDataSO RegionData)
    {
        var iSets = typeof(RegionDataSO).GetField("none_prime_sets", BindingFlags.Instance | BindingFlags.NonPublic);
        return (List<RoleSetsGraph>)iSets.GetValue(RegionData);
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
                            sGraph.Add(new RoleSetsGraph());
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
    }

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


    void LoadPlugins()
    {
        IEnumerable<IDuperyPlugin> plugins = GetDuperyPlugins(GetPluginAssemblies(Config));
        if (!PluginDepsSatisfied(plugins))
        {
            // TODO: Good error message.
            throw new Exception("Plugin is missing dependencies.");
        }
        Logger.LogInfo($"Loaded {plugins.Count()} with all dependencies satisfied.");
        if (!plugins.Any())
        {
            Logger.LogInfo("No plugins loaded. Ending initialisation process.");
            return;
        }
        Logger.LogInfo("Starting Dependency sorting.");
        List<IDuperyPlugin> sortedPlugins = SortByDependencies(plugins);

        PluginSetup = new PluginInitialiser(sortedPlugins, this, this, this);
    }

    static IEnumerable<Assembly> GetPluginAssemblies(FrameworkConfig Config)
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
                    yield return Assembly.LoadFile(Path.GetFullPath(f));
                }
            }
        }
    }

    static IEnumerable<IDuperyPlugin> GetDuperyPlugins(IEnumerable<Assembly> assemblies)
        => assemblies.SelectMany(a =>
            a.GetTypes().Where(
                t => t.IsClass
                    && !t.IsAbstract
                    && typeof(IDuperyPlugin).IsAssignableFrom(t)
            )
        .Select(cls => (IDuperyPlugin)Activator.CreateInstance(cls)));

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

        public RoleData CreateSetRole(int address, (int, int) boardPos, Random rand, Maybe<RoleData> _true_self)
            => Role.createRole(address, new UnityEngine.Vector2Int(boardPos.Item1, boardPos.Item2), rand, _true_self);
    }

    public class PluginInitialiser(List<IDuperyPlugin> Plugins, PreInitCore pre, InitCore init, PostInitCore post)
    {
        internal void DoPreInit()
        {
            Plugins.ForEach(p => p.PreInit(pre));
        }

        internal void DoInit()
        {
            Plugins.ForEach(p => p.Init(init));
        }

        internal void DoPostInit()
        {
            Plugins.ForEach(p => p.PostInit(post));
        }
    }
}
