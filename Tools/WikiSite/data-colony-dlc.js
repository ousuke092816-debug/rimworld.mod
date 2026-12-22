/* Source: PlayerGuide 04 and 06, Japanese and English editions. */
window.WIKI_COLONY_DLC = {
  colonies: [
    { ja: '辺境開拓農場', en: 'Frontier Agri-Outpost', specialty: { ja: '農業', en: 'Agriculture' }, skill: { ja: '栽培', en: 'Plants' } },
    { ja: '稜線採掘拠点', en: 'Ridge Mining Outpost', specialty: { ja: '採掘', en: 'Mining' }, skill: { ja: '採掘', en: 'Mining' } },
    { ja: '鉄床鍛造工房', en: 'Anvil Forge Outpost', specialty: { ja: '鍛造', en: 'Forging' }, skill: { ja: '製作', en: 'Crafting' } },
    { ja: '街道交易中継所', en: 'Crossroad Trade Post', specialty: { ja: '交易', en: 'Trade' }, skill: { ja: '社交', en: 'Social' } },
    { ja: '救護医薬拠点', en: 'Sanctuary Medical Post', specialty: { ja: '医薬', en: 'Medicine' }, skill: { ja: '医術', en: 'Medicine' } }
  ],
  assignment: { ja: '名簿で技能と適性を確認して派遣登録します。異動は帰還解除後に行い、二重登録はできません。名簿登録と元個体保管は別の操作です。', en: 'Check skill and aptitude in the roster before assigning. Unassign before transferring; duplicate assignments are blocked. Roster assignment is separate from original-pawn custody.' },
  facilityTiers: [
    { tier: 1, efficiency: 1, nextSteel: 60, nextSilver: 80 },
    { tier: 2, efficiency: 1.35, nextSteel: 120, nextSilver: 180 },
    { tier: 3, efficiency: 1.75, nextSteel: null, nextSilver: null }
  ],
  crisisChoices: [
    { id: 'A', title: { ja: '現地防衛・現地対応', en: 'Local Defense' }, detail: { ja: '本拠地コストなし。予測成功率を確認。成功でボーナス物資、失敗で配属者が帰還する場合があり、人員不在なら休止します。', en: 'No home cost. Check the success estimate. Success gives bonus supplies; failure may return an assignee, and an unstaffed site is suspended.' } },
    { id: 'B', title: { ja: '緊急空輸救援', en: 'Emergency Airlift' }, detail: { ja: '本拠地の物資を消費して確実に防衛・信頼回復。在庫不足では実行できません。', en: 'Consumes home supplies for guaranteed defense and trust recovery. Insufficient stock prevents use.' }, costs: [
      { crisis: { ja: '敵襲接近', en: 'Raid Approaching' }, cost: { ja: 'スチール35', en: '35 steel' } },
      { crisis: { ja: '冬季補給途絶', en: 'Winter Supply Cutoff' }, cost: { ja: '非常用保存食10', en: '10 survival meals' } },
      { crisis: { ja: '疫病・衛生危機', en: 'Plague & Hygiene Crisis' }, cost: { ja: '標準または薬草の医薬品4', en: '4 industrial or herbal medicine' } }
    ] },
    { id: 'C', title: { ja: '安全退避・一時引揚げ', en: 'Safe Evacuation' }, detail: { ja: '人員と動物を無傷で本拠地名簿に戻し、施設を休止。拠点一覧から再開できます。', en: 'Returns people and animals unharmed to the home roster and suspends the site. Resume it from the site list.' } }
  ],
  logistics: { ja: '補給ルートは最大8件、数量5〜1000、周期1〜60日。実発送テストは本拠地の在庫を消費します。発送処理は消費と記録であり、現物配送や周期による自動発送を保証しません。', en: 'Up to eight routes; quantity 5–1000 and interval 1–60 days. Test dispatch consumes home stock. Dispatch records the action and consumption; it does not establish physical delivery or automatic dispatch.' },
  dlcComparison: [
    { id: 'Base', ja: '六文化、外交、都市、還元群との戦い。DLC 固有操作は利用不可。', en: 'Six cultures, diplomacy, cities, and the struggle against the Reduction Swarm; no DLC-specific actions.' },
    { id: 'Royalty', ja: '公的な爵位と勅許支援。', en: 'Public titles and permit supplies.' },
    { id: 'Ideology', ja: '文化間の合同儀礼。', en: 'Joint cultural ceremonies.' },
    { id: 'Biotech', ja: '文化ゼノパックの合成。', en: 'Cultural genepack synthesis.' },
    { id: 'Odyssey', ja: '軌道中継スキャンと偵察共有。', en: 'Orbital relay scans and shared reconnaissance.' }
  ],
  hubActions: [
    { dlc: 'Royalty', title: { ja: '爵位の叙任', en: 'Bestow a title' }, detail: { ja: 'ホーム拠点の入植者と対象勢力が必要。友好度15、45、75で順に第3位まで。', en: 'Requires a home-map colonist and the target faction. Successive ranks require goodwill 15, 45 and 75.' }, cooldownDays: 0 },
    { dlc: 'Royalty', title: { ja: '勅許支援', en: 'Call a permit drop' }, detail: { ja: '対象勢力の爵位を持つ入植者がホーム拠点に必要。シルバー250と文化別物資。', en: 'Requires a home-map colonist with a title from the faction. Provides 250 silver and culture-specific supplies.' }, cooldownDays: 5 },
    { dlc: 'Ideology', title: { ja: '合同儀礼', en: 'Host a ceremony' }, detail: { ja: 'ホーム拠点が必要。心情のある入植者に文化の記憶を付け、対象文化の友好度を6改善。', en: 'Requires a home map. Eligible colonists receive a cultural mood memory and the selected culture gains 6 goodwill.' }, cooldownDays: 4 },
    { dlc: 'Biotech', title: { ja: '文化ゼノパック', en: 'Synthesize a genepack' }, detail: { ja: 'ホーム拠点と文化の遺伝子定義が必要。友好度15未満ではシルバー180を消費。遺伝子最大2個で、自動適用はされません。', en: 'Requires a home map and cultural gene definitions. Below 15 goodwill, consumes 180 available silver. Contains up to two genes and is not automatically applied.' }, cooldownDays: 3 },
    { dlc: 'Odyssey', title: { ja: '軌道中継スキャン', en: 'Scan the orbital relay' }, detail: { ja: 'ホーム拠点が必要。プラスチール30、部品3、ゴールド15と、六文化への友好度3改善。', en: 'Requires a home map. Provides 30 plasteel, 3 components and 15 gold, and improves goodwill with all six cultures by 3.' }, cooldownDays: 4 }
  ],
  deliveryNote: { ja: '友好度の改善や配送は定義や世界の状態によって反映されない場合があります。結果とホーム拠点を確認してください。', en: 'Goodwill changes and deliveries depend on definitions and world state. Check the result and home map.' },
  faq: [
    { question: { ja: '途中で DLC や Mod を変更しても大丈夫？', en: 'Can I change DLC or mods mid-save?' }, answer: { ja: 'セーブを複製し構成を控えてから、複製で読み込みと再保存を試します。問題があれば元の構成とバックアップに戻します。互換性は保証されません。', en: 'Copy the save and record the setup first. Test loading and saving the copy; restore the original setup and backup if needed. Compatibility is not guaranteed.' } },
    { question: { ja: '古いセーブは？', en: 'What about an older save?' }, answer: { ja: '元データを保全し複製で試します。後から追加した勢力や定義が期待どおり現れるとは限りません。', en: 'Preserve the original and test a copy. Factions or definitions added later may not appear as expected.' } },
    { question: { ja: 'ボタンがない、または使えない？', en: 'Why is a button missing or unavailable?' }, answer: { ja: '該当 DLC と World、Core の読み込み順を確認し、ホーム拠点、勢力、友好度、爵位、シルバー、待機時間を画面のメッセージと照合します。', en: 'Check the relevant DLC, World and Core load order. Check the home map, faction, goodwill, title, silver and cooldown against the on-screen message.' } },
    { question: { ja: '叙任先を選べない？', en: 'Can I select the title recipient?' }, answer: { ja: 'ホーム拠点で最初に見つかった生存中の自由入植者が対象です。対象者や勢力が見つからなければ叙任できません。', en: 'The hub selects the first living free colonist found on the home map. A recipient and faction are required.' } },
    { question: { ja: 'ポッドが見当たらない？', en: 'Where is my drop pod?' }, answer: { ja: 'ホームマップと着地点を確認し、少し時間を進めます。配送は失敗する場合もあるため、実際の到着を確認しバックアップを残します。', en: 'Check the home map and landing area and let time pass. Delivery can fail; verify arrival and keep a backup.' } },
    { question: { ja: 'エラーが続く？', en: 'What if errors persist?' }, answer: { ja: 'ゲームと Mod の版、読み込み順、有効な DLC、再現手順を控えてログを確認します。共有前に個人情報を除き、バックアップを残して構成を一つずつ確認します。', en: 'Record game and mod versions, load order, active DLC and reproduction steps; inspect the log. Remove personal information before sharing, preserve a backup and check one configuration change at a time.' } }
  ]
};
