using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.World
{
    public enum DiplomaticSituation
    {
        Greeting, TradeOffer, TreatySigned, Warning, WarDeclared, Ceasefire,
        ReinforcementArrived, Gratitude
    }

    public sealed class BilingualTextEntry
    {
        public string Key { get; private set; }
        public string English { get; private set; }
        public string Japanese { get; private set; }
        internal BilingualTextEntry(string key, string english, string japanese)
        { Key = key; English = english; Japanese = japanese; }
    }

    // {0} is the other party or location; {1} is the subject, where present.
    // Culture keys and route IDs are those of InheritanceStartRoutes, not runtime faction IDs.
    public static class DiplomacyAndEventTextBankModel
    {
        private static readonly string[] Cultures = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static readonly string[] Routes = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark", "four-fires-one-home", "six-hands-home" };
        private static readonly ReadOnlyCollection<BilingualTextEntry> entries = CreateEntries();
        private static readonly Dictionary<string, BilingualTextEntry> byKey = Index(entries);
        public static ReadOnlyCollection<BilingualTextEntry> Entries { get { return entries; } }

        private static Dictionary<string, BilingualTextEntry> Index(IEnumerable<BilingualTextEntry> values)
        {
            Dictionary<string, BilingualTextEntry> result = new Dictionary<string, BilingualTextEntry>(StringComparer.Ordinal);
            foreach (BilingualTextEntry value in values) result.Add(value.Key, value);
            return result;
        }
        private static string Token(string id) { return id.Replace('-', '_'); }
        private static void Add(List<BilingualTextEntry> list, string key, string en, string ja)
        { list.Add(new BilingualTextEntry(key, en, ja)); }
        private static ReadOnlyCollection<BilingualTextEntry> CreateEntries()
        {
            List<BilingualTextEntry> list = new List<BilingualTextEntry>();
            string[,] en = {
                { "{0}, sit beside our fire. We remember the names of those who come in peace.", "Let {0} bring {1} to our hearth; we will weigh its story as well as its price.", "We set this treaty with {0} among the names we keep. Let future hands honor it.", "{0}, even old stones can crack. Turn back from {1} before memory becomes grief.", "{0} has chosen war over remembrance. We will defend our dead and our living.", "Let the fires fall quiet, {0}. We will bury our dead and keep this ceasefire.", "Our guardians have reached {0}. Their shields stand with yours until the danger passes.", "{0}, your kindness will be spoken at our hearth long after this night." },
                { "{0}, you are welcome under our branches. A strong root makes room for another.", "We offer {1} to {0}. Fair exchange, like a graft, should nourish both sides.", "Our word to {0} takes root today. We will tend this treaty through lean seasons.", "{0}, your hand is cutting at {1}. Stop before the wound reaches the roots.", "{0}, you have struck too deep. Irontree stands together and answers with steel.", "Let the blades rest, {0}. A ceasefire gives damaged roots a chance to mend.", "Our reinforcements have reached {0}; together we will hold the line like roots in stone.", "{0}, you stood with us in hard ground. We will not forget that strength." },
                { "{0}, come close to the forge. Speak plainly; there is work to be done.", "{0}, we can exchange {1}. Show us sound goods and we will offer the same.", "The agreement with {0} is hammered and sealed. Now let us put it to work.", "{0}, stop meddling with {1}. One more blow in the wrong place will break it.", "{0}, you have left us no peaceful bargain. Light the furnaces; we march to war.", "Quench the blades, {0}. We accept a ceasefire and time to repair what we can.", "Our crews have arrived at {0}, equipped and ready. Tell them where the line needs holding.", "{0}, you came through when the work was hardest. You have our thanks and our respect." },
                { "{0}, Whitecrown receives you with courtesy. May our words be worthy of the occasion.", "We invite {0} to consider an exchange of {1}; let the terms be clear to both courts.", "The treaty with {0} bears our seal. Honor requires that we uphold its terms.", "{0}, your conduct concerning {1} endangers our accord. Correct it while courtesy still permits.", "{0}, our appeals have gone unanswered. Whitecrown declares war and assumes its burden.", "{0}, we accept a ceasefire. Let restraint give our envoys room to seek a settlement.", "Our sworn retainers have arrived at {0}. They will stand beside your defenders with honor.", "{0}, your aid has earned the gratitude of our court and the trust behind it." },
                { "{0}, welcome to our shore. Share a meal before we speak of the currents ahead.", "{0}, the tide has brought {1} within reach. Shall we trade and send both boats home fuller?", "Our treaty with {0} is set like a harbor light. May it guide us through rough water.", "{0}, the current around {1} is turning dangerous. Change course before we collide.", "{0}, you have sailed past every warning. We meet you now on a tide of war.", "Lower your sails, {0}. We accept a ceasefire and a chance for calmer waters.", "Our crews have landed at {0}. They bring steady hands to stand with your defenders.", "{0}, you pulled us clear of deep water. Our harbor will remember your kindness." },
                { "{0}, your signal reaches us clearly. Come, let us compare horizons.", "{0}, we propose an exchange of {1}. A good bargain opens a route for both of us.", "The agreement with {0} is marked on our charts. May it guide many safe journeys.", "{0}, your course around {1} is unsafe. Correct it before our paths cross in anger.", "{0}, the warning beacons have failed. Skymark declares war and will defend its routes.", "Extinguish the signal fires, {0}. A ceasefire gives us room to chart another course.", "Our scouts and reinforcements have reached {0}. Your defenders can count on their support.", "{0}, your help was a beacon when we needed one. We will carry word of it far." }
            };
            string[,] ja = {
                { "{0}、火のそばへ。私たちは平和を携えて来た者の名を忘れません。", "{0}は{1}を炉端へ。値だけでなく、その品の物語も量りましょう。", "{0}との条約を、受け継ぐ名の中に刻みます。後の手もこれを守れますように。", "{0}、古い石も割れるもの。{1}から手を引いてください。記憶が悲しみに変わる前に。", "{0}は追憶より戦いを選びました。私たちは死者と生者を守ります。", "{0}、火を静めましょう。死者を弔い、この停戦を守ります。", "守り手たちが{0}に着きました。危険が去るまで、あなた方と共に盾を構えます。", "{0}、あなたの親切は今夜が過ぎても、私たちの炉端で語り継がれます。" },
                { "{0}、枝の下へようこそ。強い根は、別の根の居場所も作るものです。", "{0}に{1}を提案します。接ぎ木のように、互いを育てる取引にしましょう。", "{0}への約束は今日根を下ろしました。苦しい季節にも、この条約を育てます。", "{0}、あなたの手は{1}を傷つけています。傷が根に届く前にやめてください。", "{0}、傷はあまりに深い。鉄樹は団結し、刃をもって応じます。", "{0}、刃を休めましょう。停戦があれば、傷ついた根も癒やせます。", "援軍が{0}に到着しました。岩に張る根のように、共に戦線を支えます。", "{0}、厳しい地で共に立ってくれました。その強さを忘れません。" },
                { "{0}、炉の近くへ。率直に話そう。やるべき仕事は山ほどある。", "{0}、{1}を交換しよう。確かな品には、こちらも確かな品で応える。", "{0}との合意は鍛え上げ、封をした。さあ、役立てよう。", "{0}、{1}に手を出すな。間違った場所をもう一度叩けば壊れる。", "{0}、平和な取引の道は閉ざされた。炉に火を入れろ、戦いに出る。", "{0}、刃を冷やそう。停戦を受け入れ、直せるものを直す時間にする。", "仲間が装備を整えて{0}に着いた。どこを守ればいいか伝えてくれ。", "{0}、一番苦しい仕事を支えてくれた。感謝と敬意を贈る。" },
                { "{0}、白冠は礼をもってお迎えします。この場にふさわしい言葉を交わしましょう。", "{0}に{1}の交換を提案します。双方に明確な条件を定めましょう。", "{0}との条約に印を押しました。その条項を守ることが私たちの名誉です。", "{0}、{1}を巡る行動は合意を危うくしています。礼を尽くせるうちに改めてください。", "{0}、呼びかけに応えてはいただけませんでした。白冠は戦争を宣言し、その重みを負います。", "{0}、停戦を受け入れます。自制によって使節が和解を探る余地を作りましょう。", "誓いを立てた従士が{0}に到着しました。あなた方の守り手と共に名誉をもって立ちます。", "{0}、ご援助に宮廷の感謝を贈ります。その背後にある信頼にも。" },
                { "{0}、私たちの岸へようこそ。先の流れを語る前に食事を分け合いましょう。", "{0}、潮が{1}を運んできました。取引して、互いの船を豊かに帰しませんか。", "{0}との条約を港の灯のように掲げます。荒波の中でも道を示しますように。", "{0}、{1}の周りの流れが危うくなっています。ぶつかる前に進路を変えてください。", "{0}、警告をすべて通り過ぎましたね。今、私たちは戦いの潮で迎えます。", "{0}、帆を下ろしましょう。停戦を受け入れ、穏やかな海を待ちます。", "私たちの仲間が{0}に上陸しました。頼れる手で守り手と共に立ちます。", "{0}、深い海から私たちを引き上げてくれました。港はその親切を忘れません。" },
                { "{0}、あなたの信号はよく届いています。さあ、互いの地平を比べましょう。", "{0}、{1}の交換を提案します。良い取引は双方に道を開きます。", "{0}との合意を航路図に記しました。多くの安全な旅を導きますように。", "{0}、{1}を巡る進路は危険です。怒りの中で道が交わる前に修正してください。", "{0}、警告の灯は届きませんでした。空標は戦争を宣言し、航路を守ります。", "{0}、信号火を消しましょう。停戦があれば別の道を描けます。", "斥候と援軍が{0}に到着しました。あなた方の守り手を支えます。", "{0}、必要な時にあなたの助けは道標となりました。この話を遠くまで伝えます。" }
            };
            for (int c = 0; c < Cultures.Length; c++)
                for (int s = 0; s < 8; s++)
                    Add(list, "INH_Dialogue_" + Cultures[c] + "_" + ((DiplomaticSituation)s).ToString(), en[c, s], ja[c, s]);

            string[] eventEnTitle = { "Festival of the season", "A fair of shared craft", "An envoy at the gate", "Caravans on the road", "Supply lines disrupted", "Signs of the swarm", "Pressure on the frontier", "Relief for recovery" };
            string[] eventJaTitle = { "季節の祭り", "技を分かち合う市", "門前の使節", "街道を行く交易隊", "補給路の混乱", "群れの兆し", "前線への圧力", "復興への支援" };
            string[] eventEnBody = { "At {0}, neighbors prepare a seasonal festival. Their songs and shared table offer a welcome pause from daily work.", "Artisans gather at {0} to compare tools and ideas. Visitors bring lessons as valuable as the goods they carry.", "An envoy has reached {0} bearing a message from {1}. A careful hearing may shape the relationship ahead.", "Caravans are converging on {0}, carrying goods and news from distant settlements. The roads are unusually busy.", "A disruption has delayed supplies bound for {0}. Review local reserves while the route is restored.", "Scouts near {0} report unsettling traces of the Reduction Swarm. Watch the approaches and prepare without panic.", "The Reduction Swarm is pressing toward {0}. Defenders should prepare for danger and protect those in its path.", "Relief has reached {0} after recent hardship. Supplies and helping hands offer the settlement room to recover." };
            string[] eventJaBody = { "{0}で人々が季節の祭りを準備しています。歌と食卓を分かち合い、日々の仕事からひと息つけそうです。", "{0}に職人が集まり、道具と知恵を比べています。訪問者は品物と同じほど貴重な学びを携えています。", "{1}からの伝言を携えた使節が{0}に到着しました。丁寧に耳を傾ければ、今後の関係が変わるかもしれません。", "交易隊が遠い集落の品と知らせを運び、{0}に集まっています。街道はいつになく賑やかです。", "混乱により{0}へ向かう補給が遅れています。経路が復旧するまで、現地の備蓄を確認しましょう。", "{0}近くの斥候が還元群の不穏な痕跡を報告しました。慌てず接近路を見張り、備えましょう。", "還元群が{0}へ迫っています。守り手は危険に備え、進路上の人々を守ってください。", "苦難の後、{0}に支援が届きました。物資と助けの手が、集落に立ち直る余地をもたらします。" };
            for (int i = 0; i < 8; i++)
            {
                string prefix = "INH_Text_Event_" + ((CulturalEventCategory)i).ToString();
                Add(list, prefix + "_Title", eventEnTitle[i], eventJaTitle[i]);
                Add(list, prefix + "_Body", eventEnBody[i], eventJaBody[i]);
            }
            string[] startEnTitle = { "A fire among the stones", "Roots in new soil", "The first forge", "A crown without a court", "Beyond the familiar shore", "A new horizon", "Four fires, one home", "A home built by six hands" };
            string[] startJaTitle = { "石の間の火", "新天地に張る根", "最初の炉", "宮廷のない冠", "見慣れた岸の向こう", "新たな地平", "四つの火、ひとつの家", "六つの手で築く家" };
            string[] startEnBody = { "Three travelers of Starmound arrive at {0}, carrying memories of those who came before. Build a hearth where their stories can continue.", "Three travelers of Irontree reach {0}. Put down roots, share the work, and make a place that can weather hard seasons.", "Three travelers of Forge arrive at {0} with tools and determined hands. The first shelter is only the beginning of what they can make.", "Three travelers of Whitecrown reach {0} far from familiar halls. Here, duty begins with shelter, food, and care for one another.", "Three travelers of Tidering come ashore at {0}. The old routes lie behind them; a new harbor must be made together.", "Three travelers of Skymark arrive at {0}, looking toward an unfamiliar horizon. Mark a safe path and build a home worth returning to.", "Eight travelers from four cultures reach {0}, two from each. Different customs gather around one hearth; survival will depend on what they build together.", "Six travelers from six cultures arrive at {0}, one from each. No single tradition holds every answer, but six pairs of hands can begin a home." };
            string[] startJaBody = { "星墓の旅人三人が{0}に到着しました。先人の記憶を携え、その物語が続く炉端を築きましょう。", "鉄樹の旅人三人が{0}にたどり着きました。根を下ろし、仕事を分け合い、厳しい季節に耐える場所を作りましょう。", "炉の旅人三人が道具と決意を携えて{0}に到着しました。最初の住まいは、彼らが作るものの始まりにすぎません。", "白冠の旅人三人が、慣れ親しんだ広間を離れて{0}にたどり着きました。ここでは住まいと食料、互いをいたわることから務めが始まります。", "潮環の旅人三人が{0}に上陸しました。古い航路を後に、新しい港を共に築かねばなりません。", "空標の旅人三人が{0}に到着し、見知らぬ地平を見つめています。安全な道を示し、帰りたいと思える家を築きましょう。", "四つの文化から二人ずつ、八人の旅人が{0}にたどり着きました。異なる習慣が一つの炉を囲みます。生き残れるかは、共に何を築くかにかかっています。", "六つの文化から一人ずつ、六人の旅人が{0}に到着しました。一つの伝統ですべての答えは得られませんが、六組の手が家を築き始められます。" };
            for (int i = 0; i < 8; i++)
            {
                string prefix = "INH_Text_Start_" + Token(Routes[i]);
                Add(list, prefix + "_Title", startEnTitle[i], startJaTitle[i]);
                Add(list, prefix + "_Body", startEnBody[i], startJaBody[i]);
            }
            string[] victoryEnTitle = { "A council of six", "The frontier holds", "An archive for tomorrow", "A sphere of thriving cities" };
            string[] victoryJaTitle = { "六国の評議会", "守られた前線", "明日へつなぐ書庫", "繁栄する都市の圏" };
            string[] victoryEnBody = { "At {0}, six nations stand together in peace. Their council has found common ground; keeping it will be the work of generations.", "The frontline at {0} has been purified, and the Reduction Swarm contained. Watchfulness remains, but people can rebuild beyond the walls.", "At {0}, the knowledge of six cultures joins relics and research in a shared archive. Future generations inherit more than any one people could preserve alone.", "From {0}, direct cities and delegated settlements flourish in lasting stability. Roads carry supplies, news, and the promise of another ordinary day." };
            string[] victoryJaBody = { "{0}で六国が平和のうちに手を取りました。評議会は合意に達しましたが、それを守り続けるのは後の世代の仕事です。", "{0}の前線は浄化され、還元群は封じ込められました。警戒は続きますが、人々は壁の向こうで暮らしを立て直せます。", "{0}の共有書庫に、六文化の知恵と遺物、研究が集まりました。後の世代は、一つの民だけでは守れなかったものを受け継ぎます。", "{0}を中心に、直轄都市と委任拠点が安定の中で繁栄しています。街道は物資と知らせ、そして明日も続く日常への希望を運びます。" };
            for (int i = 0; i < 4; i++)
            {
                string prefix = "INH_Text_Victory_" + ((CampaignVictoryPath)i).ToString();
                Add(list, prefix + "_Title", victoryEnTitle[i], victoryJaTitle[i]);
                Add(list, prefix + "_Body", victoryEnBody[i], victoryJaBody[i]);
            }
            list.Sort(delegate(BilingualTextEntry a, BilingualTextEntry b) { return StringComparer.Ordinal.Compare(a.Key, b.Key); });
            return list.AsReadOnly();
        }

        private static BilingualTextEntry Find(string key)
        { BilingualTextEntry result; if (!byKey.TryGetValue(key, out result)) throw new ArgumentException("Unknown text key.", "key"); return result; }
        public static BilingualTextEntry Dialogue(string cultureKey, DiplomaticSituation situation)
        {
            if (cultureKey == null) throw new ArgumentNullException("cultureKey");
            if (Array.IndexOf(Cultures, cultureKey) < 0) throw new ArgumentException("Unknown culture.", "cultureKey");
            if ((int)situation < 0 || (int)situation >= 8) throw new ArgumentOutOfRangeException("situation");
            return Find("INH_Dialogue_" + cultureKey + "_" + situation.ToString());
        }
        public static BilingualTextEntry Event(CulturalEventCategory category, bool title)
        {
            if ((int)category < 0 || (int)category >= 8) throw new ArgumentOutOfRangeException("category");
            return Find("INH_Text_Event_" + category.ToString() + (title ? "_Title" : "_Body"));
        }
        public static BilingualTextEntry Start(string routeId, bool title)
        {
            if (routeId == null) throw new ArgumentNullException("routeId");
            if (Array.IndexOf(Routes, routeId) < 0) throw new ArgumentException("Unknown route.", "routeId");
            return Find("INH_Text_Start_" + Token(routeId) + (title ? "_Title" : "_Body"));
        }
        public static BilingualTextEntry Victory(CampaignVictoryPath path, bool title)
        {
            if ((int)path < 0 || (int)path >= 4) throw new ArgumentOutOfRangeException("path");
            return Find("INH_Text_Victory_" + path.ToString() + (title ? "_Title" : "_Body"));
        }
        private sealed class Utf8StringWriter : StringWriter
        { public override Encoding Encoding { get { return new UTF8Encoding(false); } } }
        public static string ExportKeyedXml(bool japanese)
        {
            XmlWriterSettings settings = new XmlWriterSettings { Indent = true, NewLineChars = "\n", NewLineHandling = NewLineHandling.Replace, Encoding = new UTF8Encoding(false) };
            using (Utf8StringWriter output = new Utf8StringWriter())
            {
                using (XmlWriter writer = XmlWriter.Create(output, settings))
                {
                    writer.WriteStartDocument(); writer.WriteStartElement("LanguageData");
                    foreach (BilingualTextEntry entry in entries) writer.WriteElementString(entry.Key, japanese ? entry.Japanese : entry.English);
                    writer.WriteEndElement(); writer.WriteEndDocument();
                }
                return output.ToString();
            }
        }
        public static LocalizationAuditReport Audit()
        { return LocalizationGlossaryAndParityAuditor.Audit(ExportKeyedXml(false), ExportKeyedXml(true)); }
        // SHA-256 of UTF-8 EN and JA XML, each prefixed with its four-byte big-endian length.
        public static string Digest()
        {
            using (MemoryStream bytes = new MemoryStream())
            {
                foreach (bool japanese in new bool[] { false, true })
                {
                    byte[] part = Encoding.UTF8.GetBytes(ExportKeyedXml(japanese));
                    int n = part.Length;
                    bytes.WriteByte((byte)(n >> 24)); bytes.WriteByte((byte)(n >> 16)); bytes.WriteByte((byte)(n >> 8)); bytes.WriteByte((byte)n);
                    bytes.Write(part, 0, n);
                }
                using (SHA256 sha = SHA256.Create())
                {
                    byte[] hash = sha.ComputeHash(bytes.ToArray());
                    StringBuilder result = new StringBuilder(64);
                    foreach (byte b in hash) result.Append(b.ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
                    return result.ToString();
                }
            }
        }
    }
}
