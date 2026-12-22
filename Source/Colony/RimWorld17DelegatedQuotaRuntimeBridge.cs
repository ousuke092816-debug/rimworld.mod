using System;
using System.Collections.Generic;
using RimWorld.Planet;
using Verse;

namespace Inheritance.Colony
{
    // Each entry is a canonical, integrity-checked model snapshot for one colony.
    public sealed class RimWorld17DelegatedQuotaRuntimeBridge : WorldComponent
    {
        private List<string> snapshots = new List<string>();

        public RimWorld17DelegatedQuotaRuntimeBridge(World world) : base(world) { }

        public static RimWorld17DelegatedQuotaRuntimeBridge Current
        {
            get { return Find.World == null ? null : Find.World.GetComponent<RimWorld17DelegatedQuotaRuntimeBridge>(); }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref snapshots, "INH_DelQuota_Snapshots", LookMode.Value);
            if (snapshots == null) snapshots = new List<string>();
            if (Scribe.mode == LoadSaveMode.PostLoadInit) ValidateSnapshots(snapshots);
        }

        public static void ValidateSnapshots(IEnumerable<string> values)
        {
            if (values == null) throw new ArgumentNullException("values");
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (string value in values)
            {
                DelegatedColonyQuotaAndCrisisModel model = DelegatedColonyQuotaAndCrisisModel.FromXml(value);
                if (!ids.Add(model.ColonyId)) throw new ArgumentException("Duplicate colony ID.", "values");
            }
        }

        // Equivalent to repeated AdvanceDay, including the three-level saturation.
        public static DelegatedColonyQuotaAndCrisisModel Synchronize(DelegatedColonyQuotaAndCrisisModel model, int day)
        {
            if (model == null) throw new ArgumentNullException("model");
            if (day < model.Day) throw new ArgumentOutOfRangeException("day");
            long firstCrisis = Int64.MaxValue;
            foreach (DelegatedQuota quota in model.Quotas)
            {
                if (quota.Delivered < quota.Target)
                {
                    long threshold = (long)quota.DueDay + model.EscalationDelayDays;
                    if (threshold < firstCrisis) firstCrisis = threshold;
                }
            }
            long firstDay = (long)model.Day + 1;
            long calmEnd = Math.Min((long)day, firstCrisis - 1);
            long calmDays = Math.Max(0L, calmEnd - firstDay + 1);
            int level = (int)Math.Max(0L, (long)model.CrisisLevel - calmDays);
            long crisisDays = Math.Max(0L, (long)day - Math.Max(firstDay, firstCrisis) + 1);
            level = (int)Math.Min(3L, (long)level + crisisDays);
            return new DelegatedColonyQuotaAndCrisisModel(model.ColonyId, day, level, model.EscalationDelayDays, model.Dlcs, model.Quotas);
        }

        public static DelegatedColonyQuotaAndCrisisModel RecordDelivery(DelegatedColonyQuotaAndCrisisModel model, string quotaId, int amount, int day)
        {
            return Synchronize(model, day).Deliver(quotaId, amount);
        }

        private static int GameDay()
        {
            if (Find.TickManager == null) throw new InvalidOperationException("Game clock is unavailable.");
            return Math.Max(0, Find.TickManager.TicksGame / 60000);
        }

        private int IndexOf(string colonyId)
        {
            DelegatedColonyQuotaAndCrisisModel.CheckText(colonyId, "colonyId");
            for (int i = 0; i < snapshots.Count; i++)
                if (DelegatedColonyQuotaAndCrisisModel.FromXml(snapshots[i]).ColonyId == colonyId) return i;
            return -1;
        }

        public DelegatedColonyQuotaAndCrisisModel Get(string colonyId)
        {
            int index = IndexOf(colonyId);
            if (index < 0) return null;
            DelegatedColonyQuotaAndCrisisModel model = Synchronize(DelegatedColonyQuotaAndCrisisModel.FromXml(snapshots[index]), GameDay());
            snapshots[index] = model.ToXml();
            return model;
        }

        public void Put(DelegatedColonyQuotaAndCrisisModel model)
        {
            if (model == null) throw new ArgumentNullException("model");
            model = Synchronize(model, GameDay());
            int index = IndexOf(model.ColonyId);
            if (index < 0) snapshots.Add(model.ToXml());
            else snapshots[index] = model.ToXml();
        }

        public DelegatedColonyQuotaAndCrisisModel Deliver(string colonyId, string quotaId, int amount)
        {
            DelegatedColonyQuotaAndCrisisModel model = Get(colonyId);
            if (model == null) throw new ArgumentException("Unknown colony.", "colonyId");
            model = model.Deliver(quotaId, amount);
            Put(model);
            return model;
        }

        public override void WorldComponentTick()
        {
            base.WorldComponentTick();
            if (Find.TickManager == null || Find.TickManager.TicksGame % 60000 != 0) return;
            int day = GameDay();
            for (int i = 0; i < snapshots.Count; i++)
                snapshots[i] = Synchronize(DelegatedColonyQuotaAndCrisisModel.FromXml(snapshots[i]), day).ToXml();
        }
    }
}
