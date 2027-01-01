# Ghost Mode rules (planned)

## Being a ghost
- Lasts until the fight ends; the game then revives you as usual.
- From the turn after you go down, you have turns like everyone else: the team waits until you press
  End Turn (you can undo it). Going down during your own turn still ends that one.
- A ghost with no cards left doesn't hold up the turn.
- You get random ghost cards: 3 in normal fights, 4 in elite fights, 5 in boss fights.
- Each card works once. Allies who already ended their turn can be targeted (they can undo it).

## Price
- The nth card in the same turn adds n x 20% to your chance of losing a random relic.
- One roll when you're revived. Above 100%: one relic for sure, plus a roll for a second. Resets every fight.
- Starter and Ancient relics are never destroyed. Used-up relics can be.
- A hit with nothing destroyable costs 5 max HP instead.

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
| Recall | Ally takes back a card from their discard pile (ghost picks) | from act 2 |
| Lend Spirit | Ally gains Energy | - / - / 1 |
| Echo | Ally's next card is played twice | act 3 |
| Heirloom | Ally gets a copy of any card in your current combat deck, pays its cost, it Exhausts | all acts |
| Ancestral Wisdom | Upgrade the cards in an ally's hand for the fight | from act 2 |
