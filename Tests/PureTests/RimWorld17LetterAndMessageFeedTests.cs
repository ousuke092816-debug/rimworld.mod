using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Colony;

namespace Inheritance.PureTests
{
    public static class RimWorld17LetterAndMessageFeedTests
    {
        private static RimWorld17LetterAndMessageFeedModel NewFeed(int capacity)
        {
            return new RimWorld17LetterAndMessageFeedModel(capacity, 10, 20, 30, 40, 50);
        }

        private static FeedEnqueueResult Add(RimWorld17LetterAndMessageFeedModel feed, long tick, FeedChannel channel, FeedSeverity severity, string category, string subject, out long id)
        {
            return feed.Enqueue(tick, channel, severity, category, subject, "map:<&>", "Title & <name>", "Line 1\nLine 2", "星墓と鉄樹の炉", "白冠・潮環・空標・還元群・継承圏", out id);
        }

        private static long Accept(RimWorld17LetterAndMessageFeedModel feed, long tick, FeedSeverity severity, string category, string subject)
        {
            long id;
            PureAssert.AreEqual(FeedEnqueueResult.Accepted, Add(feed, tick, FeedChannel.Letter, severity, category, subject, out id));
            PureAssert.IsTrue(id > 0);
            return id;
        }

        private static string Rehash(string xml)
        {
            int start = xml.IndexOf("<feed", StringComparison.Ordinal);
            int end = xml.LastIndexOf("</snapshot>", StringComparison.Ordinal);
            string payload = xml.Substring(start, end - start);
            StringBuilder digest = new StringBuilder();
            using (SHA256 sha = SHA256.Create())
                foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(payload)))
                    digest.Append(b.ToString("x2", CultureInfo.InvariantCulture));
            return "<snapshot sha256=\"" + digest + "\">" + payload + "</snapshot>";
        }

        private static void Reject(string xml)
        {
            PureAssert.Throws<FormatException>(delegate { RimWorld17LetterAndMessageFeedModel.FromXml(xml); });
        }

        public static void Register(TestSuiteRunner runner)
        {
            for (int first = 0; first < 5; first++)
            {
                int initial = first;
                for (int second = 0; second < 5; second++)
                {
                    int incoming = second;
                    runner.Add("feed/cooldown/incoming-severity/" + first + "/" + second, delegate {
                        RimWorld17LetterAndMessageFeedModel feed = NewFeed(3);
                        Accept(feed, 100, (FeedSeverity)initial, "cat", "subject");
                        long id;
                        long expiry = 100 + (incoming + 1) * 10;
                        string before = feed.ToXml();
                        PureAssert.AreEqual(FeedEnqueueResult.Cooldown, Add(feed, expiry - 1, FeedChannel.Message, (FeedSeverity)incoming, "cat", "subject", out id));
                        PureAssert.AreEqual(0L, id);
                        PureAssert.AreEqual(before, feed.ToXml());
                        PureAssert.AreEqual(FeedEnqueueResult.Accepted, Add(feed, expiry, FeedChannel.Message, (FeedSeverity)incoming, "cat", "subject", out id));
                        PureAssert.AreEqual(2L, id);
                    });
                    runner.Add("feed/priority/pair/" + first + "/" + second, delegate {
                        RimWorld17LetterAndMessageFeedModel feed = NewFeed(1);
                        Accept(feed, 0, (FeedSeverity)initial, "cat", "one");
                        string before = feed.ToXml();
                        long id;
                        bool canEvict = initial < 3 && initial <= incoming;
                        PureAssert.AreEqual(canEvict ? FeedEnqueueResult.Accepted : FeedEnqueueResult.Capacity, Add(feed, 1, FeedChannel.Message, (FeedSeverity)incoming, "cat", "two", out id));
                        PureAssert.AreEqual(canEvict ? 2L : 0L, id);
                        PureAssert.AreEqual(canEvict ? FeedEntryState.Evicted : FeedEntryState.Unread, feed.Entries[0].State);
                        PureAssert.AreEqual(1, feed.ActiveCount);
                        if (!canEvict) PureAssert.AreEqual(before, feed.ToXml());
                    });
                }
            }

            for (int severity = 0; severity < 5; severity++)
            {
                int s = severity;
                for (int channel = 0; channel < 2; channel++)
                {
                    int c = channel;
                    for (int state = 0; state < 3; state++)
                    {
                        int stateIndex = state;
                        runner.Add("feed/roundtrip/state/" + severity + "/" + channel + "/" + state, delegate {
                            RimWorld17LetterAndMessageFeedModel feed = NewFeed(2);
                            long id;
                            PureAssert.AreEqual(FeedEnqueueResult.Accepted, Add(feed, 12, (FeedChannel)c, (FeedSeverity)s, "事件", "subject<&>", out id));
                            if (stateIndex == 1) PureAssert.IsTrue(feed.MarkRead(id));
                            if (stateIndex == 2) PureAssert.IsTrue(feed.Dismiss(id));
                            string xml = feed.ToXml();
                            RimWorld17LetterAndMessageFeedModel copy = RimWorld17LetterAndMessageFeedModel.FromXml(xml);
                            FeedEntry e = copy.Entries[0];
                            PureAssert.AreEqual(xml, copy.ToXml());
                            PureAssert.AreEqual((FeedSeverity)s, e.Severity);
                            PureAssert.AreEqual((FeedChannel)c, e.Channel);
                            PureAssert.AreEqual((FeedEntryState)stateIndex, e.State);
                            PureAssert.AreEqual(12L, e.Tick);
                            PureAssert.AreEqual("subject<&>", e.SubjectId);
                            PureAssert.AreEqual("map:<&>", e.LookTarget);
                            PureAssert.AreEqual("Title & <name>", e.Title(false));
                            PureAssert.AreEqual("Line 1\nLine 2", e.Body(false));
                            PureAssert.AreEqual("星墓と鉄樹の炉", e.Title(true));
                            PureAssert.AreEqual("白冠・潮環・空標・還元群・継承圏", e.Body(true));
                            PureAssert.AreEqual(stateIndex == 2 ? 0 : 1, copy.ActiveCount);
                        });
                    }
                }
            }

            for (int i = 0; i < 20; i++)
            {
                int offset = i;
                runner.Add("feed/key/case-and-identity/" + i, delegate {
                    RimWorld17LetterAndMessageFeedModel feed = NewFeed(5);
                    string key = "key" + offset.ToString(CultureInfo.InvariantCulture);
                    Accept(feed, 0, FeedSeverity.PositiveEvent, key, "pawn");
                    long id;
                    PureAssert.AreEqual(FeedEnqueueResult.Cooldown, Add(feed, 1, FeedChannel.Message, FeedSeverity.PositiveEvent, key, "pawn", out id));
                    PureAssert.AreEqual(0L, id);
                    PureAssert.AreEqual(FeedEnqueueResult.Accepted, Add(feed, 1, FeedChannel.Message, FeedSeverity.PositiveEvent, key.ToUpperInvariant(), "pawn", out id));
                    PureAssert.AreEqual(FeedEnqueueResult.Accepted, Add(feed, 1, FeedChannel.Letter, FeedSeverity.PositiveEvent, key, "Pawn", out id));
                    PureAssert.AreEqual(3, feed.ActiveCount);
                });
            }

            AddBehaviorTests(runner);
            AddXmlTests(runner);
        }

        private static void AddBehaviorTests(TestSuiteRunner runner)
        {
            runner.Add("feed/flood/1000-events-preserves-critical", delegate {
                RimWorld17LetterAndMessageFeedModel feed = NewFeed(8);
                long big = Accept(feed, 0, FeedSeverity.ThreatBig, "critical", "big");
                long death = Accept(feed, 0, FeedSeverity.Death, "critical", "death");
                for (int i = 0; i < 1000; i++)
                {
                    long id;
                    FeedSeverity severity = (FeedSeverity)(i % 3);
                    FeedEnqueueResult result = Add(feed, i + 1, FeedChannel.Message, severity, "flood", i.ToString(CultureInfo.InvariantCulture), out id);
                    PureAssert.IsTrue(result == FeedEnqueueResult.Accepted || result == FeedEnqueueResult.Capacity);
                    PureAssert.AreEqual(result == FeedEnqueueResult.Accepted, id > 0);
                    PureAssert.IsTrue(feed.ActiveCount <= 8);
                }
                PureAssert.AreEqual(FeedEntryState.Unread, feed.Entries[(int)big - 1].State);
                PureAssert.AreEqual(FeedEntryState.Unread, feed.Entries[(int)death - 1].State);
                PureAssert.AreEqual(8, feed.ActiveCount);
                for (int i = 0; i < feed.Entries.Count; i++)
                    if (feed.Entries[i].State == FeedEntryState.Unread && feed.Entries[i].Category == "flood")
                        PureAssert.AreEqual(FeedSeverity.ThreatSmall, feed.Entries[i].Severity);
            });
            runner.Add("feed/eviction/lowest-then-oldest-including-read", delegate {
                RimWorld17LetterAndMessageFeedModel feed = NewFeed(4);
                long neutral = Accept(feed, 0, FeedSeverity.NeutralEvent, "c", "n");
                long oldest = Accept(feed, 1, FeedSeverity.PositiveEvent, "c", "old");
                long newest = Accept(feed, 2, FeedSeverity.PositiveEvent, "c", "new");
                Accept(feed, 3, FeedSeverity.ThreatSmall, "c", "s");
                PureAssert.IsTrue(feed.MarkRead(oldest));
                Accept(feed, 4, FeedSeverity.NeutralEvent, "c", "incoming");
                PureAssert.AreEqual(FeedEntryState.Evicted, feed.Entries[(int)oldest - 1].State);
                PureAssert.AreEqual(FeedEntryState.Unread, feed.Entries[(int)newest - 1].State);
                PureAssert.AreEqual(FeedEntryState.Unread, feed.Entries[(int)neutral - 1].State);
                PureAssert.IsFalse(feed.MarkRead(oldest));
                PureAssert.IsFalse(feed.Dismiss(oldest));
            });
            runner.Add("feed/state/read-dismiss-and-invalid-ids", delegate {
                RimWorld17LetterAndMessageFeedModel feed = NewFeed(1);
                long first = Accept(feed, 0, FeedSeverity.ThreatBig, "c", "a");
                PureAssert.IsFalse(feed.MarkRead(0)); PureAssert.IsFalse(feed.Dismiss(-1)); PureAssert.IsFalse(feed.Dismiss(long.MaxValue));
                PureAssert.IsTrue(feed.MarkRead(first)); PureAssert.IsFalse(feed.MarkRead(first));
                PureAssert.AreEqual(1, feed.ActiveCount);
                long ignored;
                PureAssert.AreEqual(FeedEnqueueResult.Capacity, Add(feed, 1, FeedChannel.Message, FeedSeverity.Death, "c", "b", out ignored));
                PureAssert.IsTrue(feed.Dismiss(first)); PureAssert.IsFalse(feed.Dismiss(first)); PureAssert.IsFalse(feed.MarkRead(first));
                PureAssert.AreEqual(0, feed.ActiveCount);
                PureAssert.AreEqual(2L, Accept(feed, 1, FeedSeverity.Death, "c", "b"));
                PureAssert.AreEqual(FeedEntryState.Dismissed, feed.Entries[0].State);
            });
            runner.Add("feed/cooldown/dismissed-and-evicted-history", delegate {
                RimWorld17LetterAndMessageFeedModel feed = NewFeed(1);
                long first = Accept(feed, 0, FeedSeverity.PositiveEvent, "c", "a");
                Accept(feed, 1, FeedSeverity.NeutralEvent, "c", "b");
                PureAssert.AreEqual(FeedEntryState.Evicted, feed.Entries[0].State);
                long id;
                PureAssert.AreEqual(FeedEnqueueResult.Cooldown, Add(feed, 9, FeedChannel.Message, FeedSeverity.PositiveEvent, "c", "a", out id));
                PureAssert.IsTrue(feed.Dismiss(2));
                PureAssert.AreEqual(FeedEnqueueResult.Accepted, Add(feed, 10, FeedChannel.Message, FeedSeverity.PositiveEvent, "c", "a", out id));
                PureAssert.AreEqual(3L, id);
                PureAssert.IsFalse(feed.Dismiss(first));
                PureAssert.AreEqual(FeedEnqueueResult.Cooldown, Add(feed, 20, FeedChannel.Message, FeedSeverity.NeutralEvent, "c", "b", out id));
                PureAssert.AreEqual(FeedEnqueueResult.Accepted, Add(feed, 21, FeedChannel.Message, FeedSeverity.NeutralEvent, "c", "b", out id));
            });
            runner.Add("feed/cooldown/rejections-do-not-advance-clock", delegate {
                RimWorld17LetterAndMessageFeedModel feed = NewFeed(1);
                Accept(feed, 10, FeedSeverity.ThreatBig, "c", "a");
                long id;
                PureAssert.AreEqual(FeedEnqueueResult.Cooldown, Add(feed, 49, FeedChannel.Letter, FeedSeverity.ThreatBig, "c", "a", out id));
                PureAssert.AreEqual(FeedEnqueueResult.Capacity, Add(feed, 100, FeedChannel.Letter, FeedSeverity.Death, "c", "b", out id));
                PureAssert.IsTrue(feed.Dismiss(1));
                PureAssert.AreEqual(FeedEnqueueResult.Accepted, Add(feed, 40, FeedChannel.Letter, FeedSeverity.Death, "c", "b", out id));
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { long ignored; Add(feed, 39, FeedChannel.Letter, FeedSeverity.Death, "c", "x", out ignored); });
            });
            runner.Add("feed/cooldown/zero-and-maximum-tick", delegate {
                RimWorld17LetterAndMessageFeedModel feed = new RimWorld17LetterAndMessageFeedModel(2, 0, 0, 0, 0, 0);
                Accept(feed, long.MaxValue, FeedSeverity.PositiveEvent, "c", "s");
                PureAssert.AreEqual(2L, Accept(feed, long.MaxValue, FeedSeverity.PositiveEvent, "c", "s"));
                PureAssert.AreEqual(feed.ToXml(), RimWorld17LetterAndMessageFeedModel.FromXml(feed.ToXml()).ToXml());
            });
        }

        private static void AddXmlTests(TestSuiteRunner runner)
        {
            runner.Add("feed/xml/empty-roundtrip", delegate {
                RimWorld17LetterAndMessageFeedModel feed = NewFeed(5);
                PureAssert.AreEqual(feed.ToXml(), RimWorld17LetterAndMessageFeedModel.FromXml(feed.ToXml()).ToXml());
            });
            runner.Add("feed/xml/history-roundtrip-and-continued-cooldown", delegate {
                RimWorld17LetterAndMessageFeedModel feed = NewFeed(2);
                Accept(feed, 0, FeedSeverity.PositiveEvent, "c", "a");
                long second = Accept(feed, 1, FeedSeverity.NeutralEvent, "c", "b");
                PureAssert.IsTrue(feed.MarkRead(second));
                Accept(feed, 2, FeedSeverity.ThreatBig, "c", "d");
                PureAssert.IsTrue(feed.Dismiss(second));
                string xml = feed.ToXml();
                RimWorld17LetterAndMessageFeedModel loaded = RimWorld17LetterAndMessageFeedModel.FromXml(xml);
                PureAssert.AreEqual(xml, loaded.ToXml());
                PureAssert.AreEqual(FeedEntryState.Evicted, loaded.Entries[0].State);
                PureAssert.AreEqual(FeedEntryState.Dismissed, loaded.Entries[1].State);
                long id;
                PureAssert.AreEqual(FeedEnqueueResult.Cooldown, Add(loaded, 9, FeedChannel.Message, FeedSeverity.PositiveEvent, "c", "a", out id));
                PureAssert.AreEqual(FeedEnqueueResult.Accepted, Add(loaded, 10, FeedChannel.Message, FeedSeverity.PositiveEvent, "c", "a", out id));
                PureAssert.AreEqual(4L, id);
            });
            string[] changes = {
                "version=\"2\"", "capacity=\"0\"", "c0=\"-1\"", "channel=\"Invalid\"", "severity=\"99\"", "tick=\"-1\"",
                "<unknown />", "<category />", "<subject />", "<enTitle />", "<jaTitle />", "<read>999</read>", "<dismiss>999</dismiss>", "<read>1</read><read>1</read>"
            };
            string[] originals = {
                "version=\"1\"", "capacity=\"2\"", "c0=\"10\"", "channel=\"Letter\"", "severity=\"PositiveEvent\"", "tick=\"0\"",
                "<category>c</category>", "<category>c</category>", "<subject>a</subject>", "<enTitle>Title &amp; &lt;name&gt;</enTitle>", "<jaTitle>星墓と鉄樹の炉</jaTitle>", "<read>1</read>", "<dismiss>1</dismiss>", "<read>1</read>"
            };
            for (int i = 0; i < changes.Length; i++)
            {
                int index = i;
                runner.Add("feed/xml/rehash-tamper/" + i, delegate {
                    RimWorld17LetterAndMessageFeedModel feed = NewFeed(2);
                    long id = Accept(feed, 0, FeedSeverity.PositiveEvent, "c", "a");
                    PureAssert.IsTrue(feed.MarkRead(id)); PureAssert.IsTrue(feed.Dismiss(id));
                    string xml = feed.ToXml();
                    PureAssert.IsTrue(xml.Contains(originals[index]));
                    Reject(Rehash(xml.Replace(originals[index], changes[index])));
                });
            }
            runner.Add("feed/xml/digest-and-structural-tampering", delegate {
                RimWorld17LetterAndMessageFeedModel feed = NewFeed(2);
                Accept(feed, 0, FeedSeverity.PositiveEvent, "c", "a");
                string xml = feed.ToXml();
                Reject(xml.Replace("<subject>a</subject>", "<subject>b</subject>"));
                Reject("<!DOCTYPE snapshot [<!ENTITY x 'x'>]>" + xml);
                Reject(xml.Replace("<snapshot ", "<snapshot extra=\"x\" "));
                Reject(xml + " ");
                Reject(Rehash(xml.Replace("<feed ", "<feed extra=\"x\" ")));
                Reject(Rehash(xml.Replace("<add ", "<add extra=\"x\" ")));
                Reject(Rehash(xml.Replace("<subject>a</subject>", "<subject><nested>a</nested></subject>")));
            });
        }
    }
}
