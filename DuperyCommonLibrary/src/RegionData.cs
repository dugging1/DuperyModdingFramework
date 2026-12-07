using System;
using System.Collections.Generic;
using GRGLib.Maybe;
using Nodes.Logic;

namespace DMF_Lib;

public record struct RegionData(
    Func<Maybe<List<RoleSetsGraph>>> GetInitialRoles,
    Func<Maybe<List<List<RoleSetsGraph>>>> GetTierUpRoles,
    Func<Maybe<List<RoleSetsGraph>>> GetNonePrimeSets
);
