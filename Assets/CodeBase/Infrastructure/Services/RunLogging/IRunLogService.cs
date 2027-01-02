using System;
using System.Collections.Generic;
using CodeBase.Data;
using CodeBase.StaticData.Enemy;
using CodeBase.StaticData.Perk;

namespace CodeBase.Infrastructure.Services.RunLogging
{
    /// <summary>
    /// Records what the player does in a run and writes it to a file (see <see cref="RunLogFile"/>). It only watches:
    /// every call is safe at any moment, does nothing without an open run and never throws into the game.
    /// </summary>
    public interface IRunLogService : IService
    {
        /// <summary>The fight going on now; null outside fights.</summary>
        FightLog Fight { get; }

        /// <summary>The hero is chosen and the meta bonuses are applied. A run still open is closed as left.</summary>
        void StartRun();

        /// <param name="outcome">One of <see cref="RunOutcome"/>.</param>
        void EndRun(string outcome);

        void FightStarted();
        void FightEnded(string result);

        /// <summary>Call before the death is announced: the last kill of a wave can end the fight.</summary>
        void EnemyKilled(EnemyTypeId type, int xpDropped);

        /// <param name="kind">One of <see cref="ChoiceKind"/>.</param>
        /// <param name="options">Builds the options (see <see cref="RunOptions"/>); called only when a run is recorded.</param>
        /// <param name="revealSeconds">Time before the player can see all options; not counted as thinking.</param>
        /// <param name="row">Map row; the current one by default.</param>
        void ChoiceShown(string kind, Func<List<OptionLog>> options, float revealSeconds = 0f, int row = -1);

        void ChoiceTaken(string kind, int option, int paid = 0);

        /// <summary>What came out of the taken option, when that is rolled only afterwards.</summary>
        void ChoiceRewarded(string kind, PerkOffer reward);

        /// <summary>The shown options are replaced by new ones: closes this choice, the new set is a choice of its own.</summary>
        void ChoiceRerolled(string kind, int paid);

        /// <summary>Does nothing when the open choice is of another kind, so closing twice is safe.</summary>
        void ChoiceClosed(string kind);

        /// <summary>The hero's probe of the current fight.</summary>
        void Attach(IRunProbe probe);
        void Detach(IRunProbe probe);

        /// <summary>One frame of an active fight.</summary>
        void CountFrame(float unscaledSeconds);

        void Save();
    }

    /// <summary>What only the hero knows (<see cref="CodeBase.Player.RunProbe"/>).</summary>
    public interface IRunProbe
    {
        /// <summary>The fight is about to be closed.</summary>
        void FinishFight(FightLog fight, string result);
        void DescribeDeath(DeathLog death);
    }
}
