// Copyright (c) OMS contributors. Licensed under the MIT Licence.

namespace osu.Game.Rulesets.Bms.Scoring
{
    public static class BmsDjLevelCalculator
    {
        internal const double AAA_THRESHOLD = 8d / 9;
        internal const double AA_THRESHOLD = 7d / 9;
        internal const double A_THRESHOLD = 6d / 9;
        internal const double B_THRESHOLD = 5d / 9;

        public static BmsDjLevel Calculate(long exScore, long maxExScore)
        {
            if (maxExScore <= 0)
                return BmsDjLevel.F;

            return Calculate(exScore / (double)maxExScore);
        }

        public static BmsDjLevel Calculate(double exRatio)
        {
            if (exRatio >= AAA_THRESHOLD)
                return BmsDjLevel.AAA;

            if (exRatio >= AA_THRESHOLD)
                return BmsDjLevel.AA;

            if (exRatio >= A_THRESHOLD)
                return BmsDjLevel.A;

            if (exRatio >= B_THRESHOLD)
                return BmsDjLevel.B;

            if (exRatio >= 4d / 9)
                return BmsDjLevel.C;

            if (exRatio >= 3d / 9)
                return BmsDjLevel.D;

            if (exRatio >= 2d / 9)
                return BmsDjLevel.E;

            return BmsDjLevel.F;
        }
    }
}
