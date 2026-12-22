using System;
using System.IO;
using System.Xml;
using System.Xml.Serialization;

namespace Inheritance.World
{
    public enum Affiliation { Independent, Protected, Member, SeventhNation }
    public enum Sovereignty { Open, Negotiating, War, Purchased, Defended }
    public enum SphereEnding { Home, Independence, Union, CouncilDeparture, Ship, Orbit }

    // Only the new, optional game component owns this payload. Office and city records stay authoritative.
    [XmlRoot("INH_Affiliation")]
    public sealed class TerritoryGovernanceState
    {
        public int Format = 1;
        public Affiliation Status;
        public Sovereignty Phase;
        public bool Chosen, BonusGranted, Supply, BattleSeen, Union, Departed;
        public string Patron = "", Owner = "", Nearest = "", Opponent = "";
        public int Home = -1, Due = -1, NextFriction = -1, Pressure, NextService = -1;
        public int NextAttemptDay = -1, LastNotice = -1;
        public const int Period = 15, Tax = 100, Supplies = 60, Price = 2000;
        public const int DayTicks = 60000;
        public const int InitialRank = 0, InitialTier = 1;
        public const string PlayerKey = "player-settlers";
        public static readonly string[] Nations = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };

        public static bool Nation(string id) { return Array.IndexOf(Nations, id) >= 0; }
        public static bool Prompt(bool namedFaction, bool namedSettlement, bool naming, bool alreadyOpen)
        {
            return namedFaction && namedSettlement && !naming && !alreadyOpen;
        }
        [XmlIgnore] public bool Bound { get { return Status == Affiliation.Protected || Status == Affiliation.Member; } }
        [XmlIgnore] public string Offer { get { return Owner.Length > 0 ? Owner : Nearest; } }
        [XmlIgnore] public string Counterparty { get { return Bound ? Patron : Offer; } }
        [XmlIgnore] public bool Founded { get { return Status == Affiliation.SeventhNation; } }

        public bool Locate(int home, string owner, string nearest, int day)
        {
            if (home < 0 || day < 0 || !Nation(nearest) || (owner != "" && !Nation(owner)) ||
                Founded || Phase == Sovereignty.War || (Home >= 0 && Home != home)) return false;
            if (Owner != owner || (Owner == "" && Nearest != nearest))
            {
                if (!Bound) Phase = Sovereignty.Open;
                Pressure = 0;
                NextFriction = Chosen && !Bound && owner != "" ? day + 5 : -1;
            }
            Home = home; Owner = owner; Nearest = nearest;
            return true;
        }

        public bool Choose(bool accept, int day)
        {
            if (Chosen || Home < 0 || !Nation(Offer) || day < 0) return false;
            Chosen = true;
            if (accept) Bind(Offer, Affiliation.Protected, day);
            else if (Owner != "") NextFriction = day + 5;
            return true;
        }

        private void Bind(string nation, Affiliation role, int day)
        {
            Patron = nation; Status = role; Pressure = 0; NextFriction = -1;
            Due = day + Period; NextService = day + 2; BonusGranted = true;
        }

        public bool Join(string nation, int day)
        {
            if (!Chosen || !Nation(nation) || Phase != Sovereignty.Open || day < 0) return false;
            if (Status == Affiliation.Protected && Patron == nation)
            {
                Status = Affiliation.Member; // never reset the existing bill
                return true;
            }
            if (Status != Affiliation.Independent) return false;
            Bind(nation, Affiliation.Member, day);
            return true;
        }

        public bool CanServe(string nation, int tick)
        {
            return nation != null && tick >= DayTicks && Status == Affiliation.Member &&
                Phase == Sovereignty.Open && Patron == nation.ToLowerInvariant() && tick / DayTicks < Due;
        }
        public bool CanPromote(string nation, int tick, int rank, int honor)
        {
            return CanServe(nation, tick) && rank >= 0 && rank < 3 && honor >= 10 * (rank + 1);
        }
        public bool Owes(int day) { return Bound && day >= Due; }
        public bool Pay(int day, Func<string, int, bool> spend)
        {
            if (!Owes(day) || spend == null || !spend(Supply ? "Steel" : "Silver", Supply ? Supplies : Tax)) return false;
            Due += Period; Supply = !Supply;
            return true;
        }
        public bool Friction(int day)
        {
            if (!Chosen || Status != Affiliation.Independent || Phase != Sovereignty.Open ||
                Owner == "" || NextFriction < 0 || day < NextFriction) return false;
            NextFriction = day + 5;
            Pressure = Math.Min(3, Pressure + 1);
            if (Pressure == 3) Phase = Sovereignty.Negotiating;
            return true;
        }
        public bool Negotiate()
        {
            if (!Chosen || Phase != Sovereignty.Open || !Nation(Counterparty)) return false;
            Phase = Sovereignty.Negotiating;
            return true;
        }
        public bool Resume()
        {
            if (Phase != Sovereignty.Negotiating) return false;
            Phase = Sovereignty.Open;
            return true;
        }
        public bool Buy(int day, Func<string, int, bool> spend)
        {
            if (Phase != Sovereignty.Negotiating || Owes(day) || spend == null || !spend("Silver", Price)) return false;
            Found(Sovereignty.Purchased);
            return true;
        }
        public bool Declare()
        {
            if (Phase != Sovereignty.Negotiating || !Nation(Counterparty)) return false;
            Opponent = Counterparty;
            Phase = Sovereignty.War;
            Release();
            return true;
        }
        private void Release()
        {
            Patron = ""; Status = Affiliation.Independent;
            Due = NextService = NextFriction = -1; Pressure = 0; Supply = false;
        }
        public bool Battle(string enemy, int home, bool deployed, bool attackersRemain, bool defended)
        {
            if (Phase != Sovereignty.War || enemy != Opponent || home != Home) return false;
            if (deployed && attackersRemain) BattleSeen = true;
            if (!BattleSeen || attackersRemain || !defended) return false;
            Found(Sovereignty.Defended);
            return true;
        }
        private void Found(Sovereignty route)
        {
            Release(); Opponent = ""; BattleSeen = false; Owner = ""; NextAttemptDay = -1;
            Status = Affiliation.SeventhNation; Phase = route;
        }
        public bool Ready(SphereEnding path, bool ceremony, int pacts, int councils, int rank, int tick, bool royalty, bool odyssey)
        {
            switch (path)
            {
                case SphereEnding.Home: return ceremony;
                case SphereEnding.Independence: return Founded;
                case SphereEnding.Union: return Union || (Chosen && Phase != Sovereignty.War && pacts == 6 && councils > 0);
                case SphereEnding.CouncilDeparture: return royalty && !Departed && rank == 3 && CanServe(Patron, tick);
                case SphereEnding.Ship: return true; // route availability only, native victory owns completion
                case SphereEnding.Orbit: return odyssey;
                default: return false;
            }
        }

        private bool Valid()
        {
            if (Format != 1 || Home < -1 || Pressure < 0 || Pressure > 3 || Owner == null ||
                (Owner != "" && !Nation(Owner)) || (Home >= 0 ? !Nation(Nearest) : Nearest != "") ||
                (Chosen && Home < 0) || (!Chosen && (Status != Affiliation.Independent || Phase != Sovereignty.Open || Union || Departed || BonusGranted)) ||
                (Bound ? !Nation(Patron) || Due < 0 || NextService < 0 || !BonusGranted : Patron != "" || Due != -1 || NextService != -1 || Supply) ||
                (Founded != (Phase == Sovereignty.Defended || Phase == Sovereignty.Purchased)) ||
                (Founded && Owner != "") || (Phase == Sovereignty.War ? !Nation(Opponent) || Bound : Opponent != "" || BattleSeen)) return false;
            bool disputed = Chosen && !Bound && !Founded && Owner != "" && Phase != Sovereignty.War;
            return disputed ? NextFriction >= 0 : NextFriction == -1 && Pressure == 0;
        }
        private static readonly XmlSerializer Codec = new XmlSerializer(typeof(TerritoryGovernanceState));
        public string Save()
        {
            if (!Valid()) throw new InvalidOperationException("Invalid governance state");
            using (StringWriter output = new StringWriter(System.Globalization.CultureInfo.InvariantCulture))
            {
                using (XmlWriter writer = XmlWriter.Create(output, new XmlWriterSettings { OmitXmlDeclaration = true }))
                    Codec.Serialize(writer, this);
                return output.ToString();
            }
        }
        public static TerritoryGovernanceState Load(string xml)
        {
            if (String.IsNullOrEmpty(xml)) return null;
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 16384 };
            try
            {
                using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings))
                {
                    TerritoryGovernanceState state = (TerritoryGovernanceState)Codec.Deserialize(reader);
                    while (reader.Read()) { }
                    return state != null && state.Valid() ? state : null;
                }
            }
            catch (InvalidOperationException) { return null; }
            catch (XmlException) { return null; }
        }
    }
}
