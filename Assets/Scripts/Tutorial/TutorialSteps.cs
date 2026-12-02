namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// The tutorial, from the first drag to the first boss. Hints appear in order
    /// (each needs the one before) except new-enemy, picker and boss hints, which
    /// appear the moment they become relevant.
    /// </summary>
    public static class TutorialSteps
    {
        private const int Basics = 1;
        private const int Context = 2;
        private const int Picker = 3;

        public static TutorialStep[] All()
        {
            return new[]
            {
                // Basics, in order.
                new TutorialStep("tut_aim", "Touch anywhere and drag back to aim.", Basics,
                    (c, isDone) => true,
                    c => c.aimSeconds > 0.15f),

                new TutorialStep("tut_dash", "Let go to dash. You can't be hurt while dashing.", Basics,
                    (c, isDone) => isDone("tut_aim"),
                    c => c.dashes >= 1),

                new TutorialStep("tut_kill", "Dash through enemies to destroy them.", Basics,
                    (c, isDone) => isDone("tut_dash"),
                    c => c.kills >= 1),

                new TutorialStep("tut_energy", "Each dash uses a charge (the dots above you). Kills refund energy, so chain them!", Basics,
                    (c, isDone) => isDone("tut_kill"),
                    c => c.kills >= 5) { minShowSeconds = 3f },

                new TutorialStep("tut_focus", "Time slows while you aim. The yellow ring shows how much slow motion is left.", Basics,
                    (c, isDone) => isDone("tut_energy"),
                    c => c.aimSeconds >= 1.5f) { minShowSeconds = 3f },

                new TutorialStep("tut_bounce", "Dashes bounce off walls. Aim at a wall to ricochet.", Basics,
                    (c, isDone) => isDone("tut_focus"),
                    c => c.wallBounces >= 1),

                new TutorialStep("tut_stop", "Careful: you can be hit while stopped. Landing knocks nearby enemies back.", Basics,
                    (c, isDone) => isDone("tut_bounce"),
                    null) { autoCompleteSeconds = 5f },

                new TutorialStep("tut_combo", "Kill quickly to build your combo multiplier.", Basics,
                    (c, isDone) => isDone("tut_stop"),
                    c => c.bestCombo >= 5) { minShowSeconds = 2.5f },

                // New enemies: shown when they first appear.
                new TutorialStep("tut_dart", "Darts flash an orange line, then charge. Dodge, then hit them while they recover.", Context,
                    (c, isDone) => c.dartSeen,
                    c => c.dartKills >= 1) { minShowSeconds = 3f },

                new TutorialStep("tut_splitter", "Splitters take two hits and burst into small Drifters.", Context,
                    (c, isDone) => c.splitterSeen,
                    c => c.splitterKills >= 1) { minShowSeconds = 3f },

                // Upgrade picker.
                new TutorialStep("tut_upgrade", "Pick an upgrade. Taking the same one again levels it up.", Picker,
                    (c, isDone) => c.pickerOpen,
                    c => c.upgradesTaken >= 1) { duringPicker = true, minShowSeconds = 0.5f },

                // Boss.
                new TutorialStep("tut_boss", "Boss! Dash through a gap in the shield ring and into the core. You'll ricochet off it.", Context,
                    (c, isDone) => c.prismActive,
                    c => c.bossDashHits >= 1) { minShowSeconds = 2.5f },

                new TutorialStep("tut_shield", "The ring bounces dashes coming in, but you can always dash out. Bank shots off it!", Context,
                    (c, isDone) => c.prismActive && isDone("tut_boss"),
                    c => c.shieldDeflects >= 1) { minShowSeconds = 2.5f, autoCompleteSeconds = 8f },

                new TutorialStep("tut_beams", "Orange lines warn of beams. Beams and orbs only hurt you while stopped, so keep dashing.", Context,
                    (c, isDone) => c.prismActive && c.beamsWarning,
                    null) { autoCompleteSeconds = 5f },

                new TutorialStep("tut_phase", "Each phase adds gaps, beams and orbs. The ticks on the health bar mark the next phase.", Context,
                    (c, isDone) => c.prismActive && c.bossPhase >= 2,
                    null) { autoCompleteSeconds = 4.5f },

                // Added in 0.6. New steps always go at the end.
                new TutorialStep("tut_sparks", "Enemies drop yellow Sparks. Dash through them to collect them for the shop.", Context,
                    (c, isDone) => isDone("tut_kill") && c.sparksVisible,
                    c => c.sparksCollected >= 5) { minShowSeconds = 2.5f },

                new TutorialStep("tut_shop", "Spend Sparks on upgrades or a shield repair, then continue to the next sector.", Picker,
                    (c, isDone) => c.shopOpen,
                    c => c.shopPurchases >= 1) { duringPicker = true, minShowSeconds = 1f, autoCompleteSeconds = 8f },

                new TutorialStep("tut_turret", "Turrets flash orange, then fire. Keep moving, or dash in and take them out.", Context,
                    (c, isDone) => c.turretSeen,
                    c => c.turretKills >= 1) { minShowSeconds = 3f },

                new TutorialStep("tut_mine", "Spike Mines explode when hit, wrecking nearby enemies. Don't stop next to one!", Context,
                    (c, isDone) => c.mineSeen,
                    c => c.mineKills >= 1) { minShowSeconds = 3f },

                new TutorialStep("tut_serpent", "The Serpent's head is armored. Break off its body segments first!", Context,
                    (c, isDone) => c.serpentActive,
                    c => c.bossPhase >= 2) { minShowSeconds = 3f, autoCompleteSeconds = 8f },

                new TutorialStep("tut_serpent_head", "Head exposed! Slip through a gap in its spinning shield and ricochet off it 3 times.", Context,
                    (c, isDone) => c.serpentActive && c.bossPhase >= 3,
                    c => c.serpentHeadHits >= 1) { minShowSeconds = 2f },

                // Sector 3.
                new TutorialStep("tut_phantom", "Phantoms can only be hit, and only hurt you, while solid. Time your dash!", Context,
                    (c, isDone) => c.phantomSeen,
                    c => c.phantomKills >= 1) { minShowSeconds = 3f },

                new TutorialStep("tut_mender", "Menders heal damaged enemies nearby. Take them out first.", Context,
                    (c, isDone) => c.menderSeen,
                    c => c.menderKills >= 1) { minShowSeconds = 3f },

                new TutorialStep("tut_hive", "Hives keep releasing Drifters until you break them (3 hits).", Context,
                    (c, isDone) => c.hiveSeen,
                    c => c.hiveKills >= 1) { minShowSeconds = 3f },

                new TutorialStep("tut_core", "The Core is armored while its nodes orbit it. Destroy every node!", Context,
                    (c, isDone) => c.coreActive,
                    c => c.coreExposed) { minShowSeconds = 3f },

                new TutorialStep("tut_core_exposed", "Exposed! Ricochet off the Core before the nodes come back.", Context,
                    (c, isDone) => c.coreActive && c.coreExposed,
                    c => c.coreHits >= 1) { minShowSeconds = 2f },

                new TutorialStep("tut_core_rings", "Shockwave rings hurt you if you're stopped when they pass. Dash through them.", Context,
                    (c, isDone) => c.coreActive && c.coreRingsSeen,
                    null) { autoCompleteSeconds = 5f },

                new TutorialStep("tut_evolution", "Evolution! Two of your upgrades combine into something much stronger.", Picker,
                    (c, isDone) => c.evolutionOffered,
                    c => c.evolutionsTaken >= 1) { duringPicker = true, minShowSeconds = 1f, autoCompleteSeconds = 8f },
            };
        }
    }

}
