# PC War Card Game — Entity Relationship Diagram

This is a **conceptual gameplay ERD** for the current Unity prototype. It shows how card definitions, spawned card instances, slots, sides, and effects relate. The game is not backed by a relational database: side/zone/slot groupings below are represented by scene objects and `Transform` references, while match and card state is held in Unity components at runtime.

```mermaid
erDiagram
    BATTLE_TURN_MANAGER ||--|{ PLAYER_SIDE : manages_two_sides
    PLAYER_SIDE ||--|| MOTHERBOARD : has_health_pool
    PLAYER_SIDE ||--|| CARD_SPAWNER : draws_with
    PLAYER_SIDE ||--|| BATTLE_ROW : fields
    CARD_SPAWNER }o--o{ CARD_DATA : draws_from_pool
    CARD_SPAWNER ||--o{ HAND_SLOT : fills
    BATTLE_ROW ||--|{ BATTLE_SLOT : contains
    HAND_SLOT o|--o| CARD_INSTANCE : holds
    BATTLE_SLOT o|--o| CARD_INSTANCE : holds
    CARD_DATA ||--o{ CARD_INSTANCE : defines
    CARD_INSTANCE ||--|| CARD_DISPLAY : has_runtime_stats
    CARD_INSTANCE ||--|| DRAGGABLE_CARD : has_input
    OPPONENT_AI ||--|| PLAYER_SIDE : controls_opponent
    SUPPORT_USE ||--|| CARD_INSTANCE : source_support_card
    SUPPORT_USE ||--|| CARD_INSTANCE : target_component
    SUPPORT_USE }o--|| BATTLE_TURN_MANAGER : resolved_by

    BATTLE_TURN_MANAGER {
        int player_motherboard_health
        int opponent_motherboard_health
        boolean is_player_turn
        boolean is_game_over
        int rerolls_remaining
    }

    PLAYER_SIDE {
        side_type player_or_opponent
    }

    MOTHERBOARD {
        int current_health
        int maximum_health
    }

    CARD_SPAWNER {
        CardData available_cards
        CardData remaining_cards
        Transform card_slots
    }

    BATTLE_ROW {
        string row_name
        Transform lanes
    }

    HAND_SLOT {
        boolean is_occupied
    }

    BATTLE_SLOT {
        int lane_index
        boolean is_occupied
    }

    CARD_DATA {
        string card_name
        enum card_type
        int attack
        int defense
        int health
        int speed
        int pierce
        enum component_passive
        enum support_effect
        int support_amount
        string description
    }

    CARD_INSTANCE {
        string runtime_object_id
        string card_data_reference
    }

    CARD_DISPLAY {
        int current_attack
        int current_defense
        int current_health
        int current_max_health
        int current_speed
        int current_shield
        int current_pierce
        int stun_rounds
        int immunity_rounds
        int ssd_attack_stacks
    }

    DRAGGABLE_CARD {
        Transform current_slot
    }

    OPPONENT_AI {
        enum difficulty
        float decision_delay
    }

    SUPPORT_USE {
        enum support_effect
        int amount
        string support_card_name
    }
```

## How to read it

- `CARD_DATA` is the reusable ScriptableObject asset. It defines a component or support card; a component uses `component_passive`, while a support uses `support_effect` and `support_amount`.
- `CARD_INSTANCE` is one spawned card GameObject. Its `CardDisplay` holds changing battle stats and status counters; its `DraggableCard` handles movement and clicks.
- A hand slot or battle slot can contain zero or one card. Battle slots are grouped into a side's battle row and matched by lane index for combat.
- `SUPPORT_USE` represents the action of applying a support card to a component. This is a conceptual relationship: the prototype resolves it immediately in `BattleTurnManager` and does not save a separate support-use record.
- Passives and support effects are enum values on `CardData`, not separate database tables. `BattleTurnManager` resolves turns, combat, motherboard damage, support use, and active deployment bonuses; `OpponentAI` chooses actions for the opponent.

## Where the diagram maps in Unity

| Diagram item | Current Unity implementation |
| --- | --- |
| Card definition | `CardData` ScriptableObject (`Assets/Scripts/CardData.cs`, `Assets/Data/*.asset`) |
| Runtime card and current stats | Spawned card GameObject with `CardDisplay` and `DraggableCard` |
| Hand and battle slots | Scene `Transform` hierarchies with `CardSlot` components |
| Deck pool and draw | `PlayerCardSpawner` (`availableCards`, `remainingCards`, `cardSlots`) |
| Player/opponent health and turn state | `BattleTurnManager` fields; shown through `CardGameUI` |
| Opponent actions | `OpponentAI` (`opponentHand`, `opponentSlots`, difficulty settings) |
| Support resolution | `BattleTurnManager.UseSupportCard` and `CardDisplay.ApplySupport` |

The diagram groups each side's motherboard health under `MOTHERBOARD` to make the game rules clear. In the current code, those two health pools are fields on `BattleTurnManager`; `MoboHealth` is currently an empty placeholder component.
