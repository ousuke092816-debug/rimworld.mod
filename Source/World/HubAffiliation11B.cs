using System;
using Inheritance.Core;
using K = Inheritance.Core.HubKey;
using Government11 = Inheritance.World.RimWorld17TerritoryGovernanceAndIndependenceController;

namespace Inheritance.World
{
    internal sealed partial class HubPresenter
    {
        partial void Government(HubFrame f, bool details, ref bool connected)
        {
            if (!Government11.Active) return;
            connected = true;
            var state = Government11.Instance.State;
            string label = f.T(state.Founded ? K.Founded : K.Free);
            if (state.Bound && TerritoryGovernanceState.Nation(state.Patron))
                label = f.T(state.Status == Affiliation.Member ? K.Joined : K.Patron, CanonicalCultureNames.Get(state.Patron, ja));
            if (!details)
            {
                f.Line(K.GoalText, label, delegate { nav.Select(K.Allegiance); }, -1);
                return;
            }
            f.Note(K.GoalText, f.T(K.Identity), label);
            if (TerritoryGovernanceState.Nation(state.Owner)) f.Note(K.Local, CanonicalCultureNames.Get(state.Owner, ja));
            K phase = K.Open;
            switch (state.Phase)
            {
                case Sovereignty.Negotiating: phase = K.Negotiating; break;
                case Sovereignty.War: phase = K.War; break;
                case Sovereignty.Purchased: phase = K.Purchased; break;
                case Sovereignty.Defended: phase = K.Defended; break;
            }
            f.Note(phase);
            if (state.Home >= 0) f.Button(K.Political, delegate { if (Government11.Active) Government11.Instance.Open(); });
            else f.Note(K.Settle);
        }

        partial void Goodwill(HubFrame f, string nation)
        {
            int value;
            if (Government11.ReadGoodwill(nation, out value)) f.Note(K.Relations, value);
        }
    }
}
