using System;
using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Inheritance.Colony
{
    public sealed class ParoleRuntimeOffer : IExposable
    {
        public Pawn prisoner;
        public Faction faction;
        public string snapshot;
        public int outcome;

        public void ExposeData()
        {
            Scribe_References.Look(ref prisoner, "INH_ParoleRt_prisoner");
            Scribe_References.Look(ref faction, "INH_ParoleRt_faction");
            Scribe_Values.Look(ref snapshot, "INH_ParoleRt_snapshot");
            Scribe_Values.Look(ref outcome, "INH_ParoleRt_outcome", 0);
        }
    }

    public sealed class RimWorld17PrisonerParoleRuntimeBridge : WorldComponent
    {
        private List<ParoleRuntimeOffer> offers = new List<ParoleRuntimeOffer>();

        public RimWorld17PrisonerParoleRuntimeBridge(World world) : base(world) { }

        public static RimWorld17PrisonerParoleRuntimeBridge Current
        {
            get { return Find.World == null ? null : Find.World.GetComponent<RimWorld17PrisonerParoleRuntimeBridge>(); }
        }

        public IList<ParoleRuntimeOffer> Offers { get { return offers.AsReadOnly(); } }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref offers, "INH_ParoleRt_offers", LookMode.Deep);
            if (offers == null) offers = new List<ParoleRuntimeOffer>();
        }

        public static PrisonerParoleAndRansomOfferModel Assess(string prisonerId, string factionId,
            int ransom, int requestedRansom, int goodwill, int trust, int priorOffenses,
            int security, bool parole, IEnumerable<string> dlcs)
        {
            return new PrisonerParoleAndRansomOfferModel(prisonerId, factionId, ransom,
                requestedRansom, goodwill, trust, priorOffenses, security, parole, dlcs);
        }

        public static bool Accepted(PrisonerParoleAndRansomOfferModel offer, int roll)
        {
            if (offer == null) throw new ArgumentNullException("offer");
            if (roll < 0 || roll >= 100) throw new ArgumentOutOfRangeException("roll");
            return roll < offer.AcceptanceChance;
        }

        public ParoleRuntimeOffer CreateOffer(Pawn prisoner, Faction faction, int ransom,
            int requestedRansom, int trust, int priorOffenses, int security, bool parole,
            IEnumerable<string> dlcs)
        {
            if (prisoner == null) throw new ArgumentNullException("prisoner");
            if (faction == null) throw new ArgumentNullException("faction");
            if (prisoner.Dead || !prisoner.IsPrisonerOfColony) throw new ArgumentException("Pawn must be a living colony prisoner.", "prisoner");
            if (Faction.OfPlayer == null || faction == Faction.OfPlayer) throw new ArgumentException("A non-player faction is required.", "faction");
            foreach (ParoleRuntimeOffer existing in offers)
                if (existing != null && existing.prisoner == prisoner && existing.outcome == 0)
                    throw new InvalidOperationException("A pending offer already exists for this prisoner.");
            PrisonerParoleAndRansomOfferModel model = Assess(prisoner.GetUniqueLoadID(), faction.GetUniqueLoadID(),
                ransom, requestedRansom, faction.GoodwillWith(Faction.OfPlayer), trust, priorOffenses, security, parole, dlcs);
            ParoleRuntimeOffer result = new ParoleRuntimeOffer();
            result.prisoner = prisoner;
            result.faction = faction;
            result.snapshot = model.ToXml();
            offers.Add(result);
            return result;
        }

        public bool ResolveOffer(ParoleRuntimeOffer offer, int roll)
        {
            if (offer == null) throw new ArgumentNullException("offer");
            if (!offers.Contains(offer) || offer.outcome != 0) throw new InvalidOperationException("Offer is not pending.");
            if (offer.prisoner == null || offer.prisoner.Dead || !offer.prisoner.IsPrisonerOfColony || offer.faction == null)
                throw new InvalidOperationException("Offer target is no longer available.");
            PrisonerParoleAndRansomOfferModel model = PrisonerParoleAndRansomOfferModel.FromXml(offer.snapshot);
            if (model.PrisonerId != offer.prisoner.GetUniqueLoadID() || model.FactionId != offer.faction.GetUniqueLoadID())
                throw new InvalidOperationException("Offer target does not match its snapshot.");
            bool accepted = Accepted(model, roll);
            offer.outcome = accepted ? 1 : 2;
            return accepted;
        }
    }
}

