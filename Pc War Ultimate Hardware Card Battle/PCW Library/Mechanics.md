Motherboard = Players Current Health Points / Avatar, 1000 Maximum HP. reach zero = lose game

Components Card = Summon Card / Deployed Card (CPU, GPU, RAM, PSU, etc)

Support Card = Boost Stats / Buff / Debuff / Heal / Shield



Steps Of Game:



1\. Motherboard Selection - Provide Random 3 Motherboard Cards for player to choose as their main starting point - (ignore aim for simple mechanics)



2\. Starting Cards (Give 5 random cards for both players automatically - combined components, support card)



3\. Deployment of Components/Support Cards - Player is to select their components on three empty slot on board to partake the battle and usage of support cards before the player ends its turn to trigger the attack on opponents Motherboad.



4\. +2 Cards every round - to replenish both players cards they are automatically given 2 cards every next round from there decks.



5\. Loop Mechanics - Player will keep attacking opponent until motherboard is destroyed or reached zero.



To notice:

2 Canvases:

\- Motherboard Selection, Player Hand Cards, Buttons, any UI related are set to screen size - overlay

\- Starting Cards, Deployed Cards / 3 Empty Slots On the table are set to world space



What I want:

* **Done** - Draggable Card - Drag and Drop cards between empty slots, Should only works on player slots!
* \- Tap Card Information - Tapping Card show a panel of information about the card
* \- Automatic Starting Cards Event- On start of game, the game will draw 5 random card sets for both the player and opponent (cards combined Components, Support) this cards will be placed automatically on their Hands area
* \- Motherboard Selection Event - This is the first starts before everything else, Show player 3 choices of Motherboard cards as their core avatar, this has unique stats buff for components buff but ignore this for now, it should function as avatar only a Health bar of both players 1000 max HP.
* \- Deployment of Cards - After both players obtained their respective cards, the player is to do an action of deploying their components and using support cards if available. either by dragging card from hand to deployslot or clicking it and click deployslot should work fine
* \- Layout Group Horizontal or Vertical has an issue for hovering the card by a cursor for visual feedback
* \- Deckpoints are pretty much straight forward, all cards starting point is this and it will go to their right target location playerhands via Starting Card Event
* \- Game is turn-based, after one player end turn the next player acts
* \- Each round gives player 2+ cards until max 5 slot on player hand

