using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Colony
{
    // Standalone planning policy, not a simulation of RimWorld's incident or health systems.
    public enum SeasonalHazard { None, ColdSnap, HeatWave, ToxicFallout, Drought, Blight }

    public sealed class SeasonalHazardDay
    {
        public SeasonalHazard Hazard { get; private set; }
        public long FuelDelivered { get; private set; }
        public long FoodDelivered { get; private set; }
        public long MedicineDelivered { get; private set; }
        internal SeasonalHazardDay(SeasonalHazard hazard, long fuel, long food, long medicine)
        { Hazard = hazard; FuelDelivered = fuel; FoodDelivered = food; MedicineDelivered = medicine; }
    }

    public sealed class SeasonalHazardAlertCard
    {
        public string Title { get; private set; }
        public string Message { get; private set; }
        public bool PauseOutdoorLabor { get; private set; }
        public int GraceDaysRemaining { get; private set; }
        public int HealthRiskLevel { get; private set; }
        internal SeasonalHazardAlertCard(string title, string message, bool pause, int grace, int risk)
        { Title = title; Message = message; PauseOutdoorLabor = pause; GraceDaysRemaining = grace; HealthRiskLevel = risk; }
    }

    public sealed class DelegatedSeasonalHazardModel
    {
        public const int GraceDays = 2;
        public const int MaximumDays = 10000;
        private readonly List<SeasonalHazardDay> days = new List<SeasonalHazardDay>();
        private readonly ReadOnlyCollection<SeasonalHazardDay> view;
        public long InitialFuel { get; private set; }
        public long InitialFood { get; private set; }
        public long InitialMedicine { get; private set; }
        public long Fuel { get; private set; }
        public long Food { get; private set; }
        public long Medicine { get; private set; }
        public long FuelDelivered { get; private set; }
        public long FoodDelivered { get; private set; }
        public long MedicineDelivered { get; private set; }
        public long FuelConsumed { get; private set; }
        public long FoodConsumed { get; private set; }
        public long MedicineConsumed { get; private set; }
        public long FuelShortfall { get; private set; }
        public long FoodShortfall { get; private set; }
        public long MedicineShortfall { get; private set; }
        public SeasonalHazard CurrentHazard { get; private set; }
        public int ConsecutiveHazardDays { get; private set; }
        public int HealthRiskLevel { get; private set; }
        public IList<SeasonalHazardDay> Days { get { return view; } }
        public string StateDigest { get { return DelegatedSeasonalHazardXmlCodec.ComputeDigest(this); } }

        public DelegatedSeasonalHazardModel(long fuel, long food, long medicine)
        {
            Nonnegative(fuel); Nonnegative(food); Nonnegative(medicine);
            InitialFuel = Fuel = fuel; InitialFood = Food = food; InitialMedicine = Medicine = medicine;
            view = days.AsReadOnly();
        }

        private static void Nonnegative(long n) { if (n < 0) throw new ArgumentOutOfRangeException("supply"); }
        private static bool IsKnown(SeasonalHazard hazard) { return hazard >= SeasonalHazard.None && hazard <= SeasonalHazard.Blight; }

        // Deliveries arrive before the day's hazard drain. Every successful call advances exactly one day.
        public void AdvanceDay(SeasonalHazard hazard, long fuelDelivery, long foodDelivery, long medicineDelivery)
        {
            if (!IsKnown(hazard)) throw new ArgumentOutOfRangeException("hazard");
            Nonnegative(fuelDelivery); Nonnegative(foodDelivery); Nonnegative(medicineDelivery);
            if (days.Count == MaximumDays) throw new InvalidOperationException("Day limit reached.");
            long fuelNeed = 0, foodNeed = 0, medicineNeed = 0;
            switch (hazard)
            {
                case SeasonalHazard.ColdSnap: fuelNeed = 3; foodNeed = 1; break;
                case SeasonalHazard.HeatWave: foodNeed = 1; medicineNeed = 1; break;
                case SeasonalHazard.ToxicFallout: foodNeed = 1; medicineNeed = 2; break;
                case SeasonalHazard.Drought: foodNeed = 3; break;
                case SeasonalHazard.Blight: foodNeed = 4; break;
            }
            // Calculate all values first: invalid or overflowing input cannot partially change the state.
            long fuelAvailable = checked(Fuel + fuelDelivery), foodAvailable = checked(Food + foodDelivery), medicineAvailable = checked(Medicine + medicineDelivery);
            long fuelUsed = Math.Min(fuelAvailable, fuelNeed), foodUsed = Math.Min(foodAvailable, foodNeed), medicineUsed = Math.Min(medicineAvailable, medicineNeed);
            long totalFuelDelivered = checked(FuelDelivered + fuelDelivery), totalFoodDelivered = checked(FoodDelivered + foodDelivery), totalMedicineDelivered = checked(MedicineDelivered + medicineDelivery);
            long totalFuelConsumed = checked(FuelConsumed + fuelUsed), totalFoodConsumed = checked(FoodConsumed + foodUsed), totalMedicineConsumed = checked(MedicineConsumed + medicineUsed);
            long totalFuelShortfall = checked(FuelShortfall + fuelNeed - fuelUsed), totalFoodShortfall = checked(FoodShortfall + foodNeed - foodUsed), totalMedicineShortfall = checked(MedicineShortfall + medicineNeed - medicineUsed);
            int duration = hazard == SeasonalHazard.None ? 0 : (hazard == CurrentHazard ? ConsecutiveHazardDays + 1 : 1);
            int risk = Math.Min(3, Math.Max(0, duration - GraceDays));
            days.Add(new SeasonalHazardDay(hazard, fuelDelivery, foodDelivery, medicineDelivery));
            Fuel = fuelAvailable - fuelUsed; Food = foodAvailable - foodUsed; Medicine = medicineAvailable - medicineUsed;
            FuelDelivered = totalFuelDelivered; FoodDelivered = totalFoodDelivered; MedicineDelivered = totalMedicineDelivered;
            FuelConsumed = totalFuelConsumed; FoodConsumed = totalFoodConsumed; MedicineConsumed = totalMedicineConsumed;
            FuelShortfall = totalFuelShortfall; FoodShortfall = totalFoodShortfall; MedicineShortfall = totalMedicineShortfall;
            CurrentHazard = hazard; ConsecutiveHazardDays = duration; HealthRiskLevel = risk;
        }

        public SeasonalHazardAlertCard GetAlert(string language)
        {
            if (language != "en" && language != "ja") throw new ArgumentException("Language must be en or ja.", "language");
            string[] en = { "No seasonal hazard", "Cold snap", "Heat wave", "Toxic fallout", "Drought", "Blight" };
            string[] ja = { "季節災害なし", "寒波", "熱波", "有毒降下物", "干ばつ", "病害" };
            bool pause = CurrentHazard == SeasonalHazard.ColdSnap || CurrentHazard == SeasonalHazard.HeatWave || CurrentHazard == SeasonalHazard.ToxicFallout;
            int grace = CurrentHazard == SeasonalHazard.None ? 0 : Math.Max(0, GraceDays - ConsecutiveHazardDays);
            string message = language == "ja" ? "追加物資の消費と不足を確認してください。健康リスクは警告指標です。" : "Check additional supply consumption and shortages. Health risk is an advisory indicator.";
            if (CurrentHazard == SeasonalHazard.None) message = language == "ja" ? "季節災害は発生していません。" : "No seasonal hazard is active.";
            return new SeasonalHazardAlertCard(language == "ja" ? ja[(int)CurrentHazard] : en[(int)CurrentHazard], message, pause, grace, HealthRiskLevel);
        }
    }

    public static class DelegatedSeasonalHazardXmlCodec
    {
        private const int MaximumXmlCharacters = 2000000;
        private static string Number(long value) { return value.ToString(CultureInfo.InvariantCulture); }
        private static string Write(DelegatedSeasonalHazardModel model, string digest)
        {
            StringBuilder text = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter writer = XmlWriter.Create(text, settings))
            {
                writer.WriteStartElement("seasonalHazards"); writer.WriteAttributeString("version", "1");
                writer.WriteAttributeString("fuel", Number(model.InitialFuel)); writer.WriteAttributeString("food", Number(model.InitialFood)); writer.WriteAttributeString("medicine", Number(model.InitialMedicine));
                if (digest != null) writer.WriteAttributeString("stateDigest", digest);
                foreach (SeasonalHazardDay day in model.Days)
                {
                    writer.WriteStartElement("day"); writer.WriteAttributeString("hazard", day.Hazard.ToString());
                    writer.WriteAttributeString("fuel", Number(day.FuelDelivered)); writer.WriteAttributeString("food", Number(day.FoodDelivered)); writer.WriteAttributeString("medicine", Number(day.MedicineDelivered)); writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return text.ToString();
        }
        internal static string ComputeDigest(DelegatedSeasonalHazardModel model)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Write(model, null)));
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in hash) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
        public static string Serialize(DelegatedSeasonalHazardModel model)
        {
            if (model == null) throw new ArgumentNullException("model");
            return Write(model, ComputeDigest(model));
        }
        private static long ReadNumber(XmlElement element, string name)
        {
            long result;
            if (!element.HasAttribute(name) || !long.TryParse(element.GetAttribute(name), NumberStyles.None, CultureInfo.InvariantCulture, out result) || result < 0) throw new FormatException("Invalid supply value.");
            return result;
        }
        public static DelegatedSeasonalHazardModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length > MaximumXmlCharacters) throw new FormatException("XML size limit exceeded.");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = MaximumXmlCharacters;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "seasonalHazards" || root.GetAttribute("version") != "1" || root.Attributes.Count != 5) throw new FormatException("Invalid state root.");
            DelegatedSeasonalHazardModel model = new DelegatedSeasonalHazardModel(ReadNumber(root, "fuel"), ReadNumber(root, "food"), ReadNumber(root, "medicine"));
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement element = node as XmlElement;
                if (element == null || element.Name != "day" || element.Attributes.Count != 4 || element.HasChildNodes) throw new FormatException("Invalid day.");
                SeasonalHazard hazard;
                string hazardName = element.GetAttribute("hazard");
                if (!Enum.TryParse<SeasonalHazard>(hazardName, false, out hazard) || hazard.ToString() != hazardName || hazard < SeasonalHazard.None || hazard > SeasonalHazard.Blight) throw new FormatException("Unknown hazard.");
                model.AdvanceDay(hazard, ReadNumber(element, "fuel"), ReadNumber(element, "food"), ReadNumber(element, "medicine"));
            }
            // The strict canonical comparison also rejects unknown attributes, comments and altered digests.
            if (!String.Equals(xml, Serialize(model), StringComparison.Ordinal)) throw new FormatException("Invalid state digest or noncanonical XML.");
            return model;
        }
    }
}
