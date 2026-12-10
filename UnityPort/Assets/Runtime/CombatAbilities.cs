using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace OutpostZero
{
    public sealed partial class OutpostGame
    {
        sealed class ScheduledAttack { public float remaining; public Action effect; }
        readonly List<ScheduledAttack> scheduled = new();
        readonly HashSet<Target> dashHits = new();
        float blessing, stealth, aerial, spin, spinTick, cheerTime, ghostTime, cutinTime;
        int cheerHero = -1, cutinHero;
        bool rapidFire;
        float[] reloadTimers;
        readonly List<SmokeCloud> smokes = new();

        sealed class SmokeCloud
        {
            public Vector2 point;
            public float radius, duration = 4;
        }

        void FireBow(Vector2 heading, float damage, float radius, bool drag)
        {
            float speed = 1400 * (1 + Active.Passive("spd") * .04f) * (cheerTime > 0 && cheerHero == 1 ? 1.3f : 1);
            Fire(Position + heading * 26 + Vector2.down * 18, heading, AttackRange * (drag ? 1.5f : 1), speed, damage,
                radius, pierce: 2, arrow: true, drag: drag, snipe: drag ? 0 : 1 + .15f * Active.Passive("snipe"));
        }

        void Schedule(float time, Action effect) => scheduled.Add(new ScheduledAttack { remaining = time, effect = effect });

        void TickAbilities(float dt)
        {
            blessing -= dt;
            stealth -= dt;
            cheerTime -= dt;
            ghostTime -= dt;
            cutinTime -= dt;
            smokes.RemoveAll(m => (m.duration -= dt) <= 0);
            if (aerial > 0 && (aerial -= dt) <= 0) Land();
            if (spin > 0)
            {
                spin -= dt;
                if (game.active != 3) spin = 0;
                if ((spinTick -= dt) <= 0 && spin > 0)
                {
                    spinTick = .35f;
                    var center = Position;
                    Pulse(160 * RangeFactor, .65f, 85);
                    shots.RemoveAll(shot => shot.hostile && Vector2.Distance(shot.pos, center) < 160 * RangeFactor);
                }
            }
            for (int i = scheduled.Count - 1; i >= 0; i--)
            {
                var attack = scheduled[i];
                attack.remaining -= dt;
                if (attack.remaining > 0) continue;
                scheduled.RemoveAt(i);
                attack.effect();
            }
            for (int i = 0; i < reloadTimers.Length; i++)
                if (reloadTimers[i] > 0 && (reloadTimers[i] -= dt) <= 0) game.characters[i].magazine = catalog.characters[i].mag;
        }

        static Vector2 Rotate(Vector2 direction, float degrees) =>
            (Vector2)(Quaternion.Euler(0, 0, degrees) * direction);

        void AddGauge(float points) => Active.gauge = Mathf.Min(100, Active.gauge + points);

        void Push(Target target, Vector2 direction, float distance)
        {
            if (target.enemy == null || target.hp <= 0) return;
            target.pos += direction * distance;
            target.attack = Mathf.Max(.3f, target.attack);
        }

        void Pulse(float radius, float damage, float push = 0)
        {
            Vector2 center = Position;
            Effect(VisualKind.Ring, center, .28f, game.active == 0 ? Blood : Steel, radius);
            foreach (var target in Targets.Where(t => Vector2.Distance(t.pos, center) - t.radius <= radius).ToArray())
            {
                Hit(target, Damage * damage);
                if (push > 0) Push(target, (target.pos - center).normalized, push * (1 + Active.Passive("amp") * .15f));
            }
        }

        void Arc(Vector2 center, Vector2 heading, float radius, float minDot, float damage)
        {
            Effect(VisualKind.Arc, center, .15f, Steel, radius, heading, Mathf.Acos(minDot) * Mathf.Rad2Deg);
            foreach (var target in Targets.Where(t => Vector2.Distance(t.pos, center) - t.radius <= radius &&
                Vector2.Dot((t.pos - center).normalized, heading) >= minDot).ToArray())
            {
                Hit(target, damage);
                if (cheerTime > 0 && cheerHero == 3) Push(target, (target.pos - center).normalized, 70);
            }
        }

        void ReloadNow()
        {
            Active.magazine = Hero.mag;
            reloadTimers[game.active] = 0;
        }

        void Skill(int slot)
        {
            int hero = game.active;
            if (aerial > 0)
            {
                if (slot == 3) Land();
                return;
            }
            if (slot == 3)
            {
                if (Active.ult < 99.99f) { Notice($"궁극기 포인트가 부족해요 ({(int)Active.ult}/100)"); return; }
                Active.ult = 0;
                Ultimate(hero);
                AddGauge(40);
            }
            else
            {
                if (Active.cooldown[slot] > 0 || (hero == 1 && slot == 0 && rapidFire)) return;
                Active.cooldown[slot] = Hero.cooldowns[slot] * Mathf.Max(.4f, 1 - Active.Passive("cdr") * .04f);
                if (slot == 0) PrimarySkill(hero);
                else if (slot == 1) SecondarySkill(hero);
                else Dash(hero);
                AddGauge(15);
            }
            Notice(Hero.skills[slot]);
        }

        void PrimarySkill(int hero)
        {
            switch (hero)
            {
                case 0: Pulse((30 + AttackRange) * 1.5f, 2); break;
                case 1: ReloadNow(); Active.cooldown[0] = 0; rapidFire = true; break;
                case 2:
                    for (int i = 0; i < 4; i++)
                        Fire(Position, Rotate(facing, i * 90), 500 * RangeFactor, 1100, Damage * 2, 25 * RangeFactor, pierce: 9999);
                    break;
                case 4: FireBow(facing, Damage * 4, 50 * RangeFactor, true); break;
                case 3:
                    Vector2 origin = Position, heading = facing;
                    float range = RangeFactor, damage = Damage;
                    for (int i = 1; i <= 4; i++)
                    {
                        float near = (i * 100 - 50) * range, far = (i * 100 + 50) * range;
                        Schedule(.01f + (i - 1) * .1f, () =>
                        {
                            Effect(VisualKind.Arc, origin, .3f, new Color(.96f, .8f, .54f), far, heading, 30);
                            foreach (var t in Targets.Where(t => Vector2.Dot((t.pos - origin).normalized, heading) > .80f &&
                                Vector2.Distance(t.pos, origin) + t.radius >= near && Vector2.Distance(t.pos, origin) - t.radius <= far).ToArray())
                            { Hit(t, damage); Push(t, (t.pos - origin).normalized, 100); }
                        });
                    }
                    break;
            }
        }

        void SecondarySkill(int hero)
        {
            switch (hero)
            {
                case 0: buffTime = 4; Active.cooldown[1] += 4; break;
                case 1:
                    float radius = 200 * RangeFactor, damage = Damage * 8;
                    for (int i = 0; i < 4; i++)
                    {
                        Vector2 point = Position + Rotate(Vector2.right, i * 90) * AttackRange;
                        Effect(VisualKind.Fuse, Position, 1.85f, Flame, radius, point);
                        Schedule(1.85f, () =>
                        {
                            Effect(VisualKind.Ring, point, .45f, Flame, radius);
                            foreach (var target in Targets.Where(t => Vector2.Distance(t.pos, point) < radius + t.radius).ToArray())
                                Hit(target, damage);
                        });
                    }
                    break;
                case 2:
                    for (int i = 0; i < game.characters.Length; i++)
                        if (game.characters[i].hp > 0)
                            game.characters[i].hp = Mathf.Min(MaxHp(i), game.characters[i].hp + MaxHp(i) * .2f);
                    blessing = 5;
                    Active.cooldown[1] += 5;
                    break;
                case 3: spin = 3; spinTick = 0; Active.cooldown[1] += 3; break;
                case 4: smokes.Add(new SmokeCloud { point = Position + facing * 300, radius = 180 * RangeFactor }); break;
            }
        }

        void Dash(int hero)
        {
            dashDirection = facing;
            dashTime = .2f;
            dashHits.Clear();
            invulnerable = Mathf.Max(invulnerable, hero == 2 ? 3 : .25f);
            if (hero == 1) { ReloadNow(); stealth = 3.2f; }
            if (hero == 4)
                for (int i = -2; i <= 2; i++) FireBow(Rotate(-dashDirection, i * 5), Damage * .7f, 6 * RangeFactor, true);
        }

        void MoveDash(float dt)
        {
            game.position += dashDirection * ((Hero.bow ? 1300 : 1500) * Mathf.Min(dt, dashTime));
            dashTime -= dt;
            Effect(VisualKind.Dash, Position, .19f, new Color(.8f, .87f, 1, .43f), 98, dashDirection);
            if (game.active == 1 || Hero.bow) return;
            foreach (var t in zombies.Where(z => z.hp > 0 &&
                Vector2.Distance(z.pos, Position) - z.radius < 64 * RangeFactor).ToArray())
            {
                if (!dashHits.Add(t)) continue;
                if (game.active == 3) Push(t, dashDirection, (70 + Mathf.Max(0, dashTime) * 1500) * (1 + Active.Passive("amp") * .15f));
                else Hit(t, Damage * (game.active == 0 ? 1.8f : 1.5f));
            }
        }

        void Land()
        {
            aerial = 0;
            Pulse(248 * RangeFactor, 5, 110);
        }

        void Ultimate(int hero)
        {
            cutinHero = hero;
            cutinTime = 1.1f;
            if (hero == 2)
            {
                aerial = 3;
                dashTime = 0;
                return;
            }
            if (hero == 4) { ArrowRain(); return; }
            int ticks = hero == 1 ? 20 : 6;
            for (int i = 0; i < ticks; i++)
            {
                int tick = i;
                Schedule((i + 1) * (3f / ticks), () =>
                {
                    if (game.active != hero) return;
                    if (hero == 1)
                    {
                        for (int j = 0; j < 6; j++)
                            Fire(Position, Rotate(facing, j * 60 + tick * 18), 625 * RangeFactor, 1000, Damage,
                                pierce: Active.Passive("pierce") + 1);
                    }
                    else Pulse(248 * RangeFactor, hero == 0 ? 1 : 1.5f, hero == 3 ? 100 : 0);
                });
            }
        }

        void ArrowRain()
        {
            float radius = 300 * RangeFactor;
            var candidates = zombies.Where(z => z.hp > 0 && Vector2.Distance(z.pos, Position) < AttackRange).ToArray();
            var cluster = candidates.OrderByDescending(z => candidates.Count(o => (o.pos - z.pos).sqrMagnitude < radius * radius)).FirstOrDefault();
            Vector2 point = cluster?.pos ?? Position + facing * 400;
            float interval = .2f / (1 + Active.Passive("spd") * .04f);
            float damage = Damage * .4f;
            AtlasEffect("arrow_rain", point, radius * 2.2f, 3, loop: true);
            for (float time = interval; time <= 3.001f; time += interval)
                Schedule(time, () =>
                {
                    foreach (var target in Targets.Where(t => Vector2.Distance(t.pos, point) < radius + t.radius).ToArray())
                    {
                        Hit(target, damage);
                        target.slowed = Mathf.Max(target.slowed, interval + .03f);
                    }
                });
        }

        void Switch(int hero)
        {
            if (hero == game.active || switchTime > 0 || aerial > 0 || game.characters[hero].hp <= 0) return;
            int outgoing = game.active;
            bool charged = Active.gauge >= 100;
            if (charged) Active.gauge = 0;
            game.active = hero;
            attackTime = 0;
            switchTime = .8f;
            dashTime = 0;
            if (!charged) return;
            switch (hero)
            {
                case 0: Pulse(260 * RangeFactor, 4); break;
                case 1:
                    for (int i = 0; i < 16; i++)
                        Fire(Position, Rotate(Vector2.right, i * 22.5f), 625 * RangeFactor, 1000, Damage * 2,
                            pierce: Active.Passive("pierce") + 1);
                    ghostTime = 3;
                    invulnerable = Mathf.Max(invulnerable, 3);
                    break;
                case 2: Pulse(260 * RangeFactor, 2, 109); break;
                case 3: Pulse(280 * RangeFactor, 3, 109); break;
                case 4:
                    float speed = 1400 * (1 + Active.Passive("spd") * .04f);
                    AtlasEffect("arrow_burst", Position, 320, .45f);
                    for (int i = 0; i < 12; i++)
                        Fire(Position, Rotate(Vector2.right, i * 30), AttackRange, speed, Damage * 1.5f,
                            6 * RangeFactor, pierce: 2, arrow: true);
                    break;
            }
            cheerTime = 6;
            cheerHero = outgoing;
        }
    }
}
