# Delegated colonies and caravans

In the Inheritance Sphere, remote management begins with five specialties. Assign your people, invest in facilities, and keep enough supplies at home for a crisis. Check the figures and stock displayed in each window before acting.

## Five specialties and assignments

| Site | Specialty | Skill displayed for assignment |
| --- | --- | --- |
| Frontier Agri-Outpost | Agriculture | Plants |
| Ridge Mining Outpost | Mining | Mining |
| Anvil Forge Outpost | Forging | Crafting |
| Crossroad Trade Post | Trade | Social |
| Sanctuary Medical Post | Medicine | Medicine |

1. Open **Delegated Roster & Crisis Control**, choose **Delegated Roster & Transfers**, and select a site.
2. Review the home candidates' skill levels and aptitude badges, then choose **Assign**. Pack animals have their own badge.
3. To change sites, **Unassign** the person or animal first, then assign them elsewhere. Duplicate assignment is blocked.

This is an assignment record. The original-pawn custody feature described below is a separate operation.

## Upgrade facilities

Open **Delegated Facility Upgrades (T1-T3)**, select **Facilities**, and choose **Upgrade** for a specialty. The cost comes from the home map; the ledger shows total investment.

| Current tier | Displayed efficiency | Cost of next upgrade |
| --- | --- | --- |
| Tier 1 | ×1.00 | 60 steel, 80 silver |
| Tier 2 | ×1.35 | 120 steel, 180 silver |
| Tier 3 | ×1.75 | Maximum tier |

An upgrade requires a home map and sufficient resources. Try bringing one specialty to Tier 2 while keeping a reserve for emergencies.

## Choose a crisis response

In **Site Crisis Response (3 Choices)**, select an active crisis. **Frontier Alert Scan** triggers a test crisis.

| Choice | How to decide |
| --- | --- |
| A: Local Defense | No home cost. Check the displayed success estimate. Success gives bonus supplies; a failed attempt can return an assignee, and an unstaffed site is suspended. |
| B: Emergency Airlift | Spend the indicated home supplies for guaranteed defense and trust recovery. Keep a reserve for it. |
| C: Safe Evacuation | Return assigned people and animals unharmed to the home roster and suspend the site. Use **Resume** in the site list to restart operations. |

Option B costs 35 steel for Raid Approaching, 10 survival meals for Winter Supply Cutoff, or 4 industrial/herbal medicine for Plague & Hygiene Crisis. It cannot run without the required stock.

## Medical triage

Open the medical triage board and inspect **Cases**: minor injury, severe injury, and seasonal epidemic (isolation) appear with their status. **Receive test case** requires a delegated base.

- **Treat: 2 herbal or 1 medicine** uses one available industrial medicine first, otherwise two herbal medicine from the home map.
- A shortage leaves the case **Held unresolved**. Replenish stock, use **Readjust / release** to return it to waiting, and try treatment again.
- Check **Medicine and history** for available medicine and treatment history. A displayed case should not be assumed to represent an individual pawn's actual health condition.

## Plan up to eight supply routes

In the **Caravan & Multi-Outpost Logistics Planner**, adjust colonists, pack animals and cargo in the simulator. Compare estimated load with capacity and the recommended escort count. This is a planning estimate.

The **Scheduled Supply Routes** tab holds up to eight routes. Destinations are Granary, Mining, Foundry, Clinic and Watch Outposts; cargo choices are Food, Steel, Medicine and Preserved Rations. These destination labels are not identical to the five specialty site names above.

1. Cycle destination and cargo, set quantity and interval, and choose **Add Route**. The allowed quantity is 5–1000 and the interval 1–60 days.
2. Use ON/OFF to pause or enable a route and **Del** to remove it. Eight is a maximum, not a requirement.
3. **Test Dispatch Now actually consumes home stock.** Insufficient stock aborts without consumption. A short duplicate-dispatch cooldown follows a dispatch; check the log and remaining stock.

**How this planner works:** the dispatch implementation records the action and consumes stock. It does not establish delivery of physical cargo to the destination, and setting an interval does not establish automatic dispatch. Check physical transport and receipt separately.

## Original-pawn custody and food preview

Custody is a separate feature. Enable it in mod settings, select a stopped player caravan, and register an unoccupied current location with a name. Leave at least one eligible human escort in the caravan and store each pawn individually. Existing maps and settlements cannot be replaced.

Stored pawns are frozen: ordinary hunger, health, aging and production do not advance. Return them to the original caravan, stopped at the same site. If that caravan is missing, a substitute cannot be used. Recover unfinished storage, return or food-maintenance operations first. Disabling the setting still permits existing returns and recovery.

**Food supply preview** estimates the recipient's needs and food carried by the original caravan. It neither reserves nor moves food. Transport reservations or recorded cargo history can restrict candidates; read the displayed reasons before deciding what to do next.
