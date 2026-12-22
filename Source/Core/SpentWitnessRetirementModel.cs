using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Inheritance.Core
{
    public enum SpentWitnessSourceStage { Prepared, Applied, Committed, NeedsReconciliation }
    public enum SpentWitnessDisposition { Live, AppliedPendingCommit, CertifiedDisposed, Unresolved }
    public enum RetirementBatchPhase { Prepared, Applied, Committed, HeldUnresolved }
    public enum DestroyObservationOutcome { VerifiedDestroyedAndRemoved, StillPresentAfterException, MissingAfterCallbackException, MovedToOtherHolderAnomaly }
    public enum CoreSchemaMigrationVersion { Core7Legacy = 7, Core8Retirement = 8 }

    // This value object preserves the original proof and food identity.
    public sealed class SpentFoodWitnessEntry
    {
        public string WitnessRowId { get; private set; }
        public string RationId { get; private set; }
        public string FirstProofDigest { get; private set; }
        public string SecondProofId { get; private set; }
        public string SecondProofIdentity { get; private set; }
        public int RowIndex { get; private set; }
        public string OriginalFoodId { get; private set; }
        public string SpentThingId { get; private set; }
        public int Count { get; private set; }
        public string FoodDefName { get; private set; }
        public string StuffDefName { get; private set; }
        public int HitPoints { get; private set; }
        public float UnitNutrition { get; private set; }
        public SpentWitnessSourceStage SourceStage { get; private set; }
        public bool SecondProofCommitted { get; private set; }
        public bool OwnedByCoreHolder { get; private set; }
        public bool ResidentAlreadyReleased { get; private set; }
        public string RowIdentityDigest { get; private set; }

        public SpentFoodWitnessEntry(string witnessRowId, string rationId, string firstProofDigest,
            string secondProofId, string secondProofIdentity, int rowIndex, string originalFoodId,
            string spentThingId, int count, string foodDefName, string stuffDefName, int hitPoints,
            float unitNutrition, SpentWitnessSourceStage sourceStage, bool secondProofCommitted,
            bool ownedByCoreHolder, bool residentAlreadyReleased)
        {
            RequireToken(witnessRowId, "witnessRowId");
            RequireToken(rationId, "rationId");
            RequireToken(firstProofDigest, "firstProofDigest");
            RequireToken(secondProofId, "secondProofId");
            RequireToken(secondProofIdentity, "secondProofIdentity");
            RequireToken(originalFoodId, "originalFoodId");
            RequireToken(spentThingId, "spentThingId");
            RequireToken(foodDefName, "foodDefName");
            if (stuffDefName == null || (stuffDefName.Length != 0 && stuffDefName.Trim() != stuffDefName))
                throw new ArgumentException("Invalid stuff name.", "stuffDefName");
            if (rowIndex < 0 || count <= 0 || hitPoints < 0 || unitNutrition <= 0f ||
                Single.IsNaN(unitNutrition) || Single.IsInfinity(unitNutrition))
                throw new ArgumentOutOfRangeException("Invalid numeric witness field.");
            if (!Enum.IsDefined(typeof(SpentWitnessSourceStage), sourceStage))
                throw new ArgumentOutOfRangeException("sourceStage");
            WitnessRowId = witnessRowId; RationId = rationId; FirstProofDigest = firstProofDigest;
            SecondProofId = secondProofId; SecondProofIdentity = secondProofIdentity; RowIndex = rowIndex;
            OriginalFoodId = originalFoodId; SpentThingId = spentThingId; Count = count;
            FoodDefName = foodDefName; StuffDefName = stuffDefName; HitPoints = hitPoints;
            UnitNutrition = unitNutrition; SourceStage = sourceStage; SecondProofCommitted = secondProofCommitted;
            OwnedByCoreHolder = ownedByCoreHolder; ResidentAlreadyReleased = residentAlreadyReleased;
            RowIdentityDigest = CalculateDigest();
        }

        internal string CalculateDigest()
        {
            string[] values = { "SpentFoodWitnessEntry/1", WitnessRowId, RationId, FirstProofDigest,
                SecondProofId, SecondProofIdentity, RowIndex.ToString(CultureInfo.InvariantCulture),
                OriginalFoodId, SpentThingId, Count.ToString(CultureInfo.InvariantCulture), FoodDefName,
                StuffDefName, HitPoints.ToString(CultureInfo.InvariantCulture),
                UnitNutrition.ToString("R", CultureInfo.InvariantCulture), SourceStage.ToString(),
                SecondProofCommitted ? "1" : "0", OwnedByCoreHolder ? "1" : "0", ResidentAlreadyReleased ? "1" : "0" };
            StringBuilder canonical = new StringBuilder();
            foreach (string value in values)
                canonical.Append(value.Length.ToString(CultureInfo.InvariantCulture)).Append(':').Append(value);
            using (SHA256 hash = SHA256.Create())
            {
                byte[] digest = hash.ComputeHash(Encoding.UTF8.GetBytes(canonical.ToString()));
                StringBuilder result = new StringBuilder(digest.Length * 2);
                foreach (byte b in digest) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }

        internal static void RequireToken(string value, string name)
        {
            if (String.IsNullOrEmpty(value) || value.Trim() != value)
                throw new ArgumentException("A nonempty, trimmed token is required.", name);
            foreach (char c in value)
                if (Char.IsControl(c) || Char.IsWhiteSpace(c))
                    throw new ArgumentException("Whitespace and control characters are not permitted.", name);
        }
    }
}
