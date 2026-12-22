using System.Collections.Generic;
using K = Inheritance.Core.HubKey;

namespace Inheritance.Core
{
    public static class HubGoals
    {
        public static List<K> Choose(int sieges, int alerts, int letters, bool danger, bool settled, int day)
        {
            var list = new List<K>();
            if (!settled) list.Add(K.AimStart);
            if (sieges > 0) list.Add(K.AimRelief);
            if (alerts > 0) list.Add(K.AimFood);
            if (danger) list.Add(K.AidPlan);
            if (letters > 0) list.Add(K.AimDiplomacy);
            if (day <= 1) list.Add(K.AimNation);
            if (settled) list.Add(K.AimGrowth);
            if (day > 1) list.Add(K.AimLegacy);
            return list.Count > 3 ? list.GetRange(0, 3) : list;
        }

        public static K Target(K key)
        {
            switch (key)
            {
                case K.AimRelief: return K.Relief;
                case K.AimFood: return K.Sites;
                case K.AidPlan: return K.Threat;
                case K.AimDiplomacy: return K.Exchange;
                case K.AimNation: return K.Powers;
                case K.AimLegacy: return K.Goals;
                default: return K.Growth;
            }
        }
    }
}
