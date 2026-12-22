using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class MainTabAndAlertRoutingTests
    {
        private static RoutingAlert Alert(string id, string target, int priority, int action)
        { return new RoutingAlert(id, target, (RoutingPriority)priority, (RoutingAction)action); }

        // A test-only, length-prefixed fingerprint of every public routing field.
        private static string Fingerprint(IEnumerable<RoutingAlert> input)
        {
            StringBuilder text = new StringBuilder();
            foreach (RoutedAlert item in MainTabAndAlertRoutingModel.Aggregate(input))
            {
                text.Append(item.TargetId.Length.ToString(CultureInfo.InvariantCulture)).Append(':').Append(item.TargetId)
                    .Append(':').Append(((int)item.Priority).ToString(CultureInfo.InvariantCulture))
                    .Append(':').Append(((int)item.Action).ToString(CultureInfo.InvariantCulture))
                    .Append(':').Append(item.Count.ToString(CultureInfo.InvariantCulture)).Append(';');
            }
            using (SHA256 sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text.ToString())));
        }

        private static IEnumerable<RoutingAlert> FaultingInput()
        {
            yield return Alert("first", "site", 0, 0);
            throw new InvalidOperationException("input failure");
        }

        public static void Register(TestSuiteRunner runner)
        {
            string[] en = { "Resupply needed", "Pending recovery", "Rescue handover", "World diplomacy", "Swarm alert" };
            string[] ja = { "\u88dc\u7d66\u304c\u5fc5\u8981", "\u672a\u5b8c\u4e86\u64cd\u4f5c\u306e\u5fa9\u65e7", "\u6551\u63f4\u30fb\u5f15\u6e21\u3057", "\u4e16\u754c\u5916\u4ea4", "\u7fa4\u4f53\u306e\u8b66\u6212" };
            for (int a = 0; a < 5; a++) for (int p = 0; p < 4; p++) for (int q = 0; q < 4; q++)
            {
                int action = a, first = p, second = q;
                runner.Add("46B priority ordering " + action + "/" + first + "/" + second, delegate {
                    var result = MainTabAndAlertRoutingModel.Aggregate(new RoutingAlert[] {
                        Alert("one", "z", first, action), Alert("two", "a", second, action) });
                    PureAssert.AreEqual(2, result.Count);
                    PureAssert.AreEqual((RoutingPriority)Math.Min(first, second), result[0].Priority);
                    PureAssert.AreEqual((RoutingPriority)Math.Max(first, second), result[1].Priority);
                    PureAssert.AreEqual(first < second ? "z" : "a", result[0].TargetId);
                });
            }
            for (int a = 0; a < 5; a++) for (int p = 0; p < 4; p++)
            {
                int action = a, priority = p;
                runner.Add("46B duplicate and grouped conditions " + action + "/" + priority, delegate {
                    var result = MainTabAndAlertRoutingModel.Aggregate(new RoutingAlert[] {
                        Alert("event1", "site", 3, action), Alert("event1", "site", priority, action),
                        Alert("event2", "site", 2, action), Alert("event2", "site", 2, action) });
                    PureAssert.AreEqual(1, result.Count); PureAssert.AreEqual(2, result[0].Count);
                    PureAssert.AreEqual((RoutingPriority)Math.Min(priority, 2), result[0].Priority);
                    PureAssert.AreEqual((RoutingAction)action, result[0].Action); PureAssert.AreEqual("site", result[0].TargetId);
                });
                runner.Add("46B bilingual action " + action + "/" + priority, delegate {
                    var row = MainTabAndAlertRoutingModel.Aggregate(new RoutingAlert[] { Alert("id", "site", priority, action) })[0];
                    PureAssert.AreEqual(action < 3 ? RoutingDashboard.Colony : RoutingDashboard.World, MainTabAndAlertRoutingModel.DashboardFor(row.Action));
                    PureAssert.AreEqual(en[action], MainTabAndAlertRoutingModel.Title(row, false));
                    PureAssert.AreEqual(ja[action], MainTabAndAlertRoutingModel.Title(row, true));
                    PureAssert.AreEqual(en[action] + "\nTarget: site\nConditions: 1", MainTabAndAlertRoutingModel.Tooltip(row, false));
                    PureAssert.AreEqual(ja[action] + "\n\u5bfe\u8c61\uff1asite\n\u4ef6\u6570\uff1a1", MainTabAndAlertRoutingModel.Tooltip(row, true));
                });
            }
            for (int a = 0; a < 5; a++) for (int b = 0; b < 5; b++)
            {
                int first = a, second = b;
                runner.Add("46B action grouping and ordering " + first + "/" + second, delegate {
                    var rows = MainTabAndAlertRoutingModel.Aggregate(new RoutingAlert[] { Alert("a", "same", 1, first), Alert("b", "same", 1, second) });
                    PureAssert.AreEqual(first == second ? 1 : 2, rows.Count);
                    PureAssert.AreEqual((RoutingAction)Math.Min(first, second), rows[0].Action);
                    PureAssert.AreEqual(first == second ? 2 : 1, rows[0].Count);
                    if (first != second) PureAssert.AreEqual((RoutingAction)Math.Max(first, second), rows[1].Action);
                });
            }
            for (int n = 0; n < 20; n++)
            {
                int count = n + 1;
                runner.Add("46B fingerprint permutation " + count, delegate {
                    List<RoutingAlert> input = new List<RoutingAlert>();
                    for (int i = 0; i < count; i++) input.Add(Alert("id" + i, "target" + (i % 4), i % 4, i % 5));
                    string expected = Fingerprint(input); input.Reverse();
                    PureAssert.AreEqual(expected, Fingerprint(input));
                    input.Add(input[0]); PureAssert.AreEqual(expected, Fingerprint(input));
                    input.Add(Alert("extra", "new", 0, 0)); PureAssert.AreNotEqual(expected, Fingerprint(input));
                });
            }
            runner.Add("46B empty and null rows", delegate { PureAssert.AreEqual(0, MainTabAndAlertRoutingModel.Aggregate(new RoutingAlert[] { null }).Count); PureAssert.AreEqual(0, MainTabAndAlertRoutingModel.Aggregate(new RoutingAlert[0]).Count); });
            runner.Add("46B null input", delegate { PureAssert.Throws<ArgumentNullException>(delegate { MainTabAndAlertRoutingModel.Aggregate(null); }); });
            runner.Add("46B null presentation", delegate { PureAssert.AreEqual("", MainTabAndAlertRoutingModel.Title(null, false)); PureAssert.AreEqual("", MainTabAndAlertRoutingModel.Title(null, true)); PureAssert.AreEqual("", MainTabAndAlertRoutingModel.Tooltip(null, false)); PureAssert.AreEqual("", MainTabAndAlertRoutingModel.Tooltip(null, true)); });
            runner.Add("46B faulted enumeration propagates", delegate { PureAssert.Throws<InvalidOperationException>(delegate { MainTabAndAlertRoutingModel.Aggregate(FaultingInput()); }, "input failure"); });
            runner.Add("46B conflicting target rejected", delegate { PureAssert.Throws<ArgumentException>(delegate { MainTabAndAlertRoutingModel.Aggregate(new RoutingAlert[] { Alert("id", "a", 0, 0), Alert("id", "b", 0, 0) }); }); });
            runner.Add("46B conflicting action rejected", delegate { PureAssert.Throws<ArgumentException>(delegate { MainTabAndAlertRoutingModel.Aggregate(new RoutingAlert[] { Alert("id", "a", 0, 0), Alert("id", "a", 0, 1) }); }); });
            runner.Add("46B ordinal identity", delegate { var rows = MainTabAndAlertRoutingModel.Aggregate(new RoutingAlert[] { Alert("ID", "a", 0, 0), Alert("id", "A", 0, 0) }); PureAssert.AreEqual(2, rows.Count); PureAssert.AreEqual("A", rows[0].TargetId); });
            runner.Add("46B returned collection read only", delegate { var rows = MainTabAndAlertRoutingModel.Aggregate(new RoutingAlert[] { Alert("id", "a", 0, 0) }); PureAssert.Throws<NotSupportedException>(delegate { ((IList<RoutedAlert>)rows).Clear(); }); });
            runner.Add("46B invalid identifiers", delegate { PureAssert.Throws<ArgumentException>(delegate { Alert(null, "a", 0, 0); }); PureAssert.Throws<ArgumentException>(delegate { Alert(" ", "a", 0, 0); }); PureAssert.Throws<ArgumentException>(delegate { Alert("a", null, 0, 0); }); PureAssert.Throws<ArgumentException>(delegate { Alert("a", "\t", 0, 0); }); });
            runner.Add("46B maintenance routes to the colony", delegate {
                Alert("a", "b", 0, 5);
                PureAssert.AreEqual(RoutingDashboard.Colony, MainTabAndAlertRoutingModel.DashboardFor(RoutingAction.ReviewMaintenanceDays));
            });
            runner.Add("46B invalid enum values", delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Alert("a", "b", -1, 0); }); PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Alert("a", "b", 4, 0); }); PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Alert("a", "b", 0, 6); }); PureAssert.Throws<ArgumentOutOfRangeException>(delegate { MainTabAndAlertRoutingModel.DashboardFor((RoutingAction)(-1)); }); });
            runner.Add("46B grouped bilingual counts", delegate { var row = MainTabAndAlertRoutingModel.Aggregate(new RoutingAlert[] { Alert("a", "X", 0, 0), Alert("b", "X", 1, 0) })[0]; PureAssert.IsTrue(MainTabAndAlertRoutingModel.Tooltip(row, false).EndsWith("Conditions: 2")); PureAssert.IsTrue(MainTabAndAlertRoutingModel.Tooltip(row, true).EndsWith("\u4ef6\u6570\uff1a2")); });
        }
    }
}
