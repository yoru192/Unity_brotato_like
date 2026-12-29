using System.Collections.Generic;
using System.Linq;
using CodeBase.Data;
using CodeBase.Infrastructure.Map;
using UnityEngine;

namespace CodeBase.Infrastructure.Services.RunLogging
{
    /// <summary>Does a run log agree with itself? Used by the tests and by the summary (Tools → Duskward).</summary>
    public static class RunLogChecks
    {
        public const int Schema = 1;

        /// <summary>What does not add up, in words; empty when everything does.</summary>
        public static List<string> Validate(RunLogData run)
        {
            var problems = new List<string>();
            if (run.schema != Schema)
                problems.Add($"схема {run.schema}, а гра знає {Schema}");

            for (int i = 0; i < run.fights.Count; i++)
                CheckFight(run.fights[i], $"бій {i + 1}", problems);
            for (int i = 0; i < run.choices.Count; i++)
                CheckChoice(run.choices, i, problems);

            CheckKills(run, problems);
            CheckCards(run, problems);
            CheckDeath(run, problems);
            return problems;
        }

        private static void CheckFight(FightLog fight, string name, List<string> problems)
        {
            float moves = fight.standSeconds + fight.walkSeconds + fight.sprintSeconds + fight.dashSeconds;
            if (Mathf.Abs(moves - fight.seconds) > Mathf.Max(0.05f, fight.seconds * 0.02f))
                problems.Add($"{name}: рух разом {moves:0.#} с, а бій {fight.seconds:0.#} с");

            float lost = fight.hpLostStanding + fight.hpLostMoving;
            float taken = fight.enemies.Sum(enemy => enemy.hpLost);
            // Every number in the file is rounded to two digits.
            if (Mathf.Abs(lost - taken) > 0.02f + 0.01f * fight.enemies.Count)
                problems.Add($"{name}: втрачено {lost:0.##} HP, а вороги забрали {taken:0.##}");

            int kills = fight.enemies.Sum(enemy => enemy.kills);
            if (kills != fight.kills)
                problems.Add($"{name}: убито {fight.kills}, а за типами {kills}");

            CheckWaves(fight, name, problems);

            if (fight.xpCollected > fight.xpDropped)
                problems.Add($"{name}: зібрано {fight.xpCollected} XP, а випало {fight.xpDropped}");

            // A fight can end while the hero is surrounded.
            int exits = fight.exitsGap + fight.exitsThrough + fight.exitsCleared + fight.exitsDied;
            if (exits != fight.surrounded && exits != fight.surrounded - 1)
                problems.Add($"{name}: оточень {fight.surrounded}, а виходів {exits}");
        }

        private static void CheckWaves(FightLog fight, string name, List<string> problems)
        {
            // The first files have no waves.
            if (fight.waveLog.Count == 0) return;

            float seconds = fight.secondsBeforeWaves + fight.waveLog.Sum(wave => wave.seconds);
            if (Mathf.Abs(seconds - fight.seconds) > 1f)
                problems.Add($"{name}: хвилі разом {seconds:0.#} с, а бій {fight.seconds:0.#} с");

            int kills = fight.waveLog.Sum(wave => wave.kills);
            if (kills != fight.kills)
                problems.Add($"{name}: убито {fight.kills}, а за хвилями {kills}");
        }

        private static void CheckChoice(List<ChoiceLog> choices, int index, List<string> problems)
        {
            ChoiceLog choice = choices[index];
            bool isLast = index == choices.Count - 1;
            string name = $"вибір {index + 1} ({choice.kind})";

            if (choice.kind == ChoiceKind.Map)
            {
                int taken = choice.options.Count(option => option.taken && option.available);
                // The run can end on the map.
                if (taken != 1 && !(isLast && taken == 0))
                    problems.Add($"{name}: узято вузлів {taken}, а не один");
            }

            if (choice.kind == ChoiceKind.Shop)
            {
                int spent = choice.options.Where(option => option.taken).Sum(option => option.price);
                if (choice.paid != spent)
                    problems.Add($"{name}: заплачено {choice.paid}, а куплене коштує {spent}");
                if (!isLast && choices[index + 1].gold != choice.gold - spent)
                    problems.Add($"{name}: після магазину {choices[index + 1].gold} золота, а мало лишитися {choice.gold - spent}");
            }
        }

        private static void CheckKills(RunLogData run, List<string> problems)
        {
            int kills = run.fights.Sum(fight => fight.kills);
            // The game does not count the larvae that the boss calls, the log does.
            bool hasBoss = run.fights.Any(fight => fight.node == NodeType.Boss.ToString());
            if (hasBoss ? kills < run.runKills : kills != run.runKills)
                problems.Add($"у боях убито {kills}, а на екрані результату {run.runKills}");
        }

        private static void CheckCards(RunLogData run, List<string> problems)
        {
            int levels = run.fights.Sum(fight => fight.levelEnd - fight.levelStart);
            int cards = Settled(run, ChoiceKind.Card);
            // The run can end before the last card is taken.
            bool isInterrupted = run.outcome != RunOutcome.Won && run.fights.Count > 0 &&
                                 run.fights[run.fights.Count - 1].result != RunOutcome.Won;
            if (levels != cards && !(isInterrupted && levels == cards + 1))
                problems.Add($"рівнів {levels}, а карток узято {cards}: гра могла загубити вибір");

            // The first files have no stats after the cards; their cards have no rarity either.
            bool hasStats = run.choices.Exists(choice => choice.kind == ChoiceKind.Stat ||
                                                         choice.options.Exists(option => !string.IsNullOrEmpty(option.rarity)));
            int stats = Settled(run, ChoiceKind.Stat);
            if (hasStats && cards != stats &&
                !(isInterrupted && cards == stats + 1))
                problems.Add($"карток узято {cards}, а стат {stats}: гра могла загубити вибір");
        }

        // With everything taken to the limit there is nothing to choose, and the game goes on.
        private static int Settled(RunLogData run, string kind) => run.choices.Count(choice =>
            choice.kind == kind && (choice.options.Count == 0 || choice.options.Exists(option => option.taken)));

        private static void CheckDeath(RunLogData run, List<string> problems)
        {
            DeathLog death = run.death;
            if (run.outcome != RunOutcome.Died)
            {
                if (!string.IsNullOrEmpty(death.killer))
                    problems.Add($"герой не загинув, а вбивця {death.killer}");
                return;
            }

            string lastHit = death.lastHits.Count > 0 ? death.lastHits[death.lastHits.Count - 1].type : "ніхто";
            if (death.killer != lastHit)
                problems.Add($"вбивця {death.killer}, а останнім ударив {lastHit}");
        }
    }
}
