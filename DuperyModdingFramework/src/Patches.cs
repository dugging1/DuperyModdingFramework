using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using BepInEx;
using DMF_Lib;
using DuperyModdingFramework.Internal;
using GRGLib.Extensions.Collections;
using GRGLib.Maybe;
using GRGLib.Serializable;
using HarmonyLib;
using Tomlyn.Model;
using UnityEngine;
using UnityEngine.XR;

namespace DuperyModdingFramework;

// Extend Keywords Enum w/ new registered roles

class Patches
{
    //Return false skips original code.
    static bool isModdedRole<T>(ref T _result, Roles r, Func<ID, T> OnModded)
    {
        if (isModdedCheck(r))
        {
            ID id = RegistryRepo.RoleEnumValue.ReverseLookup((int)r);
            _result = OnModded(id);
            return false;
        }
        return true;
    }

    internal static bool isModdedCheck(Roles _r) => (int)_r >= Enum.GetValues(typeof(Roles)).Length && (int)_r < 10000;

    [HarmonyPatch(typeof(CaseHelper), "createEmptyRole")]
    [HarmonyPrefix]
    static bool createEmptyRole(ref RoleData __result, Roles _role)
     => isModdedRole(ref __result, _role,
     id => RegistryRepo.RoleData.Lookup(id).RoleFactory.CreateEmpty());

    [HarmonyPatch(typeof(CaseHelper), "getClassificationFromRoleType")]
    [HarmonyPrefix]
    static bool getClassificationFromRoleType(ref RoleClassifications __result, Roles _role)
        => isModdedRole(ref __result, _role,
        id => RegistryRepo.RoleData.Lookup(id).StartingClassification);


#pragma warning disable Harmony003 // Harmony non-ref patch parameters modified
    [HarmonyPatch(typeof(CaseHelper), "fromSave", [typeof(Save.RoleSave), typeof(System.Random)])]
    [HarmonyPrefix]
    static bool fromSave(ref RoleData __result, Save.RoleSave _save, System.Random _rand)
        => isModdedRole(ref __result, _save.data.role,
            id => RegistryRepo.RoleData.Lookup(id).RoleFactory.fromSave(_save,_rand));

    [HarmonyPatch(typeof(CaseHelper), "disguiseFromSave", [typeof(Save.RoleDataSave), typeof(System.Random)])]
    [HarmonyPrefix]
    static bool disguiseFromSave(ref RoleData __result, Save.RoleDataSave _save, System.Random _rand)
        => isModdedRole(ref __result, _save.role,
            id => RegistryRepo.RoleData.Lookup(id).RoleFactory.disguiseFromSave(_save, _rand));

    [HarmonyPatch(typeof(CaseHelper), "createRole")]
    [HarmonyPrefix]
    static bool createRole(ref RoleData __result, Roles _role, int _address, Vector2Int _board_pos, System.Random _rand, Maybe<RoleData> _true_self, SerializableDictionary<string, SpecialFlagData> _special_flags)
        => isModdedRole(ref __result, _role,
            id => RegistryRepo.RoleData.Lookup(id).RoleFactory.CreateSetRole(_address, (_board_pos.x, _board_pos.y), _rand, _true_self, _special_flags));
#pragma warning restore Harmony003 // Harmony non-ref patch parameters modified

    [HarmonyPatch(typeof(RoleHelper), "isClockRole")]
    [HarmonyPrefix]
    static bool isClockRole(ref bool __result, Roles _role)
        => isModdedRole(ref __result, _role,
            id => RegistryRepo.RoleData.Lookup(id).RegionTier.Keys.Contains(BaseGameIDs.RegionClock)// RegistryRepo.RoleRegions.Lookup(id).Contains(Regions.CLOCK)
                || isRoleGeneric(id)
            );

    [HarmonyPatch(typeof(RoleHelper), "isDocksRole")]
    [HarmonyPrefix]
    static bool isDocksRole(ref bool __result, Roles _role)
        => isModdedRole(ref __result, _role,
            id => RegistryRepo.RoleData.Lookup(id).RegionTier.Keys.Contains(BaseGameIDs.RegionDocks)
                || isRoleGeneric(id)
        );

    [HarmonyPatch(typeof(RoleHelper), "isCasinoRole")]
    [HarmonyPrefix]
    static bool isCasinoRole(ref bool __result, Roles _role)
        => isModdedRole(ref __result, _role,
            id => RegistryRepo.RoleData.Lookup(id).RegionTier.Keys.Contains(BaseGameIDs.RegionCasino)
                || isRoleGeneric(id)
        );

    internal static bool isRoleGeneric(ID id)
    {
        var r = RegistryRepo.RoleData.Lookup(id);
        HashSet<ID> Regions = [.. r.RegionTier.Keys];
        return Regions.Contains(BaseGameIDs.RegionBackAlley) && Regions.Contains(BaseGameIDs.RegionCasino) && Regions.Contains(BaseGameIDs.RegionClock) && Regions.Contains(BaseGameIDs.RegionDocks);
    }

    [HarmonyPatch(typeof(RoleHelper), "isGenericRole")]
    [HarmonyPrefix]
    static bool isGenericRole(ref bool __result, Roles _role)
        => isModdedRole(ref __result, _role, isRoleGeneric);

    [HarmonyPatch(typeof(RoleHelper), "isInnocent")]
    [HarmonyPrefix]
    static bool isInnocent(ref bool __result, Roles _role)
        => isModdedRole(ref __result, _role,
            id => RegistryRepo.RoleData.Lookup(id).StartingClassification == RoleClassifications.INNOCENT);

    [HarmonyPatch(typeof(RoleHelper), "isMeddler")]
    [HarmonyPrefix]
    static bool isMeddler(ref bool __result, Roles _role)
        => isModdedRole(ref __result, _role,
            id => RegistryRepo.RoleData.Lookup(id).StartingClassification == RoleClassifications.MEDDLER);

    [HarmonyPatch(typeof(RoleHelper), "isUnderling")]
    [HarmonyPrefix]
    static bool isUnderling(ref bool __result, Roles _role)
        => isModdedRole(ref __result, _role,
            id => RegistryRepo.RoleData.Lookup(id).StartingClassification == RoleClassifications.UNDERLING);

    [HarmonyPatch(typeof(RoleHelper), "isTraitor")]
    [HarmonyPrefix]
    static bool isTraitor(ref bool __result, Roles _role)
        => isModdedRole(ref __result, _role,
            id => RegistryRepo.RoleData.Lookup(id).StartingClassification == RoleClassifications.TRAITOR);

    [HarmonyPatch(typeof(RoleHelper), nameof(RoleHelper.isTest))]
    [HarmonyPrefix]
    static bool isTest(ref bool __result, Roles _role)
        => isModdedRole(ref __result, _role,
            id => false);

    [HarmonyPatch(typeof(RoleVisualDataSO), "getRoleIconSprite")]
    [HarmonyPrefix]
    static bool getRoleIconSprite(ref Sprite __result, Roles _role)
    {
        if ((int)_role >= Enum.GetValues(typeof(Roles)).Length && (int)_role < 10000)
        {
            ID id = RegistryRepo.RoleEnumValue.ReverseLookup((int)_role);
            if (RegistryRepo.RoleData.Lookup(id).SpriteID.is_some)
            {
                __result = RegistryRepo.Sprites.Lookup(RegistryRepo.RoleData.Lookup(id).SpriteID.value);
                return false;
            }
        }
        return true;
    }

    [HarmonyPatch(typeof(RoleHelper), nameof(RoleHelper.getRoleList), [typeof(Func<Roles, bool>), typeof(bool)])]
    [HarmonyPrefix]
    static bool getRoleList(ref List<Roles> __result, Func<Roles, bool> _predicate, bool _allow_test)
    {
        DuperyModdingFramework.Logger.LogInfo("Making role list.");
        List<Roles> ret = new();
        ret.addAll<Roles>();
        ret.AddRange(RegistryRepo.RoleEnumValue.KeyValue.Select(
            kv =>
            {
                DuperyModdingFramework.Logger.LogInfo($"Adding role with ID: {kv.Key}");
                return (Roles)kv.Value;
            }
        ));
        DuperyModdingFramework.Logger.LogInfo($"Total Role List has length: {ret.Count}");
        ret = ret.Where(_predicate).toListSafe();
        if (!_allow_test)
        {
            CollectionsExtension.removeAll(ret, RoleHelper.isTest);
        }
        DuperyModdingFramework.Logger.LogInfo($"Reduced role list has length: {ret.Count}");
        __result = ret;
        return false;
    }

    [HarmonyPatch(typeof(GameHandler), "OnDestroy")]
    [HarmonyPrefix]
    static void OnDestroy(GameHandler __instance)
    {
        if (__instance == null)
        {
            DuperyModdingFramework.Logger.LogInfo("Something strange is going on while trying to exit!");
        } else {
            if (__instance == GameHandler.instance)
            {

                DuperyModdingFramework.Logger.LogInfo("Instance Match about to Destroy itself! Game is trying to close! Lets get outta here!");
                Process.GetCurrentProcess().Kill();
            }
        }        
    }
}