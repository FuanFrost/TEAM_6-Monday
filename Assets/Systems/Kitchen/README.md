# Kitchen gameplay

Open `Assets/Scenes/TestScene.unity` for the wired sample. Playtesting is manual;
the temporary kitchen tests and test-runner menu have been removed. Runtime
configuration checks still report missing references and impossible recipes.

## Features

- One portable plate, one held item, ordered ingredient deposits and composed
  world/follower artwork. Drop/recollect preserves ingredient instances and order.
- Grounded plate drops clear the supporting floor without bypassing wall, ceiling
  or world-item overlap checks. Smaller ingredients retain their existing drop height.
- Seeded sandwich recipes choose a random available ingredient for both matching
  ends, plus 1–3 distinct middle ingredients from the remaining pool. Only the
  matching ends repeat. Small pools use fewer middle slots; at least two distinct
  available ingredients are required. There is no dedicated Bun item.
- Delivery accepts the exact ingredient sequence or its complete reverse. For
  example, ingredient IDs `c,b,a,v,c` and `c,v,a,b,c` are equivalent deliveries.
  Counts and preparations must still match; other permutations fail.
- Correct and incorrect deliveries consume the plate and contents and atomically
  respawn one empty plate. Expiration leaves the held/placed plate untouched.
- The return/submission station uses the reusable Interact Prompt and current binding.
- One customer starts at the front with an active order. Four reserved customers
  join at timed intervals until the five-position line is full. Departures reserve
  delayed replacements without over-spawning, even while the line is filling.
- Only the front customer's arrival can activate an order, after the configured
  advance delay. Patience drives happy → neutral → angry emoji.
- Each new customer draws a body sprite from an authored list without replacement.
  Every distinct sprite is used once before the pool refills; immediate repeats across
  pool boundaries are avoided when more than one sprite is available. A world-space UI
  Image stretches to reusable bounds with Preserve Aspect enabled, fitting different
  source sizes without distortion. Walking customers bob and rotate in a waddle;
  order cards and emoji remain upright. Arrivals settle without rerolling appearance.
- Customer requests show only the ingredient stack: they nest the actual Plate prefab
  with its base plate SpriteRenderer disabled, sharing the real plate's vertical layout,
  ingredient sprites, sizing and composition code. Recipe previews are visuals only,
  never extra inventory items or interaction targets.
- Success builds score and streak; failure resets streak without deducting points.
  Successful/failed order counts are tracked. Scoring remains an explicitly tunable
  placeholder, not a verified Overcooked formula.

## Reusable prefabs and tuning

`Prefabs/Kitchen Setup.prefab` bundles dispensers, plate respawn anchor, follower,
submission station, customer line and scoreboard. In another scene, assign the
host's **Player** and the player's **KitchenInteraction → Host**. Movement, platforms
and camera bounds remain level-specific.

The bundle nests reusable `Ingredient Box`, `Held Item Follower`, `Customer Line`,
`Submission Station` and `Scoreboard` prefabs. `Customer Line` spawns `Customer`,
which contains `Body Bounds/Body Image` and nests `Order Card`. Each card nests
`Plate`, exactly the same prefab used for placed plates. All plate compositions
share `Ingredient Visual` and `PlateContentLayout`. Edit these source prefabs instead
of making scene-only duplicates.
Runtime views never own a competing inventory, patience timer or score.

- **Level Sandwich.asset → Ingredient Pool:** available ingredients used for the
  matching ends and unique fillings.
- **Customer Service.asset → Initial Arrival Interval:** seconds between the four
  arrivals after the initial customer. Default: two seconds (arrivals at 2/4/6/8).
- **Customer Service.asset:** patience, emoji thresholds, advance/replacement delay,
  base reward and multiplier cap. Reward is `baseReward × min(streak, cap)` on success.
- **Customer Line.prefab → Customer Sprites:** sprites are drawn without replacement
  using a separate seeded visual random source, refilling only after all choices are
  used. Duplicate entries are ignored. Each customer keeps its assigned sprite.
- **Customer.prefab → Body Bounds:** world-space Canvas with a 150 × 150 rectangle
  at 0.01 scale, giving readable 1.5 × 1.5 world-unit bounds by default. Resize this
  rectangle to change customer size. **Body Image** stretches to the bounds, uses
  a Simple Image with **Preserve Aspect** enabled, and never uses native sprite size.
- **Customer.prefab:** movement speed, bob amplitude/frequency and **Waddle Angle**
  in degrees. Only Body Image is animated; the card and emoji stay upright. The body
  Canvas sorts at order 5, behind the player's order 10; request/emoji indicators
  retain their higher orders for readability.
- **Plate.prefab:** shared plate/request artwork and ingredient stack spacing,
  offsets and scaling. Changes here affect both placed plates and request previews.

## Manual editor checklist

1. Enter Play Mode: one empty plate and one customer appear; the first order is active.
2. Watch the line grow to five over time. Later customers enter from Spawn, use the
   configured body-sprite choices, waddle while walking and settle when they arrive.
3. Use **E** to collect/deposit/pick up and **Q** to drop. Drop the plate while grounded
   in both directions. Walls, low ceilings and nearby items must still block unsafe drops.
4. Assemble a recipe; compare the customer request with the world plate and follower:
   ingredient sprites, stack layout and sizes should match. Drop/recollect repeatedly
   without losing, duplicating or rearranging contents.
5. Submit both forward and fully reversed recipes at **SERVE**. Both succeed once,
   increase score/streak, advance the line and respawn one empty plate.
6. Submit an empty, short, incorrect or non-reversed permutation. It fails, resets
   streak and respawns an empty plate. Empty hands/raw ingredients cannot submit.
7. Let patience expire with a filled plate held, then placed. Emoji stages change;
   the plate and its contents must remain where they were.
8. Serve customers while the initial line is still filling. Initial arrivals plus
   replacements must never exceed five reserved/queued positions; only the front
   arrival activates an order. Check that prompts and recipe cards stay readable.
