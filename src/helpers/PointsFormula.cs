using System;
using System.Collections.Generic;

namespace OSBase.Helpers;

// The points formula (2026Q4, points distance added 2027Q1), a line-for-line port of OSWeb's PointsFormula.php (the
// reference implementation, quoted in osbase-order-2026Q4.md appendix A). The site owns the
// values (points_formula table, synced into our schema) and this class; OSBase computes the
// same numbers at kill time. Keep the two in lockstep -- acceptance check 2 in the order
// recomputes every elo_kill_event row with the PHP class and expects an exact match.
//
// DEFAULTS only cover a name missing from the table (the table is supposed to carry every
// row) and the case where the table can't be read at all -- EloRating logs loudly for both.
public sealed class PointsFormula {
    public static readonly IReadOnlyDictionary<string, double> Defaults = new Dictionary<string, double> {
        ["START_POINTS"] = 1000.0,
        ["FLOOR"] = 1.0,
        ["EVEN"] = 2.0,
        ["TOP"] = 25.0,
        ["EXP"] = 1.5,
        ["W"] = 0.2,
        ["HS_BONUS"] = 1.0,
        ["WARMUP_KILLS"] = 50.0,
        ["DEATH_SHARE"] = 0.5,
        ["MAX_KILL"] = 0.0,
        ["BONUS_PLANT"] = 2.0,
        ["BONUS_DEFUSE"] = 2.0,
        ["BONUS_BOMB_PICKUP"] = 1.0,
        ["BONUS_BOMB_DROP"] = 1.0,
        ["BONUS_ROUND_WIN"] = 1.0,
        ["BONUS_ASSIST"] = 1.0,
        // 2027Q1 (osbase-order-2027Q1.md section 3): how much of the distance is points
        // rather than placement. 0 here and not the site's 0.5 on purpose -- a table without
        // the row must price exactly as 2026Q4 did.
        ["GAP_WEIGHT"] = 0.0,
        ["GAP_MIN_LEAD"] = 500.0,
    };

    private readonly Dictionary<string, double> v;

    // Unknown names are dropped, missing names take the default -- same as the PHP constructor.
    public PointsFormula(IReadOnlyDictionary<string, double>? values = null) {
        v = new Dictionary<string, double>(Defaults);
        if (values == null) {
            return;
        }

        foreach (var kv in values) {
            if (v.ContainsKey(kv.Key)) {
                v[kv.Key] = kv.Value;
            }
        }
    }

    public double Value(string name) => v[name];

    public IReadOnlyDictionary<string, double> Values => v;

    public double StartPoints => v["START_POINTS"];
    public double Even => v["EVEN"];
    public int WarmupKills => (int)v["WARMUP_KILLS"];

    // Where both sides stood on the points board at map start. Points is null when the points
    // distance does not apply (seasons before 2027Q1): placement alone, whatever GAP_WEIGHT is.
    public readonly record struct Standing(int AttackerPlace, int VictimPlace, int BoardSize, PointsAtStart? Points = null);

    public readonly record struct PointsAtStart(decimal Attacker, decimal Victim, decimal Leader);

    // Base: what the distance on the board is worth before rating, weapon and headshot.
    // g_place = (attacker place - victim place) / board size
    // g_gap   = (victim points - attacker points) / the leader's lead over START_POINTS
    // Both clamped to [-1, 1], then mixed by GAP_WEIGHT.
    public double Base(Standing at) {
        double g = at.BoardSize > 0 ? (at.AttackerPlace - at.VictimPlace) / (double)at.BoardSize : 0.0;
        g = Math.Max(-1.0, Math.Min(1.0, g));

        double weight = v["GAP_WEIGHT"];
        if (at.Points is { } points && weight != 0) {
            double lead = Math.Max((double)points.Leader - v["START_POINTS"], v["GAP_MIN_LEAD"]);
            double gap = lead > 0 ? (double)(points.Victim - points.Attacker) / lead : 0.0;
            gap = Math.Max(-1.0, Math.Min(1.0, gap));
            g = (1 - weight) * g + weight * gap;
        }

        double even = v["EVEN"];

        return g > 0
            ? even + (v["TOP"] - even) * Math.Pow(g, v["EXP"])
            : even + (even - v["FLOOR"]) * g;
    }

    // What the attacker earns. surprise = 1 - expected (rating's own number). killsBefore =
    // the attacker's kills this season before this one; under WARMUP_KILLS it's flat EVEN.
    public decimal KillPoints(Standing at, double surprise,
                              double weaponWeight, bool headshot, int killsBefore) {
        if (killsBefore < v["WARMUP_KILLS"]) {
            return Round2(v["EVEN"]);
        }

        double kill = Base(at)
            * (1 + v["W"] * (2 * surprise - 1))
            * weaponWeight;

        if (v["MAX_KILL"] > 0) {
            kill = Math.Min(kill, v["MAX_KILL"]);
        }

        return Round2(kill + (headshot ? v["HS_BONUS"] : 0.0));
    }

    // What the victim loses, as a positive number (the ledger stores it negative). The same
    // base the attacker was paid from, and only that -- the attacker's rating term, weapon and headshot are theirs, not the
    // victim's fault. Clipped to the victim's balance, never below 0.
    public decimal DeathLoss(Standing at, int attackerKillsBefore, int victimKillsBefore, decimal victimBalance) {
        if (victimKillsBefore < v["WARMUP_KILLS"]) {
            return 0m;
        }

        double b = attackerKillsBefore < v["WARMUP_KILLS"]
            ? v["EVEN"]
            : Base(at);

        double loss = Math.Max(0.0, Math.Min(v["DEATH_SHARE"] * b, (double)victimBalance));
        return Round2(loss);
    }

    // PHP round() is half-away-from-zero, same as MidpointRounding.AwayFromZero.
    private static decimal Round2(double value) {
        return Math.Round((decimal)value, 2, MidpointRounding.AwayFromZero);
    }
}
