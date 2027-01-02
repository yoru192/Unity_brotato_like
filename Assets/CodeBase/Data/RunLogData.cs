using System;
using System.Collections.Generic;

namespace CodeBase.Data
{
    /// <summary>
    /// The log of one run, written as a JSON file on the player's computer (see RunLogService). The names of the fields
    /// are a contract with the files already recorded: only add new ones, never rename.
    /// </summary>
    [Serializable]
    public class RunLogData
    {
        /// <summary>+1 when the meaning of a field changes.</summary>
        public int schema = 1;

        /// <summary>"p-7f3a": random, only shows that several runs were played on the same computer.</summary>
        public string playerId;

        /// <summary>1 = this player's first logged run.</summary>
        public int playerRun;
        public string startedUtc;

        /// <summary>"build" or "editor".</summary>
        public string source;
        public string gameVersion;

        /// <summary>Set by hand: BalanceVersion.Label.</summary>
        public string balanceLabel;

        /// <summary>Computed from <see cref="balance"/>.</summary>
        public string balanceHash;

        /// <summary>"Melee" or "Archer".</summary>
        public string hero;

        /// <summary>Bought levels of the meta tree: "Toughness 2".</summary>
        public List<string> metaUpgrades = new();

        /// <summary>RelicId of every relic in the order they were taken, the starter one first.</summary>
        public List<string> relics = new();

        /// <summary>One of <see cref="RunOutcome"/>.</summary>
        public string outcome = RunOutcome.Unfinished;

        /// <summary>RunStats.kills at the end, the number on the result screen. Larvae of the boss are not in it.</summary>
        public int runKills;

        /// <summary>Share of fight frames longer than 1/30 s: a lagging run is not comparable.</summary>
        public float slowFrameShare;

        public List<FightLog> fights = new();
        public List<ChoiceLog> choices = new();
        public DeathLog death = new();

        /// <summary>Every balance number of the game: "Enemy/Ranger.damage=2" (see BalanceFingerprint).</summary>
        public List<string> balance = new();
    }

    [Serializable]
    public class FightLog
    {
        /// <summary>Map row, 0 = the first one. -1 when the arena was launched without the map.</summary>
        public int row;

        /// <summary>"Combat", "Elite", "Boss".</summary>
        public string node;

        /// <summary>Name of the wave asset: "Wave_Combat_Easy".</summary>
        public string waves;

        /// <summary>"won", "died" or "left" (<see cref="RunOutcome"/>).</summary>
        public string result = RunOutcome.Unfinished;
        public int wavesCleared;
        public int kills;

        /// <summary>Active fight time: pauses, cards and the loot time after the last wave do not count.</summary>
        public float seconds;

        /// <summary>Of them before the first wave.</summary>
        public float secondsBeforeWaves;

        /// <summary>Fight seconds before the first level-up cards; -1 = there were none.</summary>
        public float firstCardAt = -1f;

        public float hpStart;
        public float hpEnd;

        /// <summary>0 in a won fight means that Second Chance saved the hero.</summary>
        public float hpMin;
        public float hpMax;

        /// <summary>HP that the regeneration really restored. 0 in files recorded before it.</summary>
        public float hpRegenerated;
        public int levelStart;
        public int levelEnd;
        public int goldStart;
        public int goldEnd;
        public int xpDropped;
        public int xpCollected;

        public float standSeconds;
        public float walkSeconds;
        public float sprintSeconds;
        public float dashSeconds;
        public int dashes;
        public float hpLostStanding;
        public float hpLostMoving;

        // Bow.
        public int shots;
        public int shotsStanding;
        public int shotsFullDraw;
        public int arrows;
        public int arrowsMissed;

        // Sword.
        public int swings;
        public int swingHits;

        /// <summary>Average number of enemies within 5 units.</summary>
        public float nearAverage;

        /// <summary>Times the hero got surrounded (see SurroundTracker) and how each of them ended.</summary>
        public int surrounded;
        public float surroundedSeconds;
        public int exitsGap;
        public int exitsThrough;
        public int exitsCleared;
        public int exitsDied;

        public List<EnemyLog> enemies = new();

        /// <summary>The waves in order. Empty in files recorded before 29 December 2026.</summary>
        public List<WaveLog> waveLog = new();

        /// <summary>The last wave that has started; null before the first one.</summary>
        public WaveLog CurrentWave => waveLog.Count > 0 ? waveLog[waveLog.Count - 1] : null;

        /// <summary>The entry of this enemy type, added when it is missing.</summary>
        public EnemyLog ForEnemy(string type)
        {
            // A plain loop: a search with a lambda would allocate on every hit.
            for (int i = 0; i < enemies.Count; i++)
            {
                if (enemies[i].type == type)
                    return enemies[i];
            }

            var enemy = new EnemyLog { type = type };
            enemies.Add(enemy);
            return enemy;
        }
    }

    [Serializable]
    public class EnemyLog
    {
        /// <summary>EnemyTypeId: "Ranger".</summary>
        public string type;

        /// <summary>Hits on the hero and the HP they took.</summary>
        public int hits;
        public float hpLost;

        /// <summary>How many of them died.</summary>
        public int kills;
    }

    [Serializable]
    public class WaveLog
    {
        /// <summary>1 = the first one.</summary>
        public int wave;

        /// <summary>Kills needed; 0 in a boss fight.</summary>
        public int goal;
        public int kills;

        /// <summary>Times an enemy lost HP to the hero, one for every enemy hit. Burning does not count.</summary>
        public int hits;

        /// <summary>Active fight time, the rest before the wave included.</summary>
        public float seconds;
        public float hpStart;
        public float hpEnd;

        /// <summary>
        /// The longest stretch without a hit, in seconds while there were enemies and no rest. The boss does not count as
        /// an enemy here.
        /// </summary>
        public float longestNoHit;

        /// <summary>In that stretch: average distance to the nearest enemy, and enemies alive when it ended.</summary>
        public float noHitNearest;
        public int noHitAlive;
    }

    [Serializable]
    public class ChoiceLog
    {
        /// <summary>One of <see cref="ChoiceKind"/>.</summary>
        public string kind;
        public int row;

        /// <summary>Seconds to decide. For cards: since the last one started to turn over.</summary>
        public float seconds;

        /// <summary>HP share and gold when the choice was shown.</summary>
        public float hpShare;
        public int gold;

        /// <summary>This set of cards was replaced by another one.</summary>
        public bool rerolled;

        /// <summary>Gold spent here, rerolls included.</summary>
        public int paid;

        /// <summary>Campfire: the perk that came out of "Upgrade" and its rarity.</summary>
        public string reward = "";
        public string rewardRarity = "";
        public List<OptionLog> options = new();
    }

    [Serializable]
    public class OptionLog
    {
        /// <summary>Node type, card asset, deal id...</summary>
        public string id;

        /// <summary>Perk cards: "common", "rare" or "epic"; empty for everything else.</summary>
        public string rarity = "";
        public int price;

        /// <summary>Could be taken when it was shown: enough gold and useful.</summary>
        public bool available;

        /// <summary>An offer to risk (see RunRisk).</summary>
        public bool risky;
        public bool taken;
    }

    [Serializable]
    public class DeathLog
    {
        /// <summary>EnemyTypeId of the last attacker; empty = the hero did not die.</summary>
        public string killer = "";
        public int row;
        public int wave;

        /// <summary>The last 10 seconds of the fight.</summary>
        public float hpShare10sBefore;
        public float standShareLast10s;
        public float staminaShare;
        public bool dashReady;
        public bool surrounded;

        /// <summary>Who took HP in the last 10 seconds; the last entry is the one who hit last.</summary>
        public List<EnemyLog> lastHits = new();
    }

    /// <summary>How a run or a fight ended.</summary>
    public static class RunOutcome
    {
        /// <summary>Still going, or the game was killed.</summary>
        public const string Unfinished = "unfinished";
        public const string Won = "won";
        public const string Died = "died";
        public const string GaveUp = "gave_up";
        public const string Restarted = "restarted";
        public const string Quit = "quit";
        public const string Left = "left";
    }

    public static class ChoiceKind
    {
        public const string Map = "map";
        public const string Card = "card";

        /// <summary>The stat after the card, on the same screen.</summary>
        public const string Stat = "stat";
        public const string Shop = "shop";
        public const string Campfire = "campfire";
        public const string Chest = "chest";
        public const string Event = "event";
        public const string Relic = "relic";
    }
}
