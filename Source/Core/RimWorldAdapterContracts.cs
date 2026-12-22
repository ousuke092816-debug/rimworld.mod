using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Security.Cryptography;
using System.Text;

namespace Inheritance.Core
{
    public enum RimWorld17BlobCodec { RationSupplyDelivery, DelegatedLife, DelegatedRescueHandover, SpentWitnessRetirement, WorldDiplomacy }

    public sealed class DlcEnvironmentSnapshot
    {
        public readonly ReadOnlyCollection<SupportedDlcKind> ActiveSupportedDlcs;
        public readonly bool AnomalyActive;
        public bool IsAnomalyBlocked { get { return AnomalyActive; } }
        public string AnomalyWarningCode { get { return AnomalyActive ? "AnomalyUnsupported" : null; } }
        internal DlcEnvironmentSnapshot(List<SupportedDlcKind> active, bool anomaly)
        { ActiveSupportedDlcs = active.AsReadOnly(); AnomalyActive = anomaly; }
    }

    public static class DlcDetectionContract
    {
        public static DlcEnvironmentSnapshot Capture(bool royalty, bool ideology, bool biotech, bool odyssey, bool anomaly, bool strict)
        {
            if (anomaly && strict) throw new InvalidOperationException("AnomalyUnsupported");
            return new DlcEnvironmentSnapshot(RimWorldAdapterContracts.MapDlcs(royalty, ideology, biotech, odyssey), anomaly);
        }
    }

    public sealed class RawCaravanPawnObservation
    {
        public bool Dead, Downed, Humanlike;
    }

    public sealed class RawCaravanObservation
    {
        public string CaravanId, FactionId;
        public bool IsPlayerOwned, Moving;
        public int TileId, PassengerSlots, LockConflictCount, ObservedTick;
        public float Capacity, Usage;
        public IList<RawCaravanPawnObservation> Pawns;
    }

    public sealed class MappedCaravanObservation
    {
        public string CaravanId, FactionId;
        public bool IsPlayerOwned, IsStopped;
        public int TileId, EscortCount, PassengerSlots, LockConflictCount, ObservedTick;
        public float SpareCapacity;
    }

    // Pure decisions used by the RimWorld-facing adapters.
    public static class RimWorldAdapterContracts
    {
        private static readonly Dictionary<RimWorld17BlobCodec, Action<string>> codecValidators = new Dictionary<RimWorld17BlobCodec, Action<string>>();
        private static readonly object codecValidatorsLock = new object();

        public static void RegisterCodecValidator(RimWorld17BlobCodec codec, Action<string> validator)
        {
            if (!Enum.IsDefined(typeof(RimWorld17BlobCodec), codec)) throw new ArgumentOutOfRangeException("codec");
            if (validator == null) throw new ArgumentNullException("validator");
            lock (codecValidatorsLock) codecValidators[codec] = validator;
        }

        public static void ClearRegisteredCodecValidators()
        { lock (codecValidatorsLock) codecValidators.Clear(); }
        // The factory keeps Core independent of the Colony assembly.
        public static MappedCaravanObservation MapCaravan(RawCaravanObservation raw)
        {
            if (raw == null || raw.Pawns == null) throw new ArgumentNullException("raw");
            if (!RationSupplyDeliveryJournal.IsValidToken(raw.CaravanId, 256) || !RationSupplyDeliveryJournal.IsValidToken(raw.FactionId, 256) ||
                raw.TileId < 0 || raw.PassengerSlots < 0 || raw.LockConflictCount < 0 || raw.ObservedTick < 0) throw new ArgumentException("Invalid caravan observation.");
            int escorts = 0;
            foreach (RawCaravanPawnObservation pawn in raw.Pawns) {
                if (pawn == null) throw new ArgumentException("Missing pawn observation.");
                if (IsEscort(pawn.Dead, pawn.Downed, pawn.Humanlike)) escorts++;
            }
            float spare;
            if (!TrySpareCapacity(raw.Capacity, raw.Usage, out spare)) throw new ArgumentException("Invalid caravan mass.");
            return new MappedCaravanObservation { CaravanId = raw.CaravanId, FactionId = raw.FactionId, IsPlayerOwned = raw.IsPlayerOwned,
                IsStopped = !raw.Moving, TileId = raw.TileId, EscortCount = escorts, PassengerSlots = raw.PassengerSlots,
                LockConflictCount = raw.LockConflictCount, ObservedTick = raw.ObservedTick, SpareCapacity = spare };
        }

        // The predicate is supplied by Colony so Core does not depend on Colony types.
        public static bool AnyTransportConflict<T, P>(IEnumerable<T> supply, IEnumerable<T> rescue, IEnumerable<T> external,
            P probe, string exceptTransferId, Func<T, P, string, bool> predicate)
        {
            if (supply == null || rescue == null || external == null || (object)probe == null || predicate == null)
                throw new ArgumentNullException("conflict input");
            foreach (T key in supply) if (predicate(key, probe, exceptTransferId)) return true;
            // An exception applies only to supply transfers, never to rescue or external locks.
            foreach (T key in rescue) if (predicate(key, probe, null)) return true;
            foreach (T key in external) if (predicate(key, probe, null)) return true;
            return false;
        }

        // Hash exact UTF-16 code units, independent of platform encoding and XML normalization.
        public static string BlobSha256(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            byte[] bytes = new byte[xml.Length * 2];
            for (int i = 0; i < xml.Length; i++) { bytes[i * 2] = (byte)xml[i]; bytes[i * 2 + 1] = (byte)(xml[i] >> 8); }
            using (SHA256 sha = SHA256.Create()) {
                StringBuilder b = new StringBuilder(64);
                foreach (byte value in sha.ComputeHash(bytes)) b.Append(value.ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }

        public static string EncodeBlobEnvelope(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            byte[] bytes = new byte[xml.Length * 2];
            for (int i = 0; i < xml.Length; i++) { bytes[2 * i] = (byte)xml[i]; bytes[2 * i + 1] = (byte)(xml[i] >> 8); }
            return Convert.ToBase64String(bytes);
        }

        public static string DecodeBlobEnvelope(string envelope)
        {
            if (envelope == null) return null;
            byte[] bytes = Convert.FromBase64String(envelope);
            if ((bytes.Length & 1) != 0 || Convert.ToBase64String(bytes) != envelope) throw new FormatException("Invalid XML blob envelope.");
            char[] chars = new char[bytes.Length / 2];
            for (int i = 0; i < chars.Length; i++) chars[i] = (char)(bytes[2 * i] | (bytes[2 * i + 1] << 8));
            return new String(chars);
        }

        public static string PrepareBlobEnvelope(string xml, RimWorld17BlobCodec codec, Action<string> validateSource)
        {
            ValidateBlobForSave(xml, delegate(string value) { ValidateCodec(value, codec); }, validateSource);
            return BlobSha256(xml);
        }

        public static void VerifyBlobEnvelope(string xml, string sha256, RimWorld17BlobCodec codec)
        {
            if (xml == null && sha256 == null) return;
            if (String.IsNullOrWhiteSpace(xml) || sha256 == null || !String.Equals(BlobSha256(xml), sha256, StringComparison.Ordinal))
                throw new InvalidOperationException("XML blob integrity mismatch.");
            ValidateCodec(xml, codec);
        }
        public static void ValidateCodec(string xml, RimWorld17BlobCodec codec)
        {
            Action<string> validator;
            lock (codecValidatorsLock) codecValidators.TryGetValue(codec, out validator);
            if (validator != null) { validator(xml); return; }
            switch (codec) {
                case RimWorld17BlobCodec.RationSupplyDelivery: RationSupplyDeliveryXmlCodec.Deserialize(xml); return;
                case RimWorld17BlobCodec.SpentWitnessRetirement: SpentWitnessRetirementXmlCodec.ImportXml(xml); return;
                case RimWorld17BlobCodec.DelegatedLife: InvokeCodec("Inheritance.Colony.DelegatedLifeXmlCodec, Inheritance.Colony", "Deserialize", new object[] { xml, null }); return;
                case RimWorld17BlobCodec.DelegatedRescueHandover: InvokeCodec("Inheritance.Colony.DelegatedRescueHandoverXmlCodec, Inheritance.Colony", "ImportXml", new object[] { xml }); return;
                case RimWorld17BlobCodec.WorldDiplomacy: InvokeCodec("Inheritance.World.WorldDiplomacyXmlCodec, Inheritance.World", "Deserialize", new object[] { xml, null }); return;
                default: throw new ArgumentOutOfRangeException("codec");
            }
        }

        private static void InvokeCodec(string typeName, string methodName, object[] args)
        {
            string fullName = typeName.Split(',')[0].Trim();
            Type type = null;
            foreach (System.Reflection.Assembly assembly in AppDomain.CurrentDomain.GetAssemblies()) {
                type = assembly.GetType(fullName, false);
                if (type != null) break;
            }
            if (type == null) throw new InvalidOperationException("Required XML codec is unavailable: " + typeName);
            System.Reflection.MethodInfo method = type.GetMethod(methodName);
            if (method == null) throw new InvalidOperationException("Required XML codec method is unavailable: " + methodName);
            try { method.Invoke(null, args); }
            catch (System.Reflection.TargetInvocationException ex) { if (ex.InnerException != null) throw ex.InnerException; throw; }
        }

        public static List<SupportedDlcKind> MapDlcs(bool royalty, bool ideology, bool biotech, bool odyssey)
        {
            List<SupportedDlcKind> result = new List<SupportedDlcKind>();
            if (royalty) result.Add(SupportedDlcKind.Royalty);
            if (ideology) result.Add(SupportedDlcKind.Ideology);
            if (biotech) result.Add(SupportedDlcKind.Biotech);
            if (odyssey) result.Add(SupportedDlcKind.Odyssey);
            return result;
        }

        public static bool IsEscort(bool dead, bool downed, bool humanlike)
        { return !dead && !downed && humanlike; }

        public static bool TrySpareCapacity(float capacity, float usage, out float spare)
        {
            spare = 0f;
            if (Single.IsNaN(capacity) || Single.IsInfinity(capacity) || capacity < 0f ||
                Single.IsNaN(usage) || Single.IsInfinity(usage) || usage < 0f) return false;
            spare = Math.Max(0f, capacity - usage);
            return true;
        }

        public static DestroyObservationOutcome ClassifyDestroy(bool callbackFailed, bool otherOwner,
            bool inHolder, bool ownedByHolder, bool destroyed, bool hasParent)
        {
            if (otherOwner) return DestroyObservationOutcome.MovedToOtherHolderAnomaly;
            if (inHolder || ownedByHolder) return DestroyObservationOutcome.StillPresentAfterException;
            if (destroyed && !hasParent && !callbackFailed) return DestroyObservationOutcome.VerifiedDestroyedAndRemoved;
            if (hasParent) return DestroyObservationOutcome.MovedToOtherHolderAnomaly;
            return DestroyObservationOutcome.MissingAfterCallbackException;
        }

        public static void ValidateBlobForSave(string xml, Action<string> validateCodec, Action<string> validateSource)
        {
            if (validateCodec == null) throw new ArgumentNullException("validateCodec");
            if (validateSource == null) throw new ArgumentNullException("validateSource");
            if (String.IsNullOrWhiteSpace(xml)) throw new InvalidOperationException("Missing XML state.");
            validateCodec(xml);
            validateSource(xml);
        }

        public static void ValidateBlobAfterLoad(string xml, Action<string> validateCodec)
        {
            if (validateCodec == null) throw new ArgumentNullException("validateCodec");
            if (xml != null) validateCodec(xml);
        }
    }
}
