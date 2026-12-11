# 🌙 Little Witch in the Big Forest

<div align="center">

**A 2D pixel-art psychological horror adventure**

*Some memories are harder to escape than the forest itself.*

**Unity 6.3 LTS** · **Top-down** · **Story-driven** · **In Development**

</div>

---

## 🍄 About the Game

**Little Witch in the Big Forest (LWBF)** is a story-driven, top-down pixel-art horror adventure about grief, guilt, memory, and learning to let go.

You play as **Phoebe**, a young witch who lives alone near an ancient forest and makes potions for a living. One day, a mysterious letter asks her to brew a potion that can bring back something lost.

To collect the required ingredients, Phoebe must return to a forest connected to the disappearance of her closest friend, **Ivy**.

As Phoebe travels deeper into the forest, familiar places become darker and more dangerous. The forest is covered in mysterious fog, strange ingredients hide among the trees, and a ghostly presence begins to follow her.

Armed with a magical lantern, Phoebe must gather ingredients, protect herself from hostile spirits, and gradually uncover the truth about her past.

> **Can she find what was lost — or will the forest claim her too?**

## 🎮 Game Overview

| | |
|---|---|
| **Genre** | Psychological Horror / Adventure / Exploration |
| **Visual Style** | 2D Pixel Art |
| **Perspective** | Top-down |
| **Engine** | Unity 6.3 LTS |
| **Platform** | PC |
| **Gameplay Focus** | Exploration, Story, Puzzle Elements, Survival |
| **Development Status** | Playable Prototype / In Development |
| **Team** | Two Student Developers |

## ✨ Gameplay Features

### 🌲 Forest Exploration

Explore interconnected forest areas that gradually become darker and more mysterious.

- Navigate a top-down pixel-art environment.
- Explore different forest zones.
- Discover story-related locations and objects.
- Experience changing lighting, fog, and environmental atmosphere.
- Travel between Phoebe's house and the forest.

### 🍄 Potion Ingredients

Phoebe must collect magical ingredients to complete a mysterious potion.

Current collectible mechanics include:

- **Lunar Leaf** — a magical ingredient found near an ancient lunar tree.
- **Ghost Mushrooms** — three mysterious mushrooms hidden in the dark forest.

Players interact with ingredients using the **E** key.

Ghost Mushrooms are tracked individually, with collection progress displayed in the quest journal.

The remaining potion ingredients are part of the continuing adventure.

### 🔦 Magical Lantern

Phoebe carries a magical lantern that helps her navigate dangerous forest areas.

- Equip or put away the lantern.
- Illuminate dark surroundings.
- Aim a focused beam using the mouse.
- Defend against hostile spirits.
- Manage the lantern's limited magical energy.

Using the focused light consumes energy, making it important to balance exploration and defense.

### 👻 Ivy — The Forest Spirit

A ghostly figure connected to Phoebe's past haunts the forest.

In the darker forest area, Ivy becomes an active threat:

- She appears at intervals in different forest locations.
- She moves toward Phoebe.
- If Ivy reaches the player, she can drain a portion of the lantern's energy.
- Phoebe can repel Ivy by holding the focused lantern beam on her.
- After disappearing, Ivy may return.

This creates tension while players search for ingredients and navigate the forest.

### 📖 Story and Dialogue

Discover Phoebe's story through character dialogue, environmental interactions, and important events.

- Read a mysterious letter.
- Interact with Phoebe's recipe book.
- Meet Ivy through story sequences.
- Discover clues about Phoebe's forgotten past.
- Follow quest objectives as the story progresses.

### 🎵 Sound and Atmosphere

The game uses music, sound effects, lighting, and environmental visuals to create a mysterious atmosphere.

- Background music for different scenes.
- Dark ambient music in the deeper forest.
- Sound effects for doors and interactions.
- Ghost appearance sounds.
- Atmospheric fog and magical lighting.
- Audio settings for music and sound effects.

## 🧙 Main Characters

### Phoebe

A reserved young witch who lives near the forest and brews potions.

Phoebe carries guilt over the disappearance of her closest friend. Although she tries to live a quiet life, a mysterious request forces her to return to the place she has avoided.

Her magical lantern becomes an important tool for both exploration and survival.

### Ivy

Phoebe's lively and mischievous childhood friend.

Ivy's disappearance changed Phoebe's life. As the player explores the forest, a ghostly figure resembling Ivy begins to appear.

Her presence is closely connected to the game's central mystery.

## 🗺️ Game Areas

| Area | Description |
|---|---|
| **Phoebe's House** | The starting location, where Phoebe encounters the mysterious letter and recipe book. |
| **Outside Area** | The environment surrounding Phoebe's home and the entrance to the forest. |
| **Level 1 — Lunar Forest** | A magical forest area featuring the lunar tree, Lunar Leaf, and important story events. |
| **Level 2 — Dark Forest** | A darker area with thick fog, Ghost Mushrooms, limited lantern energy, and encounters with Ivy. |

Additional areas and story content are planned as development continues.

## 🕹️ Controls

| Action | Input |
|---|---|
| Move | `W` `A` `S` `D` |
| Interact / Collect | `E` |
| Equip / Put Away Lantern | `F` |
| Aim Lantern | Hold `Left Mouse Button` |
| Aim Direction | Mouse Cursor |
| Pause / Resume | `Esc` |

Controls may be adjusted during development.

## 🛠️ Development Progress

The project has progressed beyond its initial movement and environment prototype. Multiple game scenes, narrative interactions, and core gameplay systems have been developed.

### Current Prototype Features

- [x] Top-down character movement
- [x] Phoebe's directional sprites and animations
- [x] Main menu and settings interface
- [x] Scene transitions
- [x] Dialogue system with character expressions
- [x] Interactive objects and collection mechanics
- [x] Lunar Leaf ingredient
- [x] Three collectible Ghost Mushrooms
- [x] Quest progress tracking
- [x] Equippable magical lantern
- [x] Directional lantern aiming
- [x] Lantern energy system and HUD
- [x] Dark forest lighting and fog
- [x] Ivy enemy interaction mechanics
- [x] Background music and sound effects

### In Development / Planned

- [ ] Final balancing and polish for Ivy's encounters
- [ ] Checkpoint saving and loading
- [ ] Saving indicator with a magical crystal
- [ ] Inventory for collected items and the letter
- [ ] Remaining potion ingredients
- [ ] Additional forest areas and story events
- [ ] Memory-related story content
- [ ] Multiple endings
- [ ] Final visual, audio, and gameplay polish

Some gameplay systems are still being tested and integrated.

## 🚀 Running the Project

1. Install **Unity Hub** and **Unity 6.3 LTS**.
2. Clone or download this repository.
3. Open Unity Hub.
4. Choose **Add project from disk**.
5. Select the downloaded project folder.
6. Open the project using the appropriate Unity editor version.
7. Navigate to `Assets/Scenes/`.
8. Open the `Menu` scene.
9. Press **Play** to start the game.

For testing individual gameplay mechanics, the forest scenes can also be opened directly in Unity.

> **Note:** This repository contains a student game project in active development. Certain features may be incomplete or behave differently when gameplay scenes are launched directly rather than through the normal story progression.

## 📁 Project Structure

```text
Assets/
├── Art/          # Characters, environments, UI and item sprites
├── Audio/        # Background music, SFX and audio mixer
├── Fonts/        # Fonts used by the interface
├── Prefabs/      # Reusable objects and UI elements
├── Scenes/       # Menu, house and forest scenes
└── Scripts/      # Player, dialogue, quests, enemies and UI
```

## 👩‍💻 Creators

Developed by a **two-person student team**.

| Creator | Credit |
|---|---|
| **Kanatkyzy Sabina** | Co-creator · Game Design, Art & Development |
| **Kim Alina** | Co-creator · Game Design, Art & Development |

Both developers contribute to designing, building, and improving the game.

## 📌 Project Note

*Little Witch in the Big Forest* is an academic game development project created with Unity.

The game is actively being developed. Mechanics, environments, artwork, story elements, and planned features may change throughout development.

---

<div align="center">

*“Sometimes the bravest thing is learning to let go.”*

🌙 **Little Witch in the Big Forest**

</div>