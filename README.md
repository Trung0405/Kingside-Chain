👑 KINGSIDE CHAIN

A Tactical Turn-Based Roguelike Deckbuilder inspired by Chess
Built with Unity 6 (C#) | Solo Game Developer & Game Designer

🎮 Overview

Kingside Chain blends the spatial strategy of Chess with the dynamic progression of a Roguelike Deckbuilder. Controlling a lone King with limited basic movement (1 step/turn), players must draft, upgrade, and chain cards representing the four classic chess pieces (Pawn, Knight, Bishop, Rook) to survive expanding battlefields and defeat the Enemy King.

✨ Key Features

• Chess-Inspired Card Archetypes & Modular Skills:
	• Pawn (Melee & Bleed): Fast, low-cost strikes (Slash, Thrust, Sweep, Guard) specializing in stacking Bleed (true damage) and Vulnerable (+50% incoming damage).
	• Knight (Mobility & Control): L-shaped leaps (Jump, Slam) to reposition out of danger while inflicting Stun and Slow.
	• Bishop (Diagonal & AoE Magic): Long-range diagonal rays and 8-tile explosions (Ray, Nova) inflicting spreading Burn and Fear.
	• Rook (Heavy Artillery & Knockback): Full-column piercing shots (Fire, Pierce) that knock enemies into walls and inflict Paralyze (disabling special enemy skills).
• Reactive & Telegraphed Enemy AI:
	• Enemies preview their intended movement and attack zones (Yellow landing tiles & Red danger zones) in real time, dynamically adjusting their targets as the player moves.
	• Enemy Budget Director: Automatically scales wave composition (5 + 2 pts every 4 Rounds) and unlocks elite enemy units (Bishop, Knight, Rook) as the campaign progresses.
• Evolving Battlefield & Meta Economy:
	• Dynamic 2.5D grid expansion (8x8 → 12x8 at Round 20 → 12x12 at Round 40 → 16x12 at Round 100).
	• Persistent King HP across rounds, performance-based Gold rewards (Clean Sweep & Speed Clear bonuses), weighted Gacha card drafts, and a periodic Merchant Shop every 5 Rounds.

🏗️ Technical Architecture (Unity / C#)

• Data-Driven Card System (ScriptableObjects): Decoupled CardSuit (targeting range), SkillPattern (AoE/piercing/shield geometry), and CardStatusEffect (8 independent buffs/debuffs) for rapid content scaling without modifying core combat scripts.
• Dynamic 2.5D Grid & Raycast Input (GridManager.cs / TileData.cs): Procedural grid generation with real-time 3D raycast hover feedback, multi-layered telegraph highlights, and depth-sorted 2.5D sprite rendering.
• State & UI Management (DeckManager.cs / MerchantShopManager.cs): Full draw/hand/discard deck cycle, interactive Deck/Discard pile viewers, progressive reroll economy, and camera impact feedback (CameraShake.cs).

🕹️ Controls

• Move King: Click on the Player King, then click an adjacent highlighted green tile (1 Movement/turn).
• Play Card: Drag and drop a card from your hand onto a valid highlighted target tile (costs Mana).
• Inspect Decks: Click the Draw Pile or Discard Pile icons to view, upgrade, or remove cards.
• End Turn: Click the End Turn button to execute enemy actions and advance to the next turn.

🚀 Getting Started

1. Clone this repository:bash
git clone https://github.com/Trung0405/Kingside-Chain.git
Please used the links with care.
2. Open the project in Unity 6 (or Unity 2022.3+ LTS).
3. Open the main gameplay scene in Assets/Scenes/ and press Play.

👤 Author

Hoàng Quốc Trung — Unity Game Developer & Game Designer
• GitHub: @Trung0405
• LinkedIn: linkedin.com/in/hoangquoctrung0405
• Email: quoctrung04052003@gmail.com
