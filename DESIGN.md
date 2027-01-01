# Ghost Mode rules

## Being a ghost
- Lasts until the fight ends; the game then revives you as usual.
- From the turn after you go down, you have turns like everyone else: the team waits until you press
  End Turn (you can undo it). Going down during your own turn still ends that one.
- A ghost with no cards left doesn't hold up the turn.
- You get random ghost cards: 3 in normal fights, 4 in elite fights, 5 in boss fights (fewer if the
  act doesn't have that many yet).
- Each card works once. Allies who already ended their turn can be targeted (they can undo it).
- The cards are in your normal hand, played by dragging (or with a controller).
- A downed player can't trade (this is part of CoopTrade).
- If dying is prevented (Lizard Tail, Fairy in a Bottle), you aren't a ghost.
- Ghosts get no turn during another player's extra turn (Pael's Eye).

## Price
- The nth card in the same turn adds n x 25% to your chance of losing a random relic: 25, then 50,
  then 75 (150% in total).
- The chance so far and what the next card adds are shown above your hand.
- One roll when you're revived. Above 100%: one relic for sure, plus a roll for a second. Resets every fight.
- Starter and Ancient relics are never destroyed. Used-up relics can be.
- A hit with nothing destroyable costs 5 max HP instead. Max HP never goes below 1.
- The roll happens before the game saves, so quitting afterwards can't undo it. Quitting during a
  fight goes back to before the fight, like everything else.
- The run's last boss fight has no price, since there is nothing left to lose: a ghost can use one
  card per turn there instead. With two bosses at the end, only the second one counts; the first has
  the normal rules.

## Cards
Values are for act 1 / 2 / 3. Ghost cards show the type "Ghost" (internally Status) and skip the
game's card play, so no relic or power counts them.

| Card | Effect | Values |
|---|---|---|
| Pale Veil | Ally gains Block | 6 / 10 / 15 |
| Looming | Apply Vulnerable to an enemy | 1 / 2 / 2 |
| Cold Grasp | Apply Weak to an enemy | 1 / 2 / 2 |
| Rattle Chains | Enemy loses Strength this turn | 4 / 7 / 10 |
| Blessing | Ally gains Strength and Dexterity for the fight | 1 / 2 / 2 |
| Whisper | Ally draws cards | - / 1 / 2 |
| Reclaim | Ally takes back a card from their discard pile (ghost picks) | from act 2 |
| Lend Spirit | Ally gains Energy | - / - / 1 |
| Echo | Ally's next card is played twice | act 3 |
| Heirloom | Ally gets a copy of any card in your current combat deck, pays its cost, it Exhausts | all acts |
| Ancestral Wisdom | Upgrade the cards in an ally's hand for the fight | from act 2 |

- Your combat deck is what was in your hand, draw pile and discard pile when you went down, without
  statuses and curses. Upgrades and enchantments come along, temporary cost changes don't.
- Echo is the game's Duplication power, so it ends with the turn.
- A card with nothing to pick (Reclaim on an empty discard pile) isn't used up.
