using System.Collections.Generic;
using CodeBase.Data;

namespace CodeBase.Infrastructure.Services.RunLogging
{
    /// <summary>The last seconds of a fight, kept to explain the hero's death. Time = seconds of the fight.</summary>
    public class LastSeconds
    {
        public const float Window = 10f;

        // Five samples a second, with room to spare.
        private readonly Sample[] _samples = new Sample[64];
        private readonly List<Hit> _hits = new List<Hit>(32);
        private int _count;

        public void AddSample(float time, float hpShare, bool standing)
        {
            _samples[_count % _samples.Length] = new Sample { Time = time, HpShare = hpShare, Standing = standing };
            _count++;
        }

        public void AddHit(float time, string enemy, float hpLost)
        {
            _hits.RemoveAll(hit => hit.Time < time - Window);
            _hits.Add(new Hit { Time = time, Enemy = enemy, HpLost = hpLost });
        }

        public void Describe(DeathLog death, float now)
        {
            int inWindow = 0;
            int standing = 0;
            int first = _count > _samples.Length ? _count - _samples.Length : 0;
            for (int i = first; i < _count; i++)
            {
                Sample sample = _samples[i % _samples.Length];
                if (sample.Time < now - Window) continue;

                if (inWindow == 0)
                    death.hpShare10sBefore = sample.HpShare;
                inWindow++;
                if (sample.Standing)
                    standing++;
            }

            death.standShareLast10s = inWindow > 0 ? (float)standing / inWindow : 0f;

            death.lastHits.Clear();
            foreach (Hit hit in _hits)
            {
                if (hit.Time < now - Window) continue;

                // The one who hit last goes to the end.
                EnemyLog enemy = death.lastHits.Find(entry => entry.type == hit.Enemy) ?? new EnemyLog { type = hit.Enemy };
                death.lastHits.Remove(enemy);
                death.lastHits.Add(enemy);
                enemy.hits++;
                enemy.hpLost += hit.HpLost;
            }
        }

        private struct Sample
        {
            public float Time;
            public float HpShare;
            public bool Standing;
        }

        private struct Hit
        {
            public float Time;
            public string Enemy;
            public float HpLost;
        }
    }
}
