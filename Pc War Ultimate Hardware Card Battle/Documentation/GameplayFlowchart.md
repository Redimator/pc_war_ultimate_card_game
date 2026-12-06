# PC War Card Game: Gameplay Flowchart

This editable top-to-bottom flowchart shows one round of the current game prototype.

```mermaid
flowchart TB
    A([Start match]) --> B[Set both motherboards to 100 HP<br/>Deal up to 5 cards to each side]
    B --> C[Player turn<br/>Play components or support; move cards; inspect; reroll]
    C --> D[End player turn]
    D --> E[Opponent draws 1 card<br/>AI deploys components and may use 1 support]
    E --> F[Resolve each lane<br/>Duel when both sides have a component; otherwise attack through an open lane]
    F --> G[Apply combat rules<br/>Speed, stun, Pierce, shields, immunity, and passives]
    G --> H[Each destroyed component costs its side 2 Mobo HP<br/>Destroying an opponent component may reward a reroll]
    H --> I[Tick status effects and refresh deployment passives]
    I --> J{Either motherboard at 0 HP?}
    J -->|Yes| K([Game over: win, loss, or draw])
    J -->|No| L[Player draws 1 card<br/>Start next player turn]
    L -.-> C
```

## Current MainGame settings

- Starting motherboard health: 100 per side.
- Player component and support play limits: 10 each per turn. Actual plays are limited by cards in hand and open lanes or valid targets.
- Cards drawn after each combat round: up to 1 per side, limited by open hand slots.
- Maximum player reroll charges: 3. Destroying an opponent component earns 1 charge if below the cap.
- Opponent AI difficulty: Easy. It may play at most 1 support card per turn.

These values are serialized in the scene and can be edited in Unity. The diagram is source text, so its nodes, labels, and connections can be changed directly in this file.
