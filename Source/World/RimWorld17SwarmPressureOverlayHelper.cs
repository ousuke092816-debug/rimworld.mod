using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Inheritance.World
{
    // Stateless projection: callers supply current atlas data and own its refresh lifecycle.
    public static class RimWorld17SwarmPressureOverlayHelper
    {
        public static WorldAtlasSafetyHeatMapModel CreateModel(
            IEnumerable<AtlasSafetySite> cities, IEnumerable<AtlasSafetyRoad> roads,
            IEnumerable<string> dlcs, int pressureWeight, int hazardWeight)
        {
            if (cities == null) throw new ArgumentNullException("cities");
            if (roads == null) roads = new AtlasSafetyRoad[0];
            if (dlcs == null) dlcs = new string[0];
            return new WorldAtlasSafetyHeatMapModel(cities, roads, dlcs, pressureWeight, hazardWeight);
        }

        public static int CalculateSafety(AtlasSafetySite site, int pressureWeight, int hazardWeight)
        {
            if (site == null) throw new ArgumentNullException("site");
            return site.Safety(pressureWeight, hazardWeight);
        }

        public static int CalculateDanger(AtlasSafetySite site, int pressureWeight, int hazardWeight)
        {
            return 100 - CalculateSafety(site, pressureWeight, hazardWeight);
        }

        // Green to amber to red; transparent is reserved for unavailable data.
        public static Color32 DangerColor(int danger)
        {
            if (danger < 0 || danger > 100) throw new ArgumentOutOfRangeException("danger");
            if (danger <= 50)
                return new Color32((byte)(74 + (166 * danger + 25) / 50),
                    (byte)(198 + (6 * danger + 25) / 50),
                    (byte)(112 - (44 * danger + 25) / 50), 100);
            int high = danger - 50;
            return new Color32((byte)(240 - (14 * high + 25) / 50),
                (byte)(204 - (132 * high + 25) / 50),
                (byte)(68 - (2 * high + 25) / 50), 100);
        }

        public static Color32 PressureColor(int pressure)
        {
            if (pressure < 0 || pressure > 100) throw new ArgumentOutOfRangeException("pressure");
            return new Color32(168, 86, 222, (byte)((114 * pressure + 50) / 100));
        }

        public static string FormatLabel(AtlasSafetySite site, int pressureWeight, int hazardWeight, bool japanese)
        {
            if (site == null) throw new ArgumentNullException("site");
            int danger = CalculateDanger(site, pressureWeight, hazardWeight);
            return site.Id + (japanese ? " — 危険度 " : " — Danger ") +
                danger.ToString(CultureInfo.InvariantCulture) + "/100" +
                (japanese ? "・還元群圧力 " : " | Reduction Swarm pressure ") +
                site.SwarmPressure.ToString(CultureInfo.InvariantCulture) + "/100";
        }

        public static bool TryGetCity(WorldAtlasSafetyHeatMapModel model, string cityId,
            out AtlasSafetySite site, out Color32 color)
        {
            site = null;
            color = new Color32(0, 0, 0, 0);
            if (model == null || String.IsNullOrEmpty(cityId)) return false;
            foreach (AtlasSafetySite candidate in model.Cities)
            {
                if (String.Equals(candidate.Id, cityId, StringComparison.Ordinal))
                {
                    site = candidate;
                    color = DangerColor(CalculateDanger(candidate, model.PressureWeight, model.HazardWeight));
                    return true;
                }
            }
            return false;
        }
    }
}
