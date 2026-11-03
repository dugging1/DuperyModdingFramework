using System;
using System.Collections.Generic;
using Nodes.Logic;

namespace DMF_Lib;

public record struct RegionData(
    Func<List<RoleSetsGraph>> GetInitialRoles,
    Func<List<List<RoleSetsGraph>>> GetTierUpRoles,
    Func<List<RoleSetsGraph>> GetNonePrimeSets
);
