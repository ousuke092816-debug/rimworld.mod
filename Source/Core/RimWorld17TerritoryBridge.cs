using System;
using System.Collections.Generic;

namespace Inheritance.Core
{
    public static class RimWorld17TerritoryBridge
    {
        // Only transient values cross this boundary. No Map, World or component is retained.
        public static Action<List<int>> CollectDelegatedTiles;
    }
}