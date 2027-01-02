using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using CodeBase.Data;
using CodeBase.Infrastructure.Map;
using CodeBase.Infrastructure.Services.RunLogging;

namespace CodeBase.Editor.RunLogs
{
    /// <summary>
    /// Turns run logs into a summary to read and three tables. Runs on different balance (name, hash) or with different
    /// heroes are never mixed; runs of one player are averaged before players are compared.
    /// </summary>
    public class RunLogSummary
    {
        private const float MaxSlowShare = 0.1f;
        private const string None = "–";

        private readonly Dictionary<string, string> _names;
        private readonly List<Entry> _runs = new List<Entry>();
        private readonly List<string> _rejected = new List<string>();

        /// <param name="names">Optional names of players: "p-7f3a" → "я".</param>
        public RunLogSummary(Dictionary<string, string> names = null)
        {
            _names = names ?? new Dictionary<string, string>();
        }

        /// <param name="run">Null when the file cannot be read.</param>
        public void Add(string file, RunLogData run)
        {
            if (run == null || string.IsNullOrEmpty(run.playerId))
                _rejected.Add($"{file}: не читається як звіт забігу");
            else if (run.schema != RunLogChecks.Schema)
                _rejected.Add($"{file}: схема {run.schema}, а потрібна {RunLogChecks.Schema}");
            else if (run.fights.Count == 0)
                _rejected.Add($"{file}: жодного бою");
            else
                _runs.Add(new Entry(file, run, RunLogChecks.Validate(run)));
        }

        public string ToMarkdown()
        {
            var text = new StringBuilder();
            text.AppendLine("# Звіти забігів").AppendLine();
            WriteFiles(text);

            foreach (IGrouping<(string label, string hash, string hero), Entry> group in _runs
                         .GroupBy(entry => (entry.Run.balanceLabel, entry.Run.balanceHash, entry.Run.hero))
                         .OrderBy(group => group.Key.balanceLabel, StringComparer.Ordinal)
                         .ThenBy(group => group.Key.balanceHash, StringComparer.Ordinal)
                         .ThenBy(group => group.Key.hero, StringComparer.Ordinal))
            {
                List<Entry> runs = group.OrderBy(entry => entry.Run.playerId, StringComparer.Ordinal)
                    .ThenBy(entry => entry.Run.playerRun).ToList();
                text.AppendLine($"# {group.Key.hero}, баланс «{group.Key.label}» ({group.Key.hash})").AppendLine();
                WritePlayers(text, runs);
                WriteWaves(text, runs);
                WriteRisk(text, runs);
                WriteChoices(text, runs);
                WriteEndings(text, runs);
                WriteBotAndPeople(text, runs, group.Key.hero, group.Key.label);
            }

            return text.ToString();
        }

        // ---------- 1. Files ----------

        private void WriteFiles(StringBuilder text)
        {
            text.AppendLine("## Перевірка файлів").AppendLine();
            text.AppendLine($"Узято забігів: {_runs.Count}, відкинуто файлів: {_rejected.Count}.").AppendLine();
            foreach (string rejected in _rejected)
                text.AppendLine($"- Відкинуто {rejected}.");

            foreach (Entry entry in _runs)
            {
                if (entry.Marks.Count > 0)
                    text.AppendLine($"- {entry.File}: {string.Join("; ", entry.Marks)}. Не входить у «Бот і люди».");
            }

            foreach (IGrouping<string, Entry> label in _runs.GroupBy(entry => entry.Run.balanceLabel))
            {
                List<string> hashes = label.Select(entry => entry.Run.balanceHash).Distinct().ToList();
                if (hashes.Count > 1)
                    text.AppendLine($"- Увага, баланс «{label.Key}»: числа змінено, назву ні ({string.Join(", ", hashes)}).");
            }

            text.AppendLine();
        }

        // ---------- 2. Players ----------

        private void WritePlayers(StringBuilder text, List<Entry> runs)
        {
            text.AppendLine("## Хто як грав").AppendLine();
            Row(text, "Гравець", "Забіг", "Стоїть", "Спринт", "HP/хв стоячи", "HP/хв у русі", "З оточення проходом",
                "Ризик узято", "Кінець");
            Line(text, 9);
            foreach (Entry entry in runs)
            {
                RunLogData run = entry.Run;
                List<ChoiceLog> risks = Risks(run, null).ToList();
                Row(text, Name(run), run.playerRun.ToString(), Percent(StandShare(run)),
                    Percent(Share(run.fights.Sum(fight => fight.sprintSeconds), Seconds(run))),
                    Number(LostStanding(run)), Number(LostMoving(run)), Percent(GapShare(run)),
                    risks.Count > 0 ? $"{risks.Count(TookRisk)} з {risks.Count}" : None, Ending(run.outcome));
            }

            text.AppendLine();
        }

        // ---------- 3. Waves ----------

        private static void WriteWaves(StringBuilder text, List<Entry> runs)
        {
            var waves = runs.SelectMany(entry => entry.Run.fights)
                .SelectMany(fight => fight.waveLog.Select(wave => (fight, wave))).ToList();
            // The first files have no waves.
            if (waves.Count == 0) return;

            text.AppendLine("## Хвилі").AppendLine();
            text.AppendLine("Усі числа, крім найдовшої паузи, це медіани. Секунди лише для пройдених хвиль.").AppendLine();
            Row(text, "Бій", "Хвиля", "Почали", "Пройшли", "Секунд", "HP на початку", "HP наприкінці",
                "Пауза без влучань, с", "Найдовша пауза, с", "Відстань до ворога в паузі");
            Line(text, 10);
            foreach (var group in waves.GroupBy(item => (item.fight.waves, item.wave.wave))
                         .OrderBy(group => group.Key.waves, StringComparer.Ordinal).ThenBy(group => group.Key.wave))
            {
                List<WaveLog> all = group.Select(item => item.wave).ToList();
                List<WaveLog> done = group.Where(item => IsDone(item.fight, item.wave)).Select(item => item.wave).ToList();
                Row(text, group.Key.waves, group.Key.wave.ToString(), all.Count.ToString(), done.Count.ToString(),
                    Number(Median(done.Select(wave => wave.seconds))), Number(Median(all.Select(wave => wave.hpStart))),
                    Number(Median(all.Select(wave => wave.hpEnd))), Number(Median(all.Select(wave => wave.longestNoHit))),
                    Number(all.Max(wave => wave.longestNoHit)), Number(Median(all.Select(wave => wave.noHitNearest))));
            }

            text.AppendLine();
        }

        private static bool IsDone(FightLog fight, WaveLog wave) =>
            wave != fight.CurrentWave || fight.result == RunOutcome.Won;

        // ---------- 4. Risk ----------

        private static void WriteRisk(StringBuilder text, List<Entry> runs)
        {
            text.AppendLine("## Ризик").AppendLine();
            Row(text, "Пропозиція", "Була доступна", "Узяли", "HP, коли брали", "HP, коли ні", "Золото, коли брали",
                "Втрачено HP у бою після «так»", "Після «ні»", "Виграли бій після «так»", "Після «ні»");
            Line(text, 10);
            RiskRow(text, "Еліта", ChoiceKind.Map, runs);
            RiskRow(text, "Угода в магазині (до v0.3)", ChoiceKind.Shop, runs);
            RiskRow(text, "Ризик у події", ChoiceKind.Event, runs);
            RiskRow(text, "Поліпшення біля багаття", ChoiceKind.Campfire, runs);
            text.AppendLine();
        }

        private static void RiskRow(StringBuilder text, string name, string kind, List<Entry> runs)
        {
            var yes = new List<(ChoiceLog choice, FightLog fight)>();
            var no = new List<(ChoiceLog choice, FightLog fight)>();
            foreach (Entry entry in runs)
            foreach (ChoiceLog choice in Risks(entry.Run, kind))
                (TookRisk(choice) ? yes : no).Add((choice, NextFight(entry.Run, choice)));

            Row(text, name, (yes.Count + no.Count).ToString(), yes.Count.ToString(),
                Percent(Average(yes.Select(item => (float?)item.choice.hpShare))),
                Percent(Average(no.Select(item => (float?)item.choice.hpShare))),
                Number(Average(yes.Select(item => (float?)item.choice.gold))),
                Percent(Average(yes.Select(item => LostShare(item.fight)))),
                Percent(Average(no.Select(item => LostShare(item.fight)))),
                Won(yes.Select(item => item.fight)), Won(no.Select(item => item.fight)));
        }

        private static string Won(IEnumerable<FightLog> fights)
        {
            List<FightLog> played = fights.Where(fight => fight != null).ToList();
            return played.Count > 0 ? $"{played.Count(fight => fight.result == RunOutcome.Won)} з {played.Count}" : None;
        }

        /// <summary>Choices with an offer to risk where something was decided.</summary>
        private static IEnumerable<ChoiceLog> Risks(RunLogData run, string kind) =>
            run.choices.Where(choice => (kind == null || choice.kind == kind) &&
                                        choice.options.Exists(option => option.risky) &&
                                        // Leaving the shop without a purchase is an answer; an unfinished map is not.
                                        (choice.kind == ChoiceKind.Shop || choice.options.Exists(option => option.taken)));

        private static bool TookRisk(ChoiceLog choice) => choice.options.Exists(option => option.risky && option.taken);

        // The map leads to a fight on its own row, the shop and the campfire to one further on.
        private static FightLog NextFight(RunLogData run, ChoiceLog choice) =>
            run.fights.Find(fight => choice.kind == ChoiceKind.Map ? fight.row >= choice.row : fight.row > choice.row);

        private static float? LostShare(FightLog fight) =>
            fight != null ? Share(fight.enemies.Sum(enemy => enemy.hpLost), fight.hpMax) : null;

        // ---------- 5. Choices ----------

        private static void WriteChoices(StringBuilder text, List<Entry> runs)
        {
            text.AppendLine("## Картки").AppendLine();
            List<ChoiceLog> cards = Choices(runs, ChoiceKind.Card);
            text.AppendLine($"Наборів: {cards.Count}, замінено: {cards.Count(choice => choice.rerolled)}, " +
                            $"золота на заміни: {cards.Sum(choice => choice.paid)}, " +
                            $"секунд до рішення (медіана): {Number(Median(cards.Select(choice => choice.seconds)))}.").AppendLine();
            OptionTable(text, "Картка", cards.SelectMany(choice => choice.options), option => option.id);

            // The first files have no rarity.
            List<OptionLog> rarities = cards.SelectMany(choice => choice.options)
                .Where(option => !string.IsNullOrEmpty(option.rarity)).ToList();
            if (rarities.Count > 0)
            {
                text.AppendLine();
                OptionTable(text, "Рідкість", rarities, option => option.rarity);
            }

            List<ChoiceLog> stats = Choices(runs, ChoiceKind.Stat);
            // The first files have none.
            if (stats.Count > 0)
            {
                text.AppendLine().AppendLine("## Стати після картки").AppendLine();
                text.AppendLine($"Секунд до рішення (медіана): {Number(Median(stats.Select(choice => choice.seconds)))}.")
                    .AppendLine();
                OptionTable(text, "Стата", stats.SelectMany(choice => choice.options), option => option.id);
            }

            text.AppendLine().AppendLine("## Полиця магазину").AppendLine();
            List<ChoiceLog> shops = Choices(runs, ChoiceKind.Shop);
            text.AppendLine($"Візитів: {shops.Count}, золота на вході (медіана): " +
                            $"{Number(Median(shops.Select(choice => (float)choice.gold)))}.").AppendLine();
            Row(text, "Річ", "Ціна", "Лежала", "Можна було купити", "Купили");
            Line(text, 5);
            foreach (var item in shops.SelectMany(choice => choice.options).GroupBy(option => (option.id, option.price))
                         .OrderByDescending(group => group.Count(option => option.taken))
                         .ThenByDescending(group => group.Count()))
                Row(text, item.Key.id, item.Key.price.ToString(), item.Count().ToString(),
                    item.Count(option => option.available).ToString(), item.Count(option => option.taken).ToString());

            WriteOptions(text, "Події", ChoiceKind.Event, runs);
            WriteOptions(text, "Реліквії на вибір", ChoiceKind.Relic, runs);
            text.AppendLine();
        }

        private static void WriteOptions(StringBuilder text, string title, string kind, List<Entry> runs)
        {
            text.AppendLine().AppendLine($"## {title}").AppendLine();
            Row(text, "Варіант", "Показали", "Можна було взяти", "Узяли");
            Line(text, 4);
            foreach (var option in Choices(runs, kind).SelectMany(choice => choice.options)
                         .GroupBy(option => option.id).OrderBy(group => group.Key, StringComparer.Ordinal))
                Row(text, option.Key, option.Count().ToString(), option.Count(item => item.available).ToString(),
                    option.Count(item => item.taken).ToString());
        }

        private static void OptionTable(StringBuilder text, string name, IEnumerable<OptionLog> options,
            Func<OptionLog, string> key)
        {
            Row(text, name, "Показали", "Узяли", "Частка");
            Line(text, 4);
            foreach (var item in options.GroupBy(key)
                         .Select(group => (id: group.Key, shown: group.Count(), taken: group.Count(option => option.taken)))
                         .OrderByDescending(item => (float)item.taken / item.shown).ThenByDescending(item => item.shown)
                         .ThenBy(item => item.id, StringComparer.Ordinal))
                Row(text, item.id, item.shown.ToString(), item.taken.ToString(), Percent((float)item.taken / item.shown));
        }

        private static List<ChoiceLog> Choices(List<Entry> runs, string kind) =>
            runs.SelectMany(entry => entry.Run.choices).Where(choice => choice.kind == kind).ToList();

        // ---------- 6. Endings ----------

        private void WriteEndings(StringBuilder text, List<Entry> runs)
        {
            text.AppendLine("## Де і чому зупинились").AppendLine();
            text.AppendLine("Ряд рахується від 0, як у грі. Останні стовпці описують останні 10 секунд.").AppendLine();
            Row(text, "Гравець", "Забіг", "Кінець", "Ряд", "Вузол", "Хвиль пройдено", "Рівень", "Перша картка, с",
                "Убивця", "HP за 10 с до", "Стояв", "Витривалість", "Ривок готовий", "В оточенні", "Хто бив");
            Line(text, 15);
            foreach (Entry entry in runs)
            {
                RunLogData run = entry.Run;
                FightLog last = run.fights[run.fights.Count - 1];
                FightLog firstCard = run.fights.Find(fight => fight.firstCardAt >= 0f);
                float? cardAt = firstCard != null
                    ? run.fights.TakeWhile(fight => fight != firstCard).Sum(fight => fight.seconds) + firstCard.firstCardAt
                    : null;
                DeathLog death = run.death;
                bool died = run.outcome == RunOutcome.Died;
                Row(text, Name(run), run.playerRun.ToString(), Ending(run.outcome), last.row.ToString(), last.node,
                    last.wavesCleared.ToString(), last.levelEnd.ToString(), Number(cardAt), died ? death.killer : None,
                    died ? Percent(death.hpShare10sBefore) : None, died ? Percent(death.standShareLast10s) : None,
                    died ? Percent(death.staminaShare) : None, died ? YesNo(death.dashReady) : None,
                    died ? YesNo(death.surrounded) : None,
                    died ? string.Join(", ", death.lastHits.Select(hit => $"{hit.type} {Number(hit.hpLost)} HP")) : None);
            }

            text.AppendLine();
        }

        // ---------- 7. The bot and people ----------

        private static void WriteBotAndPeople(StringBuilder text, List<Entry> runs, string hero, string label)
        {
            text.AppendLine("## Бот і люди").AppendLine();
            List<Entry> comparable = runs.Where(entry => entry.Marks.Count == 0).ToList();
            if (comparable.Count == 0)
            {
                text.AppendLine("Немає забігів, які можна порівняти: потрібні забіги з білда, без постійних поліпшень.").AppendLine();
                return;
            }

            BotTable(text, "Перші забіги", comparable.Where(entry => entry.Run.playerRun == 1), hero, label);
            BotTable(text, "Наступні забіги", comparable.Where(entry => entry.Run.playerRun > 1), hero, label);
        }

        private static void BotTable(StringBuilder text, string title, IEnumerable<Entry> runs, string hero, string label)
        {
            List<List<RunLogData>> players = runs.GroupBy(entry => entry.Run.playerId)
                .Select(group => group.Select(entry => entry.Run).ToList()).ToList();
            if (players.Count == 0) return;

            text.AppendLine($"**{title}**, гравців: {players.Count}").AppendLine();
            Row(text, "Показник", "Бот", "Найменше", "Медіана", "Найбільше", "");
            Line(text, 6);
            foreach (Guess guess in Guesses(hero, label))
            {
                // Runs of one player first, so that ten runs of one do not outweigh the others.
                List<float> values = players.Select(player => Average(player.Select(guess.Read)))
                    .Where(value => value.HasValue).Select(value => value.Value).ToList();
                if (values.Count == 0)
                {
                    Row(text, guess.Name, guess.Bot, None, None, None, "");
                    continue;
                }

                float min = values.Min();
                float max = values.Max();
                bool isOutside = guess.Max < min || guess.Min > max;
                Row(text, guess.Name, guess.Bot, guess.Format(min), guess.Format(Median(values)), guess.Format(max),
                    isOutside ? "не як у бота" : "");
            }

            text.AppendLine();
        }

        // Guesses of the balance table that these runs can prove wrong. The bot's own numbers, not goals.
        private static IEnumerable<Guess> Guesses(string hero, string label)
        {
            bool isOldBalance = label != null && label.StartsWith("v0", StringComparison.Ordinal);
            bool isBow = hero == "Archer";

            if (isBow)
            {
                yield return new Guess("Стоїть, частка бою", 0.4f, 0.6f, true, StandShare);
                yield return new Guess("HP/хв стоячи проти руху, разів", 6f, 10f, false,
                    run => Share(LostStanding(run) ?? 0f, LostMoving(run) ?? 0f));
                yield return new Guess("Промахи", 0.25f, 0.25f, true,
                    run => Share(run.fights.Sum(fight => fight.arrowsMissed), run.fights.Sum(fight => fight.arrows)));
            }
            else
            {
                yield return new Guess("Ворогів за удар", 2f, 2f, false,
                    run => Share(run.fights.Sum(fight => fight.swingHits), run.fights.Sum(fight => fight.swings)));
            }

            float surrounded = isBow ? 0.09f : 0.57f;
            yield return new Guess("В оточенні, частка першого бою", surrounded, surrounded, true,
                run => FirstFight(run) is FightLog fight ? Share(fight.surroundedSeconds, fight.seconds) : null);
            yield return new Guess("Вихід з оточення проходом (випадково 38%)", 0.38f, 0.38f, true, GapShare);
            yield return new Guess("Ворогів поруч", 3f, 5f, false,
                run => Share(run.fights.Sum(fight => fight.nearAverage * fight.seconds), Seconds(run)));
            yield return new Guess("Зібрано XP", 0.7f, 0.7f, true,
                run => Share(run.fights.Sum(fight => fight.xpCollected), run.fights.Sum(fight => fight.xpDropped)));
            yield return new Guess("Золото на заміни карток", 0f, 0f, false,
                run => run.choices.Where(choice => choice.kind == ChoiceKind.Card).Sum(choice => choice.paid));

            if (!isOldBalance) yield break;

            float seconds = isBow ? 248f : 72f;
            yield return new Guess("Перший бій, с", seconds, seconds, false,
                run => FirstFight(run) is FightLog fight && fight.result == RunOutcome.Won ? fight.seconds : null);
            yield return new Guess("Золото на вході в перший магазин", 773f, 773f, false,
                run => run.choices.Find(choice => choice.kind == ChoiceKind.Shop) is ChoiceLog shop ? shop.gold : null);
        }

        private static FightLog FirstFight(RunLogData run) =>
            run.fights.Find(fight => fight.row == 0 && fight.node == NodeType.Combat.ToString());

        // ---------- Tables ----------

        public string FightsCsv()
        {
            FieldInfo[] fields = typeof(FightLog).GetFields(BindingFlags.Public | BindingFlags.Instance)
                .Where(field => field.FieldType == typeof(string) || field.FieldType.IsPrimitive).ToArray();
            var text = new StringBuilder();
            Csv(text, new object[] { "file", "player", "playerRun", "hero", "balance", "hash", "source", "outcome" }
                .Concat(fields.Select(field => (object)field.Name)).Append("enemies"));
            foreach (Entry entry in _runs)
            foreach (FightLog fight in entry.Run.fights)
                Csv(text, RunColumns(entry).Concat(fields.Select(field => field.GetValue(fight))).Append(string.Join(" ",
                    fight.enemies.Select(enemy => FormattableString.Invariant(
                        $"{enemy.type}:{enemy.kills}/{enemy.hits}/{enemy.hpLost:0.##}")))));
            return text.ToString();
        }

        public string WavesCsv()
        {
            FieldInfo[] fields = typeof(WaveLog).GetFields(BindingFlags.Public | BindingFlags.Instance);
            var text = new StringBuilder();
            Csv(text, new object[]
            {
                "file", "player", "playerRun", "hero", "balance", "hash", "source", "outcome", "fight", "row", "waves",
            }.Concat(fields.Select(field => (object)field.Name)));
            foreach (Entry entry in _runs)
            {
                for (int i = 0; i < entry.Run.fights.Count; i++)
                {
                    FightLog fight = entry.Run.fights[i];
                    foreach (WaveLog wave in fight.waveLog)
                        Csv(text, RunColumns(entry).Concat(new object[] { i + 1, fight.row, fight.waves })
                            .Concat(fields.Select(field => field.GetValue(wave))));
                }
            }

            return text.ToString();
        }

        public string ChoicesCsv()
        {
            var text = new StringBuilder();
            Csv(text, new object[]
            {
                "file", "player", "playerRun", "hero", "balance", "hash", "source", "outcome", "choice", "kind", "row",
                "seconds", "hpShare", "gold", "rerolled", "paid", "option", "price", "available", "risky", "taken",
                "rarity", "reward", "rewardRarity",
            });
            foreach (Entry entry in _runs)
            {
                for (int i = 0; i < entry.Run.choices.Count; i++)
                {
                    ChoiceLog choice = entry.Run.choices[i];
                    foreach (OptionLog option in choice.options)
                        Csv(text, RunColumns(entry).Concat(new object[]
                        {
                            i + 1, choice.kind, choice.row, choice.seconds, choice.hpShare, choice.gold, choice.rerolled,
                            choice.paid, option.id, option.price, option.available, option.risky, option.taken,
                            option.rarity, choice.reward, choice.rewardRarity,
                        }));
                }
            }

            return text.ToString();
        }

        private IEnumerable<object> RunColumns(Entry entry) => new object[]
        {
            entry.File, Name(entry.Run), entry.Run.playerRun, entry.Run.hero, entry.Run.balanceLabel,
            entry.Run.balanceHash, entry.Run.source, entry.Run.outcome,
        };

        private static void Csv(StringBuilder text, IEnumerable<object> values) =>
            text.AppendLine(string.Join(",", values.Select(value =>
                "\"" + Convert.ToString(value, CultureInfo.InvariantCulture).Replace("\"", "\"\"") + "\"")));

        // ---------- Numbers of a run ----------

        private static float Seconds(RunLogData run) => run.fights.Sum(fight => fight.seconds);

        private static float? StandShare(RunLogData run) => Share(run.fights.Sum(fight => fight.standSeconds), Seconds(run));

        private static float? LostStanding(RunLogData run) =>
            Share(run.fights.Sum(fight => fight.hpLostStanding) * 60f, run.fights.Sum(fight => fight.standSeconds));

        private static float? LostMoving(RunLogData run) =>
            Share(run.fights.Sum(fight => fight.hpLostMoving) * 60f,
                Seconds(run) - run.fights.Sum(fight => fight.standSeconds));

        private static float? GapShare(RunLogData run) =>
            Share(run.fights.Sum(fight => fight.exitsGap),
                run.fights.Sum(fight => fight.exitsGap + fight.exitsThrough + fight.exitsCleared + fight.exitsDied));

        private static float? Share(float part, float whole) => whole > 0.001f ? part / whole : (float?)null;

        private static float? Average(IEnumerable<float?> values)
        {
            List<float> known = values.Where(value => value.HasValue).Select(value => value.Value).ToList();
            return known.Count > 0 ? known.Average() : (float?)null;
        }

        private static float? Median(IEnumerable<float> values)
        {
            List<float> sorted = values.OrderBy(value => value).ToList();
            if (sorted.Count == 0) return null;

            int middle = sorted.Count / 2;
            return sorted.Count % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2f;
        }

        // ---------- Words ----------

        private string Name(RunLogData run) =>
            _names.TryGetValue(run.playerId, out string name) ? $"{name} ({run.playerId})" : run.playerId;

        private static string Ending(string outcome)
        {
            switch (outcome)
            {
                case RunOutcome.Won: return "перемога";
                case RunOutcome.Died: return "смерть";
                case RunOutcome.GaveUp: return "Give up";
                case RunOutcome.Restarted: return "Restart";
                case RunOutcome.Quit: return "закрив гру";
                case RunOutcome.Left: return "вийшов";
                default: return "обірвано";
            }
        }

        private static string YesNo(bool value) => value ? "так" : "ні";

        private static string Percent(float? value) =>
            value.HasValue ? (value.Value * 100f).ToString("0", CultureInfo.InvariantCulture) + "%" : None;

        private static string Number(float? value) =>
            value.HasValue ? value.Value.ToString("0.#", CultureInfo.InvariantCulture) : None;

        private static void Row(StringBuilder text, params string[] cells) =>
            text.AppendLine("| " + string.Join(" | ", cells) + " |");

        private static void Line(StringBuilder text, int columns) =>
            text.AppendLine("|" + string.Concat(Enumerable.Repeat(" --- |", columns)));

        private class Entry
        {
            public readonly string File;
            public readonly RunLogData Run;

            /// <summary>Why the run is not compared with the bot; empty = it is.</summary>
            public readonly List<string> Marks = new List<string>();

            public Entry(string file, RunLogData run, List<string> problems)
            {
                File = file;
                Run = run;
                if (run.source == "editor")
                    Marks.Add("забіг із редактора");
                if (run.metaUpgrades.Count > 0)
                    Marks.Add($"постійні поліпшення ({string.Join(", ", run.metaUpgrades)})");
                if (run.slowFrameShare > MaxSlowShare)
                    Marks.Add($"гра гальмувала ({Percent(run.slowFrameShare)} кадрів)");
                Marks.AddRange(problems);
            }
        }

        private class Guess
        {
            private readonly bool _isShare;

            public readonly string Name;
            public readonly float Min;
            public readonly float Max;
            public readonly Func<RunLogData, float?> Read;

            public Guess(string name, float min, float max, bool isShare, Func<RunLogData, float?> read)
            {
                Name = name;
                Min = min;
                Max = max;
                _isShare = isShare;
                Read = read;
            }

            public string Bot => Min < Max ? $"{Format(Min)}–{Format(Max)}" : Format(Min);

            public string Format(float? value) => _isShare ? Percent(value) : Number(value);
        }
    }
}
