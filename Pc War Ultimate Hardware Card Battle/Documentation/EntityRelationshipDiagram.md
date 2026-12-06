# PC War Card Game: Entity Relationship Diagram

This ERD describes the current Unity prototype. It is conceptual: the game has no relational database. Most relationships are represented by Unity `GameObject`s, `Transform` slot hierarchies, `ScriptableObject` card definitions, and runtime components.

## Entity relationship diagram

```mermaid
erDiagram
    BATTLE_TURN_MANAGER ||--|{ PLAYER_SIDE : manages
    PLAYER_SIDE ||--|| MOTHERBOARD : owns
    PLAYER_SIDE ||--|| CARD_SPAWNER : draws_with
    PLAYER_SIDE ||--|| BATTLE_ROW : fields
    CARD_SPAWNER }o--o{ CARD_DATA : draws_from_pool
    CARD_SPAWNER ||--o{ HAND_SLOT : fills
    BATTLE_ROW ||--|{ BATTLE_SLOT : contains
    HAND_SLOT o|--o| CARD_INSTANCE : holds
    BATTLE_SLOT o|--o| CARD_INSTANCE : holds
    CARD_DATA ||--o{ CARD_INSTANCE : defines
    CARD_INSTANCE ||--|| CARD_DISPLAY : tracks_runtime_state
    CARD_INSTANCE ||--|| DRAGGABLE_CARD : receives_input
    BATTLE_TURN_MANAGER ||--o{ SUPPORT_ACTION : resolves
    CARD_INSTANCE ||--o{ SUPPORT_ACTION : is_support_source
    CARD_INSTANCE ||--o{ SUPPORT_ACTION : is_target_component
    OPPONENT_AI ||--|| PLAYER_SIDE : controls_opponent
    CARD_INSTANCE ||--o{ DEPLOYMENT_AURA : provides_when_deployed
    DEPLOYMENT_AURA }o--o{ CARD_INSTANCE : changes_card_stats

    BATTLE_TURN_MANAGER {
        int player_motherboard_health
        int opponent_motherboard_health
        int component_plays_per_turn
        int support_plays_per_turn
        int cards_drawn_per_turn
        int rerolls_remaining
        int max_rerolls
        int motherboard_loss_penalty
        boolean is_player_turn
        boolean is_game_over
    }

    PLAYER_SIDE {
        string side
    }

    MOTHERBOARD {
        int current_health
        int starting_health
    }

    CARD_SPAWNER {
        CardData available_cards
        CardData remaining_cards
        Transform card_slots
    }

    BATTLE_ROW {
        Transform lanes
    }

    HAND_SLOT {
        boolean occupied
    }

    BATTLE_SLOT {
        int lane_index
        boolean occupied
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
        string card_data_reference
        int current_attack
        int current_defense
        int current_health
        int current_max_health
        int current_speed
        int current_pierce
        int current_shield
        int stun_rounds
        int immunity_rounds
        int ssd_attack_stacks
        string support_cards_used
        int passive_stat_gains
    }

    CARD_DISPLAY {
        int combat_stats_and_status
        int support_and_passive_gain_summary
    }

    DRAGGABLE_CARD {
        Transform current_slot
        Transform previous_slot
    }

    OPPONENT_AI {
        enum difficulty_easy_normal_hard_insane
        float decision_delay
        float easy_support_chance
        float easy_randomness
        float kill_bonus
        float death_penalty
        float block_weight
        float direct_attack_weight
    }

    SUPPORT_ACTION {
        enum support_effect
        int amount
        string support_card_name
    }

    DEPLOYMENT_AURA {
        enum passive_source
        int attack_bonus
        int defense_bonus
        int max_health_bonus
        int speed_bonus
        int pierce_bonus
        int shield_bonus
    }
```

### Reading the ERD

- `CARD_DATA` is the reusable card asset. Each dealt card is a `CARD_INSTANCE` that points back to its definition.
- `CARD_DISPLAY` stores changing combat values and status durations. It also tracks summaries of support-card use and passive stat gains for the info panel. These are runtime values, not saved match history.
- `DRAGGABLE_CARD` handles clicking and moving a card between its hand and battle slot. Each hand or battle slot holds at most one card.
- A `SUPPORT_ACTION` is a conceptual event: the turn manager applies a support card to a component immediately, then removes the used support card. The game does not keep a separate action record.
- A `DEPLOYMENT_AURA` is also conceptual. `BattleTurnManager` recalculates these bonuses when components enter or leave the row, so the effects can be removed when their source leaves. GPU and PSU team bonuses are limited to one source; RAM speed bonuses apply while a RAM is deployed. HDD and SSD also have deployment effects.
- Passive types and support effects are enum values on `CARD_DATA`, not separate saved tables. CPU Pierce reduces the target's defense by the attacker's Pierce stat. A deployed GPU grants friendly components 6 attack and gives itself 3 Pierce and 2 speed (only one GPU aura applies); a PSU grants 6 max health and 5 shield to friendly components (only one PSU aura applies); RAM grants 4 speed. HDD gains 5 max health and 12 shield, removes 5 shield from the opposing component in its lane, and gets one immunity trigger after being hit. Network Card stuns its attacker and heals the lowest-health friendly component by 2 when hit. SSD gains 5 attack and 10 speed while deployed, then gains 2 attack after each resolved attack, up to 10 stacks.
- `OPPONENT_AI` has four difficulty levels: Easy, Normal, Hard, and Insane. Higher modes compare more cards and support targets and use more combat information when scoring moves.

## Unity references

| Diagram item | Unity implementation |
| --- | --- |
| Card definition | `CardData` ScriptableObject (`Assets/Scripts/CardData.cs`, `Assets/Data/*.asset`) |
| Card state, support history, and status effects | `CardDisplay` (`Assets/Scripts/CardDisplay.cs`) |
| Hand/battle slots and drag behavior | Scene `Transform` hierarchy, `CardSlot`, and `DraggableCard` |
| Draw pool and rerolls | `PlayerCardSpawner` (`Assets/Scripts/PlayerCardSpawner.cs`) |
| Turn flow, support, passives, combat, health, and rewards | `BattleTurnManager` (`Assets/Scripts/BattleTurnManager.cs`) |
| Opponent choices and difficulty | `OpponentAI` (`Assets/Scripts/OpponentAI.cs`) |
| Info panel, tutorial, notices, and reroll display | `CardGameUI` (`Assets/Scripts/CardGameUI.cs`) |

Motherboard health currently lives in `BattleTurnManager`; `MoboHealth` is an empty placeholder component. `MainGame` sets 100 starting motherboard health, 10 component plays and 10 support plays per player turn, one card drawn per round, and three reroll charges maximum. These are editable scene settings rather than fixed ERD rules.
