using System;

namespace OSBase.Helpers;

// The Elo arithmetic that depends on WHICH SEASON a duel belongs to
// (osbase-order-2027Q1.md sections 1 and 2). Chosen from the season key and nothing else, so
// one build is correct on both sides of a quarter boundary: 2026Q4 and earlier keep playing
// on the 400 scale until the season string changes, 2027Q1 starts on the 2400 scale by
// itself. No restart or config edit has to land at midnight.
//
// Scale and K are stretched by the same factor (6), which leaves every expected score, and
// therefore the ordering and the points formula's rating term, exactly as on the old scale.
public static class RatingRules {
    public const double LegacyScale = 400.0;
    public const double StretchedScale = 2400.0;
    public const decimal StretchedStart = 3000m;

    // What 2026Q4 started at on prod (start_rating in the live elorating.cfg). The site
    // converts with the same constant, so it is fixed here rather than read from config.
    public const decimal LegacySeed = 2334m;
    public const decimal StretchFactor = 6m;

    public static bool IsStretched(string season) {
        return SeasonHelper.TryParse(season, out int year, out _) && year >= 2027;
    }

    public static double Scale(string season) => IsStretched(season) ? StretchedScale : LegacyScale;

    public static double Expected(double own, double opponent, double scale) {
        return 1.0 / (1.0 + Math.Pow(10.0, (opponent - own) / scale));
    }

    // K by experience this season: run-in, settling, established.
    public static int StretchedK(int matches, int provisionalMatches, int establishedFrom,
                                 int kProvisional, int kSettling, int kEstablished) {
        if (matches < provisionalMatches) {
            return kProvisional;
        }

        return matches < establishedFrom ? kSettling : kEstablished;
    }

    // A rating stored in one season, expressed on another season's scale. Read-time only:
    // the stored row is never rewritten (order section 2).
    public static decimal Convert(decimal rating, string fromSeason, string toSeason) {
        return IsStretched(toSeason) && !IsStretched(fromSeason)
            ? StretchedStart + (rating - LegacySeed) * StretchFactor
            : rating;
    }
}
