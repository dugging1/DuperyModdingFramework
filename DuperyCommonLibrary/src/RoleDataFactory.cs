using System;
using GRGLib.Maybe;
using GRGLib.Serializable;

namespace DMF_Lib;

public interface IRoleDataFactory
{
    RoleData CreateEmpty();
    RoleData CreateSetRole(int address, (int, int) boardPos, Random rand, Maybe<RoleData> _true_self, SerializableDictionary<string, SpecialFlagData> _special_flags);
    RoleData fromSave(Save.RoleSave _save, System.Random _rand);
    RoleData disguiseFromSave(Save.RoleDataSave _save, System.Random _rand);
}
