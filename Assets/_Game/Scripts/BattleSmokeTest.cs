using System.Collections.Generic;
using UnityEngine;
using Brawlkin.Sim;

public class BattleSmokeTest : MonoBehaviour
{
    static UnitStats Make(ClassType c, int cost, int hp, int atk, int arm,
                          float aspd, float range, float ms, float crit)
    {
        return new UnitStats
        {
            Class = c, Cost = cost, Hp = hp, Atk = atk, Arm = arm,
            AttackSpeed = aspd, Range = range, MoveSpeed = ms, Crit = crit
        };
    }

    static readonly UnitStats Barrelbert = Make(ClassType.Tank, 2, 1050, 38, 22, 0.70f, 1, 1.8f, 0f);
    static readonly UnitStats Cinderoo   = Make(ClassType.Mage, 3, 480, 68, 4, 0.80f, 4, 2.4f, 0.05f);
    static readonly UnitStats Quillshot  = Make(ClassType.Hunter, 2, 520, 56, 6, 1.10f, 5, 2.2f, 0.15f);
    static readonly UnitStats Mossjaw    = Make(ClassType.Tank, 3, 1200, 34, 28, 0.60f, 1, 1.6f, 0f);
    static readonly UnitStats Velvetfang = Make(ClassType.Assassin, 4, 560, 82, 7, 1.25f, 1, 3.6f, 0.25f);
    static readonly UnitStats Mellow     = Make(ClassType.Support, 3, 700, 30, 10, 0.80f, 3, 2.0f, 0f);

    void Start()
    {
        int h1, t1, e1; var o1 = Run(777, out h1, out t1, out e1);
        int h2, t2, e2; var o2 = Run(777, out h2, out t2, out e2);

        Debug.Log("Savas: " + o1 + ", " + t1 + " tick (" + (t1 / (float)SimConfig.TicksPerSecond) +
                  " sn), " + e1 + " olay");
        Debug.Log("Ayni seed iki kez -> deterministik: " + (h1 == h2 && o1 == o2 && t1 == t2));
        int h3, t3, e3; var o3 = Run(999, out h3, out t3, out e3);
        Debug.Log("Farkli seed (999): " + o3 + ", " + t3 + " tick");
    }

    BattleOutcome Run(uint seed, out int hash, out int ticks, out int eventCount)
    {
        var state = new BattleState(seed);
        // Oyuncu solda (x negatif), rakip sagda
        state.AddUnit(TeamSide.Player, 1, Barrelbert, 1, new Vec2(-1, 1));
        state.AddUnit(TeamSide.Player, 3, Cinderoo,   1, new Vec2(-3, 0));
        state.AddUnit(TeamSide.Player, 5, Quillshot,  1, new Vec2(-3, 2));
        state.AddUnit(TeamSide.Enemy,  4, Mossjaw,    1, new Vec2(1, 1));
        state.AddUnit(TeamSide.Enemy,  6, Velvetfang, 1, new Vec2(3, 0));
        state.AddUnit(TeamSide.Enemy,  7, Mellow,     1, new Vec2(3, 2));

        var sim = new Simulation(state);
        var events = new List<SimEvent>(256);
        int h = 17;
        eventCount = 0;

        while (!sim.IsFinished)
        {
            events.Clear();
            sim.Step(events);
            for (int i = 0; i < events.Count; i++)
            {
                var e = events[i];
                h = h * 31 + (int)e.Type;
                h = h * 31 + e.Tick;
                h = h * 31 + e.SourceId;
                h = h * 31 + e.TargetId;
                h = h * 31 + e.Value;
            }
            eventCount += events.Count;
        }
        hash = h;
        ticks = state.Tick;
        return sim.Outcome;
    }
}