using UnityEngine;

namespace CodeBase.Infrastructure.Services.RunLogging
{
    public enum SurroundExit
    {
        /// <summary>No exit in this check.</summary>
        None,

        /// <summary>The hero left towards a sector without enemies.</summary>
        Gap,

        /// <summary>The hero left towards enemies.</summary>
        Through,

        /// <summary>The hero stayed about where they were: the enemies are gone.</summary>
        Cleared,
    }

    /// <summary>
    /// Is the hero surrounded, and how do they get out? The circle around the hero is split into 8 sectors: surrounded
    /// from 5 sectors with enemies, free again after two checks in a row with 3 or fewer. Even a random direction leads
    /// into a gap in about 3 cases of 8, so only a much bigger share of <see cref="SurroundExit.Gap"/> means that
    /// players see the gap.
    /// </summary>
    public class SurroundTracker
    {
        public const float Radius = 8f;

        /// <summary>Seconds between checks.</summary>
        public const float CheckInterval = 0.2f;

        private const int Sectors = 8;
        private const int SurroundedSectors = 5;
        private const int FreeSectors = 3;
        private const int FreeChecks = 2;
        private const float MinShift = 1.5f;

        // From one second before the exit begins to the check that confirms it.
        private const int HistoryLength = 5 + FreeChecks;

        private readonly Vector2[] _positions = new Vector2[HistoryLength];
        private readonly int[] _busySectors = new int[HistoryLength];
        private int _checks;
        private int _freeChecks;
        private int _busy;

        public bool IsSurrounded { get; private set; }

        /// <summary>Counts an enemy at <paramref name="offset"/> from the hero in the next <see cref="Check"/>.</summary>
        public void Add(Vector2 offset)
        {
            if (offset.sqrMagnitude <= Radius * Radius)
                _busy |= 1 << SectorOf(offset);
        }

        /// <summary>Call every <see cref="CheckInterval"/> seconds, after <see cref="Add"/> for every enemy.</summary>
        public SurroundExit Check(Vector2 hero)
        {
            int busy = _busy;
            _busy = 0;
            _positions[_checks % HistoryLength] = hero;
            _busySectors[_checks % HistoryLength] = busy;
            _checks++;

            int count = CountBits(busy);
            if (!IsSurrounded)
            {
                IsSurrounded = count >= SurroundedSectors;
                _freeChecks = 0;
                return SurroundExit.None;
            }

            _freeChecks = count <= FreeSectors ? _freeChecks + 1 : 0;
            if (_freeChecks < FreeChecks)
                return SurroundExit.None;

            IsSurrounded = false;
            return ExitTowards(hero);
        }

        private SurroundExit ExitTowards(Vector2 hero)
        {
            int oldest = _checks > HistoryLength ? _checks % HistoryLength : 0;
            Vector2 shift = hero - _positions[oldest];
            if (shift.magnitude < MinShift)
                return SurroundExit.Cleared;

            bool wasBusy = (_busySectors[oldest] & (1 << SectorOf(shift))) != 0;
            return wasBusy ? SurroundExit.Through : SurroundExit.Gap;
        }

        private static int SectorOf(Vector2 direction)
        {
            float turn = (Mathf.Atan2(direction.y, direction.x) + Mathf.PI) / (2f * Mathf.PI);
            return Mathf.FloorToInt(turn * Sectors) % Sectors;
        }

        private static int CountBits(int mask)
        {
            int count = 0;
            for (; mask != 0; mask &= mask - 1)
                count++;
            return count;
        }
    }
}
