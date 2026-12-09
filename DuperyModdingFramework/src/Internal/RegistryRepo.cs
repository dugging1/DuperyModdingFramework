using System;
using System.Collections.Generic;
using DMF_Lib;
using DuperyModdingFramework.Internal;
using Leads;
using UnityEngine;

namespace DuperyModdingFramework.Internal;

internal static class RegistryRepo
{
    /// <summary>
    /// Plugin ID -> Plugin
    /// </summary>
    internal static Registry<IDuperyPlugin> Plugins = new();
    /// <summary>
    /// Role ID -> RoleMeta Data
    /// </summary>
    internal static Registry<RoleMetaData> RoleData = new();

    internal static int NextRoleEnumValue = Enum.GetValues(typeof(Roles)).Length;
    /// <summary>
    /// Role ID -> Role Enum Value (as int)
    /// </summary>
    internal static IntRegistry RoleEnumValue = new();


    // When a role is registered with RoleData, an empty hashset should be added here.
    // internal static Registry<HashSet<Regions>> RoleRegions = new();
    // internal static Registry<HashSet<Regions>> RoleStartingRegions = new();

    /// <summary>
    /// Role ID -> Region Data
    /// For patching RoleHelper methods.
    /// </summary>
    // internal static Registry<RoleRegionData> RoleRegionData = new();

    /// <summary>
    /// Lead ID -> Lead
    /// </summary>
    internal static Registry<Lead> Leads = new();

    /// <summary>
    /// Region ID -> Set of Leads
    /// </summary>
    internal static Registry<HashSet<Lead>> RegionLeadChoiceAdditions = new();

    /// <summary>
    /// Sprite ID -> Sprite
    /// Likely: Role ID -> Sprite
    /// </summary>
    internal static Registry<Sprite> Sprites = new();

    /// <summary>
    /// Config ID -> Config
    /// Likely: Plugin ID -> Config
    /// </summary>
    internal static Registry<IConfigHandler> ConfigFiles = new();


    internal static Registry<RegionData> RegionData = new();

    internal static void ResetRepo() {
        Plugins.Clear(); 
        RoleData.Clear(); 
        NextRoleEnumValue = Enum.GetValues(typeof(Roles)).Length;
        RoleEnumValue.Clear();
        Leads.Clear();
        RegionLeadChoiceAdditions.Clear();
        Sprites.Clear();
        ConfigFiles.Clear();
        RegionData.Clear();
        
    }

}
